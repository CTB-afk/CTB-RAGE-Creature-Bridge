from __future__ import annotations

from dataclasses import dataclass, replace
import hashlib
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


def calibrate_kit(kit) -> tuple[bool, str]:
    straight = kit.straight
    if straight is None or straight.type != "MESH":
        return False, "Assign a Mesh object to Straight before calibration."
    if not axes_are_valid(kit):
        return False, "Forward Axis and Up Axis must use different local axes."

    coordinates = [Vector(corner) for corner in straight.bound_box]
    axis = _axis_index(kit.forward_axis)
    scale = [abs(float(value)) for value in straight.scale]
    extents = [
        (max(point[i] for point in coordinates) - min(point[i] for point in coordinates))
        * scale[i]
        for i in range(3)
    ]
    module_length = extents[axis]
    if module_length <= 1.0e-6:
        return False, "The Straight module has no measurable length on the Forward Axis."
    other = [value for index, value in enumerate(extents) if index != axis]
    kit.module_length = module_length
    kit.nominal_radius = max(other, default=0.0) * 0.5

    fitting = kit.elbow_90 or kit.elbow_45 or kit.tee or kit.cross
    if fitting is not None:
        fitting_coords = [Vector(corner) for corner in fitting.bound_box]
        fitting_scale = abs(float(fitting.scale[axis]))
        fitting_extent = (
            max(point[axis] for point in fitting_coords)
            - min(point[axis] for point in fitting_coords)
        ) * fitting_scale
        kit.junction_clearance = max(kit.nominal_radius, fitting_extent * 0.5)
    else:
        kit.junction_clearance = max(kit.nominal_radius, module_length * 0.1)
    kit.calibrated = True
    return True, (
        f"Calibrated {kit.name}: {kit.module_length:.3f} m module, "
        f"{kit.junction_clearance:.3f} m fitting clearance."
    )


def validate_route(route, kit) -> tuple[RouteGraph, list[RouteProblem]]:
    problems: list[RouteProblem] = []
    source = route.source_object
    if kit is None:
        return RouteGraph(), [RouteProblem("ERROR", "NO_KIT", "Assign a valid kit to this route.")]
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
    needed = {analysis.kind for analysis in analyses.values()}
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
    if route.add_clamps and kit.clamp is None:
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
        if edge_length < max(kit.module_length * 0.1, kit.junction_clearance * 2.0):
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
