from __future__ import annotations

from dataclasses import dataclass, replace
import hashlib
import itertools
import json
import math
from typing import Iterable

import bpy
from mathutils import Matrix, Vector

from .geometry import (
    RouteGraph,
    add,
    analyze_graph,
    best_opposite_pair,
    clamp_distances,
    distance,
    make_graph,
    mul,
    normalized,
    plan_all_modules,
    sub,
)


@dataclass(slots=True)
class RouteProblem:
    severity: str
    code: str
    message: str
    subject: str = "Route Builder"


@dataclass(slots=True)
class BuildResult:
    graph: RouteGraph
    piece_count: int
    triangle_count: int
    material_slot_count: int
    signature: str


@dataclass(slots=True)
class SocketRecord:
    name: str
    position: Vector
    direction: Vector
    source: object


@dataclass(slots=True)
class ModuleRecord:
    item: object
    template: object
    role: str
    sockets: list[SocketRecord]
    hub: Vector
    span_length: float


@dataclass(slots=True)
class FittingPlacement:
    node_index: int
    record: ModuleRecord
    matrix: Matrix
    clearances: dict[int, float]


_AXIS_VECTORS = {
    "POS_X": Vector((1.0, 0.0, 0.0)),
    "NEG_X": Vector((-1.0, 0.0, 0.0)),
    "POS_Y": Vector((0.0, 1.0, 0.0)),
    "NEG_Y": Vector((0.0, -1.0, 0.0)),
    "POS_Z": Vector((0.0, 0.0, 1.0)),
    "NEG_Z": Vector((0.0, 0.0, -1.0)),
}


def _axis_index(axis: str) -> int:
    return {"X": 0, "Y": 1, "Z": 2}[axis[-1]]


def axes_are_valid(kit) -> bool:
    return _axis_index(kit.forward_axis) != _axis_index(kit.up_axis)


def detect_module_role(name: str) -> str:
    """Return a role only when the object name carries a strong semantic hint."""
    value = name.lower().replace("-", "_").replace(" ", "_")
    if any(token in value for token in ("cross", "4way", "4_way", "joint_x", "pipe_joint_x")):
        return "CROSS"
    if any(
        token in value
        for token in (
            "tee",
            "t_piece",
            "t_joint",
            "joint_t",
            "3way",
            "3_way",
            "joint_y",
            "y_piece",
            "y_joint",
        )
    ):
        return "TEE"
    if any(token in value for token in ("cap", "end", "sucker", "terminal")):
        return "END_CAP"
    if any(token in value for token in ("clamp", "support", "hanger", "mount", "bracket")):
        return "CLAMP"
    if "45" in value and any(word in value for word in ("elbow", "bend", "turn", "corner")):
        return "ELBOW_45"
    if any(token in value for token in ("turn_small", "bend_small", "soft_turn", "soft_corner")):
        return "ELBOW_45"
    if any(word in value for word in ("elbow", "bend", "turn", "corner", "turn_big")):
        return "ELBOW_90"
    if any(token in value for token in ("straight", "straight_pipe", "straight_duct", "segment_straight")):
        return "STRAIGHT"
    return "UNKNOWN"


def socket_objects(template) -> list:
    if template is None:
        return []
    result = []
    for child in template.children:
        if child.type != "EMPTY":
            continue
        if child.get("ctb_route_socket") or child.name.upper().startswith("CTB_SOCKET"):
            result.append(child)
    return sorted(result, key=lambda obj: obj.name)


def _template_scale_matrix(template, route_scale: float = 1.0) -> Matrix:
    values = [float(value) * route_scale for value in template.scale]
    return Matrix.Diagonal((*values, 1.0))


def _socket_record(template, socket) -> SocketRecord:
    inverse = template.matrix_world.inverted_safe()
    local_position = inverse @ socket.matrix_world.translation
    world_direction = socket.matrix_world.to_3x3() @ Vector((1.0, 0.0, 0.0))
    local_direction = inverse.to_3x3() @ world_direction
    if local_direction.length_squared <= 1.0e-10:
        local_direction = Vector((1.0, 0.0, 0.0))
    else:
        local_direction.normalize()
    return SocketRecord(socket.name, local_position, local_direction, socket)


def _closest_line_hub(positions: list[Vector], directions: list[Vector]) -> Vector:
    if not positions:
        return Vector((0.0, 0.0, 0.0))
    if len(positions) == 1:
        return positions[0].copy()
    identity = Matrix.Identity(3)
    system = Matrix(((0.0, 0.0, 0.0),) * 3)
    rhs = Vector((0.0, 0.0, 0.0))
    for position, direction in zip(positions, directions):
        direction = direction.normalized()
        projector = identity - Matrix(
            (
                (direction.x * direction.x, direction.x * direction.y, direction.x * direction.z),
                (direction.y * direction.x, direction.y * direction.y, direction.y * direction.z),
                (direction.z * direction.x, direction.z * direction.y, direction.z * direction.z),
            )
        )
        system += projector
        rhs += projector @ position
    try:
        return system.inverted() @ rhs
    except ValueError:
        return sum(positions, Vector((0.0, 0.0, 0.0))) / len(positions)


def module_record(item) -> ModuleRecord | None:
    template = item.object
    if template is None:
        return None
    sockets = [_socket_record(template, socket) for socket in socket_objects(template)]
    scale = _template_scale_matrix(template).to_3x3()
    scaled_positions = [scale @ socket.position for socket in sockets]
    scaled_directions = []
    for socket in sockets:
        direction = scale @ socket.direction
        if direction.length_squared <= 1.0e-10:
            direction = Vector((1.0, 0.0, 0.0))
        scaled_directions.append(direction.normalized())
    hub = _closest_line_hub(scaled_positions, scaled_directions)
    span = 0.0
    for first in range(len(scaled_positions)):
        for second in range(first + 1, len(scaled_positions)):
            span = max(span, (scaled_positions[second] - scaled_positions[first]).length)
    return ModuleRecord(item, template, item.role, sockets, hub, span)


def kit_module_records(kit, role: str | None = None) -> list[ModuleRecord]:
    records = []
    for item in kit.modules:
        if not item.enabled or item.object is None:
            continue
        if role is not None and item.role != role:
            continue
        record = module_record(item)
        if record is not None:
            records.append(record)
    return records


