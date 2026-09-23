from __future__ import annotations

from dataclasses import dataclass, field
import math
from typing import Iterable, Sequence


Vec3 = tuple[float, float, float]
Edge = tuple[int, int]


def add(a: Vec3, b: Vec3) -> Vec3:
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def sub(a: Vec3, b: Vec3) -> Vec3:
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def mul(a: Vec3, value: float) -> Vec3:
    return (a[0] * value, a[1] * value, a[2] * value)


def dot(a: Vec3, b: Vec3) -> float:
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def length(value: Vec3) -> float:
    return math.sqrt(dot(value, value))


def normalized(value: Vec3) -> Vec3:
    size = length(value)
    if size <= 1.0e-9:
        return (0.0, 0.0, 0.0)
    return mul(value, 1.0 / size)


def distance(a: Vec3, b: Vec3) -> float:
    return length(sub(a, b))


def angle_degrees(a: Vec3, b: Vec3) -> float:
    na = normalized(a)
    nb = normalized(b)
    if length(na) <= 1.0e-9 or length(nb) <= 1.0e-9:
        return 0.0
    return math.degrees(math.acos(max(-1.0, min(1.0, dot(na, nb)))))


@dataclass(slots=True)
class RouteGraph:
    points: list[Vec3] = field(default_factory=list)
    edges: list[Edge] = field(default_factory=list)
    adjacency: dict[int, set[int]] = field(default_factory=dict)

    @property
    def total_length(self) -> float:
        return sum(distance(self.points[a], self.points[b]) for a, b in self.edges)

    @property
    def components(self) -> list[set[int]]:
        unseen = set(range(len(self.points)))
        result: list[set[int]] = []
        while unseen:
            start = unseen.pop()
            component = {start}
            stack = [start]
            while stack:
                current = stack.pop()
                for neighbor in self.adjacency.get(current, set()) & unseen:
                    unseen.remove(neighbor)
                    component.add(neighbor)
                    stack.append(neighbor)
            result.append(component)
        return result


@dataclass(slots=True)
class NodeAnalysis:
    index: int
    kind: str
    degree: int
    directions: tuple[Vec3, ...]
    bend_degrees: float = 0.0


@dataclass(slots=True)
class ModulePlacement:
    edge: Edge
    center: Vec3
    direction: Vec3
    length: float
    stretch: float


def _cell(point: Vec3, size: float) -> tuple[int, int, int]:
    return tuple(math.floor(value / size) for value in point)  # type: ignore[return-value]


def make_graph(
    points: Iterable[Sequence[float]],
    edges: Iterable[Sequence[int]],
    merge_distance: float = 0.001,
) -> RouteGraph:
    """Build a clean undirected graph and weld near-identical points.

    The function is intentionally Blender-independent so route topology can be
    tested without loading a .blend file.
    """

    raw_points = [tuple(float(v) for v in point[:3]) for point in points]
    if not raw_points:
        return RouteGraph()

    tolerance = max(float(merge_distance), 1.0e-9)
    welded: list[Vec3] = []
    remap: list[int] = []
    cells: dict[tuple[int, int, int], list[int]] = {}

    for point in raw_points:
        cell = _cell(point, tolerance)
        match = None
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                for dz in (-1, 0, 1):
                    for candidate in cells.get(
                        (cell[0] + dx, cell[1] + dy, cell[2] + dz), []
                    ):
                        if distance(point, welded[candidate]) <= tolerance:
                            match = candidate
                            break
                    if match is not None:
                        break
                if match is not None:
                    break
            if match is not None:
                break
        if match is None:
            match = len(welded)
            welded.append(point)
            cells.setdefault(cell, []).append(match)
        remap.append(match)

    clean_edges: set[Edge] = set()
    for edge in edges:
        if len(edge) < 2:
            continue
        a_raw, b_raw = int(edge[0]), int(edge[1])
        if not (0 <= a_raw < len(remap) and 0 <= b_raw < len(remap)):
            continue
        a, b = remap[a_raw], remap[b_raw]
        if a == b or distance(welded[a], welded[b]) <= 1.0e-9:
            continue
        clean_edges.add((min(a, b), max(a, b)))

    adjacency = {index: set() for index in range(len(welded))}
    for a, b in clean_edges:
        adjacency[a].add(b)
        adjacency[b].add(a)
    return RouteGraph(welded, sorted(clean_edges), adjacency)