def _new_socket_empty(context, template, local_position: Vector, local_direction: Vector):
    socket = bpy.data.objects.new(f"CTB_SOCKET_{len(socket_objects(template)) + 1:02d}", None)
    socket.empty_display_type = "ARROWS"
    socket.empty_display_size = 0.12
    socket["ctb_route_socket"] = True
    socket.parent = template
    socket.matrix_parent_inverse = Matrix.Identity(4)
    socket.location = local_position
    direction = local_direction.normalized() if local_direction.length_squared else Vector((1, 0, 0))
    socket.rotation_mode = "QUATERNION"
    socket.rotation_quaternion = Vector((1.0, 0.0, 0.0)).rotation_difference(direction)
    target_collection = template.users_collection[0] if template.users_collection else context.collection
    target_collection.objects.link(socket)
    return socket


def auto_straight_sockets(context, template, kit, replace_existing: bool = False) -> list:
    existing = socket_objects(template)
    if existing and not replace_existing:
        return existing
    if replace_existing:
        for socket in existing:
            bpy.data.objects.remove(socket, do_unlink=True)
    axis = _axis_index(kit.forward_axis)
    sign = -1.0 if kit.forward_axis.startswith("NEG") else 1.0
    corners = [Vector(corner) for corner in template.bound_box]
    minimum = min(point[axis] for point in corners)
    maximum = max(point[axis] for point in corners)
    center = sum(corners, Vector((0.0, 0.0, 0.0))) / len(corners)
    first = center.copy()
    second = center.copy()
    first[axis] = minimum if sign > 0 else maximum
    second[axis] = maximum if sign > 0 else minimum
    direction = _AXIS_VECTORS[kit.forward_axis]
    return [
        _new_socket_empty(context, template, first, -direction),
        _new_socket_empty(context, template, second, direction),
    ]


def _boundary_opening_candidates(template, max_candidates: int = 8):
    """Return likely open connection ends as (score, center, direction, perimeter, vertices).

    Boundary loops are grouped, ranked by perimeter and distance from the mesh
    center, then de-duplicated by direction. This lets imported modular assets
    be classified even when their Rockstar names are opaque.
    """
    if template is None or template.type != "MESH" or template.data is None:
        return []

    try:
        import bmesh
    except ImportError:
        return []

    bm = bmesh.new()
    try:
        bm.from_mesh(template.data)
        bm.verts.ensure_lookup_table()
        bm.verts.index_update()
        boundary_edges = [edge for edge in bm.edges if edge.is_boundary]
        if not boundary_edges:
            return []

        adjacency: dict[int, set[int]] = {}
        edge_lookup: dict[tuple[int, int], object] = {}
        for edge in boundary_edges:
            a = edge.verts[0].index
            b = edge.verts[1].index
            adjacency.setdefault(a, set()).add(b)
            adjacency.setdefault(b, set()).add(a)
            edge_lookup[(min(a, b), max(a, b))] = edge

        components = []
        visited: set[int] = set()
        for start in adjacency:
            if start in visited:
                continue
            stack = [start]
            vertices = set()
            while stack:
                index = stack.pop()
                if index in visited:
                    continue
                visited.add(index)
                vertices.add(index)
                stack.extend(adjacency.get(index, ()))

            if len(vertices) < 3:
                continue
            points = [bm.verts[index].co.copy() for index in vertices]
            center = sum(points, Vector((0.0, 0.0, 0.0))) / len(points)
            perimeter = 0.0
            for (a, b), edge in edge_lookup.items():
                if a in vertices and b in vertices:
                    perimeter += edge.calc_length()
            components.append((center, perimeter, len(vertices)))

        if not components:
            return []

        all_points = [vertex.co.copy() for vertex in bm.verts]
        if not all_points:
            return []
        mesh_center = sum(all_points, Vector((0.0, 0.0, 0.0))) / len(all_points)

        raw = []
        for center, perimeter, vertex_count in components:
            direction = center - mesh_center
            distance_from_center = direction.length
            if distance_from_center <= 1.0e-6 or perimeter <= 1.0e-6:
                continue
            direction.normalize()
            score = perimeter * distance_from_center
            raw.append((score, center, direction, perimeter, vertex_count))

        raw.sort(key=lambda value: value[0], reverse=True)
        if not raw:
            return []

        # Ignore tiny decorative holes relative to the dominant route opening.
        minimum_score = raw[0][0] * 0.20
        chosen = []
        for candidate in raw:
            score, center, direction, _, _ = candidate
            if score < minimum_score:
                continue
            duplicate = False
            for _, other_center, other_direction, _, _ in chosen:
                if direction.dot(other_direction) > 0.94:
                    duplicate = True
                    break
                if (center - other_center).length <= 1.0e-4:
                    duplicate = True
                    break
            if duplicate:
                continue
            chosen.append(candidate)
            if len(chosen) >= max_candidates:
                break
        return chosen
    finally:
        bm.free()


def infer_module_role(template) -> tuple[str, float, str]:
    """Infer module role from explicit naming first, then from mesh openings."""
    if template is None or template.type != "MESH":
        return "UNKNOWN", 0.0, "not a mesh"

    named = detect_module_role(template.name)
    if named != "UNKNOWN":
        return named, 1.0, "name"

    openings = _boundary_opening_candidates(template, max_candidates=6)
    count = min(len(openings), 4)
    if count == 1:
        return "END_CAP", 0.78, "1 open connector"
    if count == 2:
        first = openings[0][2]
        second = openings[1][2]
        dot_value = max(-1.0, min(1.0, first.dot(second)))
        if dot_value <= -0.90:
            return "STRAIGHT", 0.92, "2 opposite connectors"
        if dot_value <= -0.45:
            return "ELBOW_45", 0.82, "2 gentle-turn connectors"
        return "ELBOW_90", 0.86, "2 corner connectors"
    if count == 3:
        return "TEE", 0.90, "3 connectors"
    if count >= 4:
        return "CROSS", 0.90, "4 connectors"

    # Closed straight modules still have a useful geometric signature.
    corners = [Vector(corner) for corner in template.bound_box]
    if corners:
        extents = []
        for axis in range(3):
            extent = max(point[axis] for point in corners) - min(point[axis] for point in corners)
            extent *= abs(float(template.scale[axis]))
            extents.append(extent)
        ordered = sorted(extents, reverse=True)
        if len(ordered) >= 2 and ordered[1] > 1.0e-6 and ordered[0] / ordered[1] >= 2.25:
            return "STRAIGHT", 0.52, "elongated bounds"

    return "UNKNOWN", 0.0, "no reliable connector pattern"


def infer_kit_axes(template) -> tuple[str, str]:
    """Choose a practical Forward/Up pair from the primary Straight module."""
    if template is None or template.type != "MESH":
        return "POS_X", "POS_Z"
    corners = [Vector(corner) for corner in template.bound_box]
    extents = []
    for axis in range(3):
        extent = max(point[axis] for point in corners) - min(point[axis] for point in corners)
        extent *= abs(float(template.scale[axis]))
        extents.append(extent)
    forward_index = max(range(3), key=lambda index: extents[index])
    forward = ("POS_X", "POS_Y", "POS_Z")[forward_index]
    up = "POS_Z" if forward_index != 2 else "POS_Y"
    return forward, up


def auto_boundary_sockets(context, template, role: str, replace_existing: bool = False) -> list:
    """Create connector sockets from detected open mesh boundaries."""
    required = {
        "STRAIGHT": 2,
        "ELBOW_45": 2,
        "ELBOW_90": 2,
        "TEE": 3,
        "CROSS": 4,
        "END_CAP": 1,
    }.get(role, 0)
    if required <= 0 or template is None or template.type != "MESH":
        return socket_objects(template)

    existing = socket_objects(template)
    if len(existing) == required and not replace_existing:
        return existing
    if existing and not replace_existing:
        return existing

    candidates = _boundary_opening_candidates(template, max_candidates=max(6, required))
    if len(candidates) < required:
        return existing

    if replace_existing:
        for socket in existing:
            bpy.data.objects.remove(socket, do_unlink=True)

    sockets = []
    for _, center, direction, _, _ in candidates[:required]:
        sockets.append(_new_socket_empty(context, template, center, direction))
    return sockets


def _tuple(vector) -> tuple[float, float, float]:
    return (float(vector[0]), float(vector[1]), float(vector[2]))


def _world_point(source, coordinate) -> tuple[float, float, float]:
    return _tuple(source.matrix_world @ Vector(coordinate))


def _mesh_graph(source, merge_distance: float) -> RouteGraph:
    selected_only = False
    points = []
    edges = []
    if source.mode == "EDIT":
        try:
            import bmesh

            mesh = bmesh.from_edit_mesh(source.data)
            mesh.verts.ensure_lookup_table()
            mesh.verts.index_update()
            points = [_world_point(source, vertex.co) for vertex in mesh.verts]
            selected = [edge for edge in mesh.edges if edge.select]
            selected_only = bool(selected)
            use_edges = selected if selected_only else list(mesh.edges)
            edges = [(edge.verts[0].index, edge.verts[1].index) for edge in use_edges]
        except (ImportError, RuntimeError):
            points = []
            edges = []
    if not points:
        points = [_world_point(source, vertex.co) for vertex in source.data.vertices]
        selected = [edge for edge in source.data.edges if edge.select]
        selected_only = bool(selected)
        use_edges = selected if selected_only else source.data.edges
        edges = [(edge.vertices[0], edge.vertices[1]) for edge in use_edges]
    return make_graph(points, edges, merge_distance)


def _curve_spline_points(source, spline) -> list[tuple[float, float, float]]:
    if spline.type == "BEZIER" and len(spline.bezier_points) > 1:
        try:
            from mathutils.geometry import interpolate_bezier

            result = []
            count = len(spline.bezier_points)
            segment_count = count if spline.use_cyclic_u else count - 1
            resolution = max(
                2,
                min(16, int(getattr(spline, "resolution_u", 0) or source.data.resolution_u or 4)),
            )
            for index in range(segment_count):
                current = spline.bezier_points[index]
                following = spline.bezier_points[(index + 1) % count]
                samples = interpolate_bezier(
                    current.co,
                    current.handle_right,
                    following.handle_left,
                    following.co,
                    resolution + 1,
                )
                if result:
                    samples = samples[1:]
                result.extend(_world_point(source, point) for point in samples)
            return result
        except (ImportError, AttributeError, TypeError):
            pass

    evaluated = list(getattr(spline, "evaluated_points", []))
    points = evaluated if evaluated else list(getattr(spline, "points", []))
    result = []
    for point in points:
        coordinate = point.co
        result.append(_world_point(source, coordinate[:3]))
    if not result and hasattr(spline, "bezier_points"):
        result = [_world_point(source, point.co) for point in spline.bezier_points]
    return result


def _curve_graph(source, merge_distance: float) -> RouteGraph:
    points: list[tuple[float, float, float]] = []
    edges: list[tuple[int, int]] = []
    for spline in source.data.splines:
        spline_points = _curve_spline_points(source, spline)
        if len(spline_points) < 2:
            continue
        start = len(points)
        points.extend(spline_points)
        edges.extend(
            (start + index, start + index + 1)
            for index in range(len(spline_points) - 1)
        )
        if spline.use_cyclic_u:
            edges.append((start + len(spline_points) - 1, start))
    return make_graph(points, edges, merge_distance)


def extract_route_graph(source, merge_distance: float) -> RouteGraph:
    if source is None:
        return RouteGraph()
    if source.type == "MESH":
        return _mesh_graph(source, merge_distance)
    if source.type == "CURVE":
        return _curve_graph(source, merge_distance)
    return RouteGraph()


def _preferred_up(source, up_mode: str) -> Vector:
    if up_mode == "SOURCE_Z":
        value = source.matrix_world.to_3x3() @ Vector((0.0, 0.0, 1.0))
        if value.length_squared > 1.0e-10:
            return value.normalized()
    return Vector((0.0, 0.0, 1.0))


def _safe_up(forward: Vector, preferred: Vector) -> Vector:
    forward = forward.normalized()
    projected = preferred - forward * preferred.dot(forward)
    if projected.length_squared <= 1.0e-8:
        alternatives = (
            Vector((0.0, 0.0, 1.0)),
            Vector((0.0, 1.0, 0.0)),
            Vector((1.0, 0.0, 0.0)),
        )
        projected = min(alternatives, key=lambda axis: abs(axis.dot(forward)))
        projected = projected - forward * projected.dot(forward)
    return projected.normalized()


def _rotation_for_axes(
    kit,
    target_forward: Vector,
    target_up: Vector,
) -> Matrix:
    target_forward = target_forward.normalized()
    target_up = _safe_up(target_forward, target_up)
    target_side = target_up.cross(target_forward).normalized()
    target_up = target_forward.cross(target_side).normalized()

    local_forward = _AXIS_VECTORS[kit.forward_axis]
    local_up = _safe_up(local_forward, _AXIS_VECTORS[kit.up_axis])
    local_side = local_up.cross(local_forward).normalized()
    local_up = local_forward.cross(local_side).normalized()

    target_basis = Matrix((target_forward, target_side, target_up)).transposed()
    local_basis = Matrix((local_forward, local_side, local_up)).transposed()
    return target_basis @ local_basis.inverted()