def analyze_node(
    graph: RouteGraph,
    index: int,
    straight_tolerance_degrees: float = 5.0,
) -> NodeAnalysis:
    neighbors = sorted(graph.adjacency.get(index, set()))
    directions = tuple(
        normalized(sub(graph.points[neighbor], graph.points[index]))
        for neighbor in neighbors
    )
    degree = len(directions)
    if degree == 0:
        return NodeAnalysis(index, "ISOLATED", 0, directions)
    if degree == 1:
        return NodeAnalysis(index, "END", 1, directions)
    if degree == 2:
        outward_angle = angle_degrees(directions[0], directions[1])
        bend = abs(180.0 - outward_angle)
        if bend <= straight_tolerance_degrees:
            kind = "STRAIGHT"
        elif bend <= 67.5:
            kind = "ELBOW_45"
        else:
            kind = "ELBOW_90"
        return NodeAnalysis(index, kind, 2, directions, bend)
    if degree == 3:
        return NodeAnalysis(index, "TEE", 3, directions)
    return NodeAnalysis(index, "CROSS", degree, directions)


def analyze_graph(
    graph: RouteGraph, straight_tolerance_degrees: float = 5.0
) -> dict[int, NodeAnalysis]:
    return {
        index: analyze_node(graph, index, straight_tolerance_degrees)
        for index in range(len(graph.points))
    }


def plan_edge_modules(
    graph: RouteGraph,
    edge: Edge,
    analyses: dict[int, NodeAnalysis],
    module_length: float,
    junction_clearance: float,
    fit_mode: str = "REPEAT",
    fill_remainder: bool = True,
) -> list[ModulePlacement]:
    a, b = edge
    start = graph.points[a]
    end = graph.points[b]
    edge_vector = sub(end, start)
    edge_length = length(edge_vector)
    if edge_length <= 1.0e-9 or module_length <= 1.0e-9:
        return []

    direction = normalized(edge_vector)
    fitting_kinds = {"END", "ELBOW_45", "ELBOW_90", "TEE", "CROSS"}
    start_clearance = junction_clearance if analyses[a].kind in fitting_kinds else 0.0
    end_clearance = junction_clearance if analyses[b].kind in fitting_kinds else 0.0
    max_clearance = max(0.0, edge_length * 0.49)
    start_clearance = min(max_clearance, max(0.0, start_clearance))
    end_clearance = min(max_clearance, max(0.0, end_clearance))
    usable = edge_length - start_clearance - end_clearance
    if usable <= 1.0e-6:
        return []

    piece_lengths: list[float]
    if fit_mode in {"REPEAT", "FIXED"}:
        count = int(math.floor((usable + 1.0e-9) / module_length))
        piece_lengths = [module_length] * count
        remainder = max(0.0, usable - count * module_length)
        if fill_remainder and remainder > module_length * 0.01:
            piece_lengths.append(remainder)
        if not piece_lengths and fill_remainder:
            piece_lengths = [usable]
        occupied = sum(piece_lengths)
        cursor = start_clearance
        if not fill_remainder:
            cursor += max(0.0, (usable - occupied) * 0.5)
    else:
        count = max(1, int(round(usable / module_length)))
        piece_length = usable / count
        piece_lengths = [piece_length] * count
        cursor = start_clearance

    placements = []
    for piece_length in piece_lengths:
        center_distance = cursor + piece_length * 0.5
        placements.append(
            ModulePlacement(
                edge=edge,
                center=add(start, mul(direction, center_distance)),
                direction=direction,
                length=piece_length,
                stretch=piece_length / module_length,
            )
        )
        cursor += piece_length
    return placements


def plan_all_modules(
    graph: RouteGraph,
    analyses: dict[int, NodeAnalysis],
    module_length: float,
    junction_clearance: float,
    fit_mode: str = "REPEAT",
    fill_remainder: bool = True,
) -> list[ModulePlacement]:
    result: list[ModulePlacement] = []
    for edge in graph.edges:
        result.extend(
            plan_edge_modules(
                graph,
                edge,
                analyses,
                module_length,
                junction_clearance,
                fit_mode,
                fill_remainder,
            )
        )
    return result


def best_opposite_pair(directions: Sequence[Vec3]) -> tuple[int, int]:
    if len(directions) < 2:
        return (0, 0)
    best = (0, 1)
    best_dot = dot(directions[0], directions[1])
    for first in range(len(directions)):
        for second in range(first + 1, len(directions)):
            value = dot(directions[first], directions[second])
            if value < best_dot:
                best = (first, second)
                best_dot = value
    return best


def clamp_distances(
    edge_length: float,
    spacing: float,
    endpoint_margin: float,
) -> list[float]:
    if edge_length <= 0.0 or spacing <= 0.0:
        return []
    margin = min(max(0.0, endpoint_margin), edge_length * 0.49)
    usable = edge_length - margin * 2.0
    if usable <= 0.0:
        return []
    count = max(1, int(math.floor(usable / spacing)) + 1)
    if count == 1:
        return [edge_length * 0.5]
    actual = usable / (count - 1)
    return [margin + index * actual for index in range(count)]