def _piece_matrix(
    template,
    kit,
    center,
    forward,
    up,
    route_scale: float,
    forward_stretch: float = 1.0,
) -> Matrix:
    rotation = _rotation_for_axes(kit, Vector(forward), Vector(up)).to_4x4()
    scale = [abs(float(value)) * route_scale for value in template.scale]
    scale[_axis_index(kit.forward_axis)] *= forward_stretch
    scale_matrix = Matrix.Diagonal((*scale, 1.0))
    return Matrix.Translation(Vector(center)) @ rotation @ scale_matrix


def _new_generated_object(
    template,
    collection,
    route_uid: str,
    role: str,
    matrix: Matrix,
    index: int,
):
    generated = template.copy()
    generated.data = template.data
    generated.animation_data_clear()
    generated.parent = None
    generated.hide_viewport = False
    generated.hide_render = False
    generated.name = f"CTB_{role}_{index:04d}"
    generated.matrix_world = matrix
    generated["ctb_route_generated"] = route_uid
    generated["ctb_route_role"] = role
    collection.objects.link(generated)
    try:
        generated.hide_set(False)
    except RuntimeError:
        pass
    return generated


def ensure_generated_collection(scene, route):
    collection = route.generated_collection
    if collection is not None and collection.name in bpy.data.collections:
        return collection
    safe_name = "".join(character if character.isalnum() else "_" for character in route.name)
    collection = bpy.data.collections.new(f"CTB_ROUTE_{safe_name}_{route.uid[:8]}")
    scene.collection.children.link(collection)
    route.generated_collection = collection
    return collection


def clear_generated(route, remove_collection: bool = False) -> int:
    collection = route.generated_collection
    if collection is None:
        return 0
    removed = 0
    for obj in list(collection.objects):
        if obj.get("ctb_route_generated") == route.uid:
            bpy.data.objects.remove(obj, do_unlink=True)
            removed += 1
    if remove_collection and len(collection.objects) == 0 and len(collection.children) == 0:
        route.generated_collection = None
        bpy.data.collections.remove(collection)
    route.generated_piece_count = 0
    route.generated_triangle_count = 0
    route.generated_material_slot_count = 0
    route.status = "Output cleared"
    return removed


def _node_frame(analysis, preferred_up: Vector) -> tuple[Vector, Vector]:
    directions = [Vector(direction) for direction in analysis.directions]
    if not directions:
        return Vector((1.0, 0.0, 0.0)), preferred_up
    if len(directions) == 1:
        return directions[0], _safe_up(directions[0], preferred_up)

    first, second = best_opposite_pair(analysis.directions)
    if analysis.kind in {"TEE", "CROSS"}:
        forward = directions[first]
        branch_candidates = [
            direction
            for index, direction in enumerate(directions)
            if index not in {first, second}
        ]
        branch = branch_candidates[0] if branch_candidates else directions[second]
    else:
        forward = directions[0]
        branch = directions[1]

    normal = forward.cross(branch)
    if normal.length_squared <= 1.0e-8:
        return forward, _safe_up(forward, preferred_up)
    normal.normalize()
    if normal.dot(preferred_up) < 0.0:
        normal.negate()
    return forward, normal


def _template_for_kind(kit, kind: str):
    return {
        "END": kit.end_cap,
        "ELBOW_45": kit.elbow_45 or kit.elbow_90,
        "ELBOW_90": kit.elbow_90 or kit.elbow_45,
        "TEE": kit.tee,
        "CROSS": kit.cross,
    }.get(kind)


def _object_triangles(obj) -> int:
    if obj.type != "MESH" or obj.data is None:
        return 0
    try:
        obj.data.calc_loop_triangles()
        return len(obj.data.loop_triangles)
    except (AttributeError, RuntimeError):
        return 0


def _route_signature(graph: RouteGraph, route, kit) -> str:
    payload = {
        "points": [[round(value, 6) for value in point] for point in graph.points],
        "edges": graph.edges,
        "kit": [
            getattr(getattr(kit, role, None), "name", "")
            for role in ("straight", "elbow_45", "elbow_90", "tee", "cross", "end_cap", "clamp")
        ],
        "modules": [
            {
                "role": item.role,
                "object": getattr(item.object, "name", ""),
                "sockets": [
                    [
                        round(value, 5)
                        for value in _socket_record(item.object, socket).position
                    ]
                    for socket in socket_objects(item.object)
                ] if item.object is not None else [],
            }
            for item in kit.modules
            if item.enabled
        ],
        "settings": [
            route.fit_mode,
            route.fill_remainder,
            route.route_scale,
            route.merge_distance,
            route.straight_tolerance,
            route.add_end_caps,
            route.add_clamps,
            route.clamp_spacing,
            route.clamp_margin,
            kit.module_length,
            kit.junction_clearance,
            kit.forward_axis,
            kit.up_axis,
        ],
    }
    encoded = json.dumps(payload, sort_keys=True, separators=(",", ":")).encode("utf-8")
    return hashlib.sha1(encoded).hexdigest()


def migrate_legacy_modules(kit):
    existing = {item.object for item in kit.modules if item.object is not None}
    legacy = (
        ("STRAIGHT", kit.straight),
        ("ELBOW_45", kit.elbow_45),
        ("ELBOW_90", kit.elbow_90),
        ("TEE", kit.tee),
        ("CROSS", kit.cross),
        ("END_CAP", kit.end_cap),
        ("CLAMP", kit.clamp),
    )
    for role, template in legacy:
        if template is None or template.type != "MESH" or template in existing:
            continue
        item = kit.modules.add()
        item.name = template.name
        item.object = template
        item.role = role
        existing.add(template)


def calibrate_kit(context, kit) -> tuple[bool, str]:
    if not axes_are_valid(kit):
        return False, "Forward Axis and Up Axis must use different local axes."
    migrate_legacy_modules(kit)
    if not kit.modules:
        return False, "Add the selected modular Mesh objects to the kit first."

    expected = {
        "STRAIGHT": 2,
        "ELBOW_45": 2,
        "ELBOW_90": 2,
        "TEE": 3,
        "CROSS": 4,
        "END_CAP": 1,
        "CLAMP": 0,
    }
    errors = []
    straight_records = []
    for item in kit.modules:
        if not item.enabled:
            item.calibration_status = "Ignored"
            item.socket_count = 0
            item.calibrated_length = 0.0
            continue
        template = item.object
        if template is None or template.type != "MESH":
            item.calibration_status = "Mesh object required"
            errors.append(item.name)
            continue
        if item.role == "UNKNOWN":
            item.calibration_status = "Assign a role"
            errors.append(template.name)
            continue
        if item.role == "STRAIGHT" and len(socket_objects(template)) < 2:
            auto_straight_sockets(context, template, kit)
        record = module_record(item)
        count = len(record.sockets) if record is not None else 0
        item.socket_count = count
        item.calibrated_length = record.span_length if record is not None else 0.0
        required = expected[item.role]
        if item.role != "CLAMP" and count != required:
            item.calibration_status = f"Needs {required} sockets; found {count}"
            errors.append(template.name)
        else:
            item.calibration_status = "Ready"
        if item.role == "STRAIGHT" and record is not None and count == 2:
            straight_records.append(record)

    if not straight_records:
        kit.calibrated = False
        return False, "The kit needs at least one two-socket Straight module."

    straight_records.sort(key=lambda record: record.span_length, reverse=True)
    primary = straight_records[0]
    kit.straight = primary.template
    kit.module_length = primary.span_length
    coordinates = [Vector(corner) for corner in primary.template.bound_box]
    axis = _axis_index(kit.forward_axis)
    other_extents = []
    for index in range(3):
        if index == axis:
            continue
        extent = max(point[index] for point in coordinates) - min(
            point[index] for point in coordinates
        )
        other_extents.append(extent * abs(float(primary.template.scale[index])))
    kit.nominal_radius = max(other_extents, default=0.0) * 0.5
    kit.calibrated = not errors
    if errors:
        return False, (
            f"Kit has {len(errors)} module setup issue(s). Select a module, add or position its sockets, then calibrate again."
        )
    return True, (
        f"Calibrated {len(kit.modules)} modules with {len(straight_records)} straight length variant(s)."
    )


def _basis_from_pair(primary: Vector, secondary: Vector, fallback: Vector) -> Matrix:
    forward = primary.normalized()
    side = secondary - forward * secondary.dot(forward)
    if side.length_squared <= 1.0e-8:
        side = fallback - forward * fallback.dot(forward)
    if side.length_squared <= 1.0e-8:
        side = _safe_up(forward, Vector((0.0, 0.0, 1.0)))
    side.normalize()
    up = forward.cross(side).normalized()
    side = up.cross(forward).normalized()
    return Matrix((forward, side, up)).transposed()


def _scaled_record_geometry(record: ModuleRecord, route_scale: float):
    scale = _template_scale_matrix(record.template, route_scale).to_3x3()
    positions = [scale @ socket.position for socket in record.sockets]
    directions = []
    for socket in record.sockets:
        direction = scale @ socket.direction
        directions.append(direction.normalized())
    hub = record.hub * route_scale
    return positions, directions, hub


def _best_socket_rotation(
    record: ModuleRecord,
    target_directions: list[Vector],
    preferred_up: Vector,
    route_scale: float,
):
    positions, source_directions, hub = _scaled_record_geometry(record, route_scale)
    socket_count = len(source_directions)
    if socket_count == 0 or len(target_directions) < socket_count:
        return None
    best = None
    target_indices = range(len(target_directions))
    for chosen in itertools.permutations(target_indices, socket_count):
        targets = [target_directions[index].normalized() for index in chosen]
        if socket_count == 1:
            source_basis = _basis_from_pair(
                source_directions[0], _AXIS_VECTORS.get("POS_Z", Vector((0, 0, 1))), preferred_up
            )
            target_basis = _basis_from_pair(targets[0], preferred_up, Vector((0, 1, 0)))
        else:
            source_basis = _basis_from_pair(
                source_directions[0], source_directions[1], Vector((0, 0, 1))
            )
            target_basis = _basis_from_pair(targets[0], targets[1], preferred_up)
        rotation = target_basis @ source_basis.inverted_safe()
        score = sum(
            max(-1.0, min(1.0, (rotation @ source).normalized().dot(target)))
            for source, target in zip(source_directions, targets)
        )
        if best is None or score > best[0]:
            best = (score, rotation, chosen, positions, hub)
    return best


def _choose_fitting(
    records: list[ModuleRecord],
    target_directions: list[Vector],
    preferred_up: Vector,
    route_scale: float,
):
    best = None
    for record in records:
        candidate = _best_socket_rotation(
            record, target_directions, preferred_up, route_scale
        )
        if candidate is None:
            continue
        score, rotation, chosen, positions, hub = candidate
        if best is None or score > best[0]:
            best = (score, record, rotation, chosen, positions, hub)
    return best


def _fitting_role(kind: str) -> str | None:
    return {
        "END": "END_CAP",
        "ELBOW_45": "ELBOW_45",
        "ELBOW_90": "ELBOW_90",
        "TEE": "TEE",
        "CROSS": "CROSS",
    }.get(kind)


def _plan_connector_fittings(graph, analyses, route, kit, preferred_up):
    plans: dict[int, FittingPlacement] = {}
    for index, analysis in analyses.items():
        role = _fitting_role(analysis.kind)
        if role is None or (role == "END_CAP" and not route.add_end_caps):
            continue
        records = kit_module_records(kit, role)
        if not records and role == "ELBOW_45":
            records = kit_module_records(kit, "ELBOW_90")
        if not records and role == "ELBOW_90":
            records = kit_module_records(kit, "ELBOW_45")
        neighbors = sorted(graph.adjacency[index])
        if len(neighbors) > 4:
            neighbors = neighbors[:4]
        target_directions = [
            Vector(normalized(sub(graph.points[neighbor], graph.points[index])))
            for neighbor in neighbors
        ]
        chosen = _choose_fitting(records, target_directions, preferred_up, route.route_scale)
        if chosen is None:
            continue
        _, record, rotation, socket_targets, positions, hub = chosen
        scale_matrix = _template_scale_matrix(record.template, route.route_scale)
        matrix = (
            Matrix.Translation(Vector(graph.points[index]))
            @ rotation.to_4x4()
            @ Matrix.Translation(-hub)
            @ scale_matrix
        )
        clearances: dict[int, float] = {}
        for socket_index, target_index in enumerate(socket_targets):
            neighbor = neighbors[target_index]
            socket_world = matrix @ record.sockets[socket_index].position
            branch_direction = target_directions[target_index]
            clearance = (socket_world - Vector(graph.points[index])).dot(branch_direction)
            clearances[neighbor] = max(0.0, clearance)
        plans[index] = FittingPlacement(index, record, matrix, clearances)
    return plans


def _straight_pair(record: ModuleRecord, route_scale: float):
    positions, directions, _ = _scaled_record_geometry(record, route_scale)
    if len(positions) < 2:
        return None
    first, second = max(
        itertools.combinations(range(len(positions)), 2),
        key=lambda pair: (positions[pair[1]] - positions[pair[0]]).length,
    )
    vector = positions[second] - positions[first]
    if vector.length_squared <= 1.0e-10:
        return None
    travel = vector.normalized()
    if directions[first].dot(travel) > directions[second].dot(-travel):
        first, second = second, first
        vector = -vector
        travel = vector.normalized()
    return first, second, positions[first], positions[second], travel, vector.length


def _straight_piece_matrix(record, kit, start, direction, preferred_up, route_scale):
    pair = _straight_pair(record, route_scale)
    if pair is None:
        return None, 0.0
    first, second, first_pos, second_pos, local_forward, span = pair
    local_up = _AXIS_VECTORS[kit.up_axis]
    source_basis = _basis_from_pair(local_forward, local_up, Vector((0, 0, 1)))
    target_basis = _basis_from_pair(Vector(direction), preferred_up, Vector((0, 1, 0)))
    rotation = target_basis @ source_basis.inverted_safe()
    matrix = (
        Matrix.Translation(Vector(start))
        @ rotation.to_4x4()
        @ Matrix.Translation(-first_pos)
        @ _template_scale_matrix(record.template, route_scale)
    )
    return matrix, span


def _pack_straight_variants(records, available: float, route_scale: float):
    variants = []
    for record in records:
        pair = _straight_pair(record, route_scale)
        if pair is not None and pair[-1] > 1.0e-6:
            variants.append((pair[-1], record))
    variants.sort(key=lambda item: item[0], reverse=True)
    if not variants or available <= 0.0:
        return [], max(0.0, available)

    # Unbounded millimetre-quantized packing avoids the classic longest-first
    # failure where, for example, 4 m + 2 m is chosen instead of 3 m + 3 m.
    resolution = 0.001
    target = max(0, int(round(available / resolution)))
    units = [max(1, int(round(span / resolution))) for span, _ in variants]
    if target <= 200_000:
        predecessor: dict[int, tuple[int, int] | None] = {0: None}
        for total in range(target + 1):
            if total not in predecessor:
                continue
            for variant_index, unit_length in enumerate(units):
                following = total + unit_length
                if following <= target and following not in predecessor:
                    predecessor[following] = (total, variant_index)
        best_total = max(predecessor)
        selected = []
        current = best_total
        while current:
            previous, variant_index = predecessor[current]  # type: ignore[misc]
            selected.append(variants[variant_index])
            current = previous
        selected.reverse()
        used = sum(span for span, _ in selected)
        return selected, max(0.0, available - used)

    selected = []
    remaining = available
    tolerance = max(0.001, available * 1.0e-5)
    while remaining + tolerance >= variants[-1][0]:
        choice = next(
            ((span, record) for span, record in variants if span <= remaining + tolerance),
            None,
        )
        if choice is None:
            break
        selected.append(choice)
        remaining = max(0.0, remaining - choice[0])
    return selected, remaining


def _build_connector_route(context, route, kit, graph, analyses) -> BuildResult:
    preferred_up = _preferred_up(route.source_object, route.up_mode)
    fitting_plans = _plan_connector_fittings(
        graph, analyses, route, kit, preferred_up
    )
    straight_records = kit_module_records(kit, "STRAIGHT")
    if not straight_records:
        raise ValueError("The connector kit has no calibrated Straight module.")

    edge_plans = []
    total_gap = 0.0
    for a, b in graph.edges:
        direction = Vector(normalized(sub(graph.points[b], graph.points[a])))
        start_clearance = (
            fitting_plans[a].clearances.get(b, 0.0) if a in fitting_plans else 0.0
        )
        end_clearance = (
            fitting_plans[b].clearances.get(a, 0.0) if b in fitting_plans else 0.0
        )
        edge_length = distance(graph.points[a], graph.points[b])
        available = edge_length - start_clearance - end_clearance
        if available <= 1.0e-6:
            edge_plans.append((a, b, direction, start_clearance, [], 0.0))
            continue
        selected, remainder = _pack_straight_variants(
            straight_records, available, route.route_scale
        )
        edge_plans.append((a, b, direction, start_clearance, selected, remainder))
        total_gap += remainder

    clamp_record = next(iter(kit_module_records(kit, "CLAMP")), None)
    clamp_total = 0
    if route.add_clamps and clamp_record is not None:
        for a, b in graph.edges:
            clamp_total += len(
                clamp_distances(
                    distance(graph.points[a], graph.points[b]),
                    route.clamp_spacing,
                    route.clamp_margin,
                )
            )
    planned_count = (
        len(fitting_plans)
        + sum(len(plan[4]) for plan in edge_plans)
        + clamp_total
    )
    if planned_count > route.max_pieces:
        raise ValueError(
            f"Connector assembly would create {planned_count:,} pieces, above the safety limit of {route.max_pieces:,}."
        )

    collection = ensure_generated_collection(context.scene, route)
    clear_generated(route)
    generated = []
    for plan in fitting_plans.values():
        generated.append(
            _new_generated_object(
                plan.record.template,
                collection,
                route.uid,
                plan.record.role,
                plan.matrix,
                len(generated),
            )
        )

    for a, b, direction, start_clearance, selected, remainder in edge_plans:
        cursor = Vector(graph.points[a]) + direction * start_clearance
        for span, record in selected:
            matrix, actual_span = _straight_piece_matrix(
                record,
                kit,
                cursor,
                direction,
                preferred_up,
                route.route_scale,
            )
            if matrix is None:
                continue
            generated.append(
                _new_generated_object(
                    record.template,
                    collection,
                    route.uid,
                    "STRAIGHT",
                    matrix,
                    len(generated),
                )
            )
            cursor += direction * actual_span

    if route.add_clamps and clamp_record is not None:
        for a, b in graph.edges:
            start = Vector(graph.points[a])
            direction = Vector(normalized(sub(graph.points[b], graph.points[a])))
            edge_length = distance(graph.points[a], graph.points[b])
            for along in clamp_distances(
                edge_length, route.clamp_spacing, route.clamp_margin
            ):
                matrix = _piece_matrix(
                    clamp_record.template,
                    kit,
                    start + direction * along,
                    direction,
                    preferred_up,
                    route.route_scale,
                )
                generated.append(
                    _new_generated_object(
                        clamp_record.template,
                        collection,
                        route.uid,
                        "CLAMP",
                        matrix,
                        len(generated),
                    )
                )

    triangle_count = sum(_object_triangles(obj) for obj in generated)
    material_slots = sum(len(obj.material_slots) for obj in generated)
    signature = _route_signature(graph, route, kit)
    route.point_count = len(graph.points)
    route.segment_count = len(graph.edges)
    route.component_count = len(graph.components)
    route.generated_piece_count = len(generated)
    route.generated_triangle_count = triangle_count
    route.generated_material_slot_count = material_slots
    route.total_length = graph.total_length
    route.last_signature = signature
    if total_gap > 0.002:
        route.status = (
            f"Built {len(generated):,} pieces — {total_gap:.3f} m unmatched; add a shorter Straight variant"
        )
    else:
        route.status = f"Built {len(generated):,} socket-connected pieces"
    return BuildResult(graph, len(generated), triangle_count, material_slots, signature)


def validate_route(route, kit) -> tuple[RouteGraph, list[RouteProblem]]:
    problems: list[RouteProblem] = []
    source = route.source_object
    if kit is None:
        return RouteGraph(), [RouteProblem("ERROR", "NO_KIT", "Assign a valid kit to this route.")]
    connector_mode = bool(kit.modules)
    if connector_mode:
        expected = {
            "STRAIGHT": 2,
            "ELBOW_45": 2,
            "ELBOW_90": 2,
            "TEE": 3,
            "CROSS": 4,
            "END_CAP": 1,
        }
        if not kit_module_records(kit, "STRAIGHT"):
            problems.append(
                RouteProblem("ERROR", "NO_STRAIGHT", "The kit has no enabled Straight module.")
            )
        for item in kit.modules:
            module = item.object
            if not item.enabled:
                continue
            if module is None or module.type != "MESH":
                problems.append(
                    RouteProblem(
                        "ERROR", "MODULE_NOT_MESH", "Every enabled module must reference a Mesh object.", item.name
                    )
                )
                continue
            if item.role == "UNKNOWN":
                problems.append(
                    RouteProblem("ERROR", "MODULE_ROLE_MISSING", "Assign a role to this module.", module.name)
                )
                continue
            required = expected.get(item.role)
            if required is not None and len(socket_objects(module)) != required:
                problems.append(
                    RouteProblem(
                        "ERROR",
                        "MODULE_SOCKET_COUNT",
                        f"{item.role} requires {required} connector sockets; found {len(socket_objects(module))}.",
                        module.name,
                    )
                )
    else:
        if kit.straight is None:
            problems.append(RouteProblem("ERROR", "NO_STRAIGHT", "The active kit has no Straight module."))
        module_roles = (
            ("Straight", kit.straight),
            ("45° Elbow", kit.elbow_45),
            ("90° Elbow", kit.elbow_90),
            ("T-Junction", kit.tee),
            ("Cross", kit.cross),
            ("End Cap", kit.end_cap),
            ("Clamp", kit.clamp),
        )
        for role, module in module_roles:
            if module is not None and module.type != "MESH":
                problems.append(
                    RouteProblem(
                        "ERROR",
                        "MODULE_NOT_MESH",
                        f"{role} must reference a Mesh object, not {module.type}.",
                        module.name,
                    )
                )
    if not axes_are_valid(kit):
        problems.append(
            RouteProblem(
                "ERROR",
                "KIT_AXES_CONFLICT",
                "Forward Axis and Up Axis cannot use the same local axis.",
                kit.name,
            )
        )
    if not kit.calibrated:
        problems.append(
            RouteProblem(
                "WARNING",
                "KIT_NOT_CALIBRATED",
                "Calibrate the kit before production use; current manual dimensions will be used.",
                kit.name,
            )
        )
    if source is None:
        return RouteGraph(), problems + [
            RouteProblem("ERROR", "NO_SKELETON", "Assign a Curve or Mesh skeleton.", route.name)
        ]
    if source.type not in {"CURVE", "MESH"}:
        return RouteGraph(), problems + [
            RouteProblem(
                "ERROR",
                "UNSUPPORTED_SKELETON",
                f"{source.name} is {source.type}; Route Builder accepts Curve or Mesh objects.",
                source.name,
            )
        ]

    graph = extract_route_graph(source, route.merge_distance)
    if not graph.edges:
        problems.append(
            RouteProblem(
                "ERROR",
                "EMPTY_ROUTE",
                "The skeleton has no usable edges. In Edit Mode select edges, or leave all edges deselected to use everything.",
                source.name,
            )
        )
        return graph, problems

    analyses = analyze_graph(graph, route.straight_tolerance)
    for analysis in analyses.values():
        if analysis.degree > 4:
            problems.append(
                RouteProblem(
                    "ERROR",
                    "UNSUPPORTED_BRANCH_DEGREE",
                    f"A route node has {analysis.degree} branches; split it into Tee/Cross nodes with at most four sockets.",
                    source.name,
                )
            )
            break
    needed = {analysis.kind for analysis in analyses.values()}
    if connector_mode:
        role_requirements = {
            "ELBOW_45": (kit_module_records(kit, "ELBOW_45") or kit_module_records(kit, "ELBOW_90"), "45° elbow"),
            "ELBOW_90": (kit_module_records(kit, "ELBOW_90") or kit_module_records(kit, "ELBOW_45"), "90° elbow"),
            "TEE": (kit_module_records(kit, "TEE"), "T-junction"),
            "CROSS": (kit_module_records(kit, "CROSS"), "cross junction"),
            "END": (kit_module_records(kit, "END_CAP") if route.add_end_caps else True, "end cap"),
        }
    else:
        role_requirements = {
            "ELBOW_45": (kit.elbow_45 or kit.elbow_90, "45° elbow"),
            "ELBOW_90": (kit.elbow_90 or kit.elbow_45, "90° elbow"),
            "TEE": (kit.tee, "T-junction"),
            "CROSS": (kit.cross, "cross junction"),
            "END": (kit.end_cap if route.add_end_caps else True, "end cap"),
        }
    for kind, (template, label) in role_requirements.items():
        if kind in needed and not template:
            problems.append(
                RouteProblem(
                    "WARNING",
                    f"MISSING_{kind}",
                    f"The route needs a {label}, but the kit does not provide one. That fitting will be skipped.",
                    kit.name,
                )
            )
    clamp_available = bool(kit_module_records(kit, "CLAMP")) if connector_mode else kit.clamp is not None
    if route.add_clamps and not clamp_available:
        problems.append(
            RouteProblem(
                "INFO",
                "NO_CLAMP",
                "Clamp generation is enabled, but the kit has no Clamp / Support object.",
                kit.name,
            )
        )
    if len(graph.components) > 1:
        problems.append(
            RouteProblem(
                "INFO",
                "MULTIPLE_COMPONENTS",
                f"The skeleton contains {len(graph.components)} disconnected route components.",
                source.name,
            )
        )
    for edge in graph.edges:
        edge_length = distance(graph.points[edge[0]], graph.points[edge[1]])
        practical_minimum = kit.module_length * 0.1
        if not connector_mode:
            practical_minimum = max(practical_minimum, kit.junction_clearance * 2.0)
        if edge_length < practical_minimum:
            problems.append(
                RouteProblem(
                    "WARNING",
                    "SHORT_SEGMENT",
                    f"A {edge_length:.3f} m segment is shorter than the selected kit's practical fitting space.",
                    source.name,
                )
            )
            break
    scale = source.matrix_world.to_scale()
    if max(scale) - min(scale) > 1.0e-4:
        problems.append(
            RouteProblem(
                "WARNING",
                "NON_UNIFORM_SKELETON_SCALE",
                "The skeleton has non-uniform scale. Apply scale for predictable merge distances and spacing.",
                source.name,
            )
        )
    return graph, problems


def build_route(context, route, kit) -> BuildResult:
    graph, problems = validate_route(route, kit)
    errors = [problem for problem in problems if problem.severity == "ERROR"]
    if errors:
        raise ValueError(errors[0].message)

    analyses = analyze_graph(graph, route.straight_tolerance)
    if kit.modules:
        return _build_connector_route(context, route, kit, graph, analyses)
    planning_analyses = dict(analyses)
    for index, analysis in analyses.items():
        fitting_available = _template_for_kind(kit, analysis.kind) is not None
        if analysis.kind == "END" and not route.add_end_caps:
            fitting_available = False
        if analysis.kind in {"END", "ELBOW_45", "ELBOW_90", "TEE", "CROSS"} and not fitting_available:
            planning_analyses[index] = replace(analysis, kind="STRAIGHT")
    module_length = kit.module_length * route.route_scale
    clearance = kit.junction_clearance * route.route_scale
    modules = plan_all_modules(
        graph,
        planning_analyses,
        module_length,
        clearance,
        route.fit_mode,
        route.fill_remainder,
    )
    fitting_nodes = [
        analysis
        for analysis in analyses.values()
        if analysis.kind not in {"ISOLATED", "STRAIGHT"}
        and not (analysis.kind == "END" and not route.add_end_caps)
        and _template_for_kind(kit, analysis.kind) is not None
    ]
    clamp_total = 0
    if route.add_clamps and kit.clamp is not None:
        for edge in graph.edges:
            clamp_total += len(
                clamp_distances(
                    distance(graph.points[edge[0]], graph.points[edge[1]]),
                    route.clamp_spacing,
                    route.clamp_margin,
                )
            )
    planned_count = len(modules) + len(fitting_nodes) + clamp_total
    if planned_count > route.max_pieces:
        raise ValueError(
            f"Generation would create {planned_count:,} pieces, above the safety limit "
            f"of {route.max_pieces:,}. Increase module length or the route limit."
        )

    collection = ensure_generated_collection(context.scene, route)
    clear_generated(route)
    preferred_up = _preferred_up(route.source_object, route.up_mode)
    generated = []

    for placement in modules:
        matrix = _piece_matrix(
            kit.straight,
            kit,
            placement.center,
            placement.direction,
            preferred_up,
            route.route_scale,
            placement.stretch,
        )
        generated.append(
            _new_generated_object(
                kit.straight,
                collection,
                route.uid,
                "STRAIGHT",
                matrix,
                len(generated),
            )
        )

    for analysis in fitting_nodes:
        template = _template_for_kind(kit, analysis.kind)
        forward, up = _node_frame(analysis, preferred_up)
        matrix = _piece_matrix(
            template,
            kit,
            graph.points[analysis.index],
            forward,
            up,
            route.route_scale,
        )
        generated.append(
            _new_generated_object(
                template,
                collection,
                route.uid,
                analysis.kind,
                matrix,
                len(generated),
            )
        )

    if route.add_clamps and kit.clamp is not None:
        for a, b in graph.edges:
            start = graph.points[a]
            direction = normalized(sub(graph.points[b], start))
            edge_length = distance(start, graph.points[b])
            for along in clamp_distances(
                edge_length, route.clamp_spacing, route.clamp_margin
            ):
                center = add(start, mul(direction, along))
                matrix = _piece_matrix(
                    kit.clamp,
                    kit,
                    center,
                    direction,
                    preferred_up,
                    route.route_scale,
                )
                generated.append(
                    _new_generated_object(
                        kit.clamp,
                        collection,
                        route.uid,
                        "CLAMP",
                        matrix,
                        len(generated),
                    )
                )

    triangle_count = sum(_object_triangles(obj) for obj in generated)
    material_slots = sum(len(obj.material_slots) for obj in generated)
    signature = _route_signature(graph, route, kit)
    route.point_count = len(graph.points)
    route.segment_count = len(graph.edges)
    route.component_count = len(graph.components)
    route.generated_piece_count = len(generated)
    route.generated_triangle_count = triangle_count
    route.generated_material_slot_count = material_slots
    route.total_length = graph.total_length
    route.last_signature = signature
    route.status = f"Built {len(generated):,} pieces"
    return BuildResult(graph, len(generated), triangle_count, material_slots, signature)


def bake_route(context, route):
    collection = route.generated_collection
    source_objects = [
        obj
        for obj in collection.objects
        if obj.get("ctb_route_generated") == route.uid and obj.type == "MESH"
    ] if collection is not None else []
    if not source_objects:
        raise ValueError("Build the route before baking it.")

    baked_collection = bpy.data.collections.get("CTB_ROUTE_BAKED")
    if baked_collection is None:
        baked_collection = bpy.data.collections.new("CTB_ROUTE_BAKED")
        context.scene.collection.children.link(baked_collection)

    depsgraph = context.evaluated_depsgraph_get()
    baked_objects = []
    for source in source_objects:
        evaluated = source.evaluated_get(depsgraph)
        mesh = bpy.data.meshes.new_from_object(
            evaluated,
            preserve_all_data_layers=True,
            depsgraph=depsgraph,
        )
        baked = bpy.data.objects.new(f"{source.name}_BAKED", mesh)
        baked.matrix_world = source.matrix_world.copy()
        baked["ctb_route_baked_from"] = route.uid
        baked_collection.objects.link(baked)
        baked_objects.append(baked)

    result = baked_objects
    if route.bake_join and len(baked_objects) > 1:
        if context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.select_all(action="DESELECT")
        for obj in baked_objects:
            obj.select_set(True)
        context.view_layer.objects.active = baked_objects[0]
        with context.temp_override(
            active_object=baked_objects[0],
            object=baked_objects[0],
            selected_objects=baked_objects,
            selected_editable_objects=baked_objects,
        ):
            bpy.ops.object.join()
        baked_objects[0].name = f"{route.name}_BAKED"
        result = [baked_objects[0]]

    if route.source_object is not None and route.hide_source_after_bake:
        route.source_object.hide_set(True)
    if route.clear_generated_after_bake:
        clear_generated(route)
    route.status = f"Baked to {len(result)} mesh object(s)"
    return result
