from __future__ import annotations

import math

import bpy
from mathutils import Matrix, Vector

from . import builder


_PREVIEW_TAG = "ctb_route_gn_preview"
_PROXY_TAG = "ctb_route_gn_proxy"
_NODE_GROUP_TAG = "ctb_route_gn_group"


def _tagged_objects(route_uid: str, tag: str):
    return [
        obj
        for obj in bpy.data.objects
        if obj.get(tag) == route_uid
    ]


def preview_object(route_uid: str):
    objects = _tagged_objects(route_uid, _PREVIEW_TAG)
    return objects[0] if objects else None


def proxy_object(route_uid: str):
    objects = _tagged_objects(route_uid, _PROXY_TAG)
    return objects[0] if objects else None


def clear_preview(route_uid: str) -> int:
    """Remove only Geometry Nodes preview resources owned by one route."""
    removed = 0
    for obj in list(bpy.data.objects):
        if obj.get(_PREVIEW_TAG) == route_uid or obj.get(_PROXY_TAG) == route_uid:
            data = obj.data
            bpy.data.objects.remove(obj, do_unlink=True)
            removed += 1
            if isinstance(data, bpy.types.Mesh) and data.users == 0:
                bpy.data.meshes.remove(data)

    for group in list(bpy.data.node_groups):
        if group.get(_NODE_GROUP_TAG) == route_uid and group.users == 0:
            bpy.data.node_groups.remove(group)
    return removed


def _straight_record(kit):
    records = builder.kit_module_records(kit, "STRAIGHT")
    if not records:
        return None
    if kit.straight is not None:
        for record in records:
            if record.template == kit.straight:
                return record
    return max(records, key=lambda record: record.span_length)


def _socket_center(record) -> Vector:
    if not record.sockets:
        return Vector((0.0, 0.0, 0.0))
    if len(record.sockets) == 1:
        return record.sockets[0].position.copy()

    positions = [socket.position for socket in record.sockets]
    first, second = max(
        (
            (a, b)
            for a in range(len(positions))
            for b in range(a + 1, len(positions))
        ),
        key=lambda pair: (positions[pair[1]] - positions[pair[0]]).length,
    )
    return (positions[first] + positions[second]) * 0.5


def _create_proxy(context, route, record, route_scale: float):
    template = record.template
    mesh = template.data.copy()
    mesh.name = f"CTB_GN_PROXY_{route.uid[:8]}_Mesh"

    center = _socket_center(record)
    source_scale = Matrix.Diagonal(
        (
            float(template.scale.x) * route_scale,
            float(template.scale.y) * route_scale,
            float(template.scale.z) * route_scale,
            1.0,
        )
    )
    mesh.transform(source_scale @ Matrix.Translation(-center))
    mesh.update()

    proxy = bpy.data.objects.new(f"CTB_GN_PROXY_{route.uid[:8]}", mesh)
    proxy[_PROXY_TAG] = route.uid
    proxy["ctb_route_generated"] = route.uid
    proxy["ctb_route_role"] = "GN_PROXY"
    proxy.hide_render = True
    proxy.display_type = "WIRE"
    context.scene.collection.objects.link(proxy)

    try:
        proxy.hide_set(True)
    except RuntimeError:
        pass
    return proxy


def _axis_letter(axis: str) -> str:
    return axis[-1]


def _needs_negation(axis: str) -> bool:
    return axis.startswith("NEG")


def _vector_with_optional_negation(nodes, links, source_socket, negative: bool, location):
    if not negative:
        return source_socket
    node = nodes.new("ShaderNodeVectorMath")
    node.operation = "SCALE"
    node.location = location
    node.label = "Flip Axis"
    links.new(source_socket, node.inputs["Vector"])
    node.inputs["Scale"].default_value = -1.0
    return node.outputs["Vector"]


def _new_geometry_group(route, source, proxy, kit, spacing: float):
    name = f"CTB_Route_GN_{route.uid[:8]}"
    group = bpy.data.node_groups.new(name, "GeometryNodeTree")
    group.is_modifier = True
    group[_NODE_GROUP_TAG] = route.uid

    group.interface.new_socket(
        name="Geometry",
        in_out="INPUT",
        socket_type="NodeSocketGeometry",
    )
    group.interface.new_socket(
        name="Geometry",
        in_out="OUTPUT",
        socket_type="NodeSocketGeometry",
    )

    nodes = group.nodes
    links = group.links
    nodes.clear()

    input_node = nodes.new("NodeGroupInput")
    input_node.location = (-1100, 420)
    input_node.label = "Modifier Geometry"

    output_node = nodes.new("NodeGroupOutput")
    output_node.location = (900, 180)

    source_info = nodes.new("GeometryNodeObjectInfo")
    source_info.location = (-1100, 120)
    source_info.transform_space = "RELATIVE"
    source_info.inputs["Object"].default_value = source
    source_info.inputs["As Instance"].default_value = False
    source_info.label = "Route Path"

    curve_socket = source_info.outputs["Geometry"]
    if source.type == "MESH":
        mesh_to_curve = nodes.new("GeometryNodeMeshToCurve")
        mesh_to_curve.location = (-880, 120)
        links.new(source_info.outputs["Geometry"], mesh_to_curve.inputs["Mesh"])
        curve_socket = mesh_to_curve.outputs["Curve"]

    curve_length = nodes.new("GeometryNodeCurveLength")
    curve_length.location = (-650, 420)
    links.new(curve_socket, curve_length.inputs["Curve"])

    divide = nodes.new("ShaderNodeMath")
    divide.operation = "DIVIDE"
    divide.location = (-440, 420)
    links.new(curve_length.outputs["Length"], divide.inputs[0])
    divide.inputs[1].default_value = spacing

    floor = nodes.new("ShaderNodeMath")
    floor.operation = "FLOOR"
    floor.location = (-240, 420)
    links.new(divide.outputs[0], floor.inputs[0])

    mesh_line = nodes.new("GeometryNodeMeshLine")
    mesh_line.location = (-30, 420)
    mesh_line.mode = "OFFSET"
    links.new(floor.outputs[0], mesh_line.inputs["Count"])
    mesh_line.inputs["Start Location"].default_value = (0.0, 0.0, 0.0)
    mesh_line.inputs["Offset"].default_value = (0.0, 0.0, 0.0)

    index = nodes.new("GeometryNodeInputIndex")
    index.location = (-430, -40)

    distance_mul = nodes.new("ShaderNodeMath")
    distance_mul.operation = "MULTIPLY"
    distance_mul.location = (-230, -40)
    links.new(index.outputs["Index"], distance_mul.inputs[0])
    distance_mul.inputs[1].default_value = spacing

    half_add = nodes.new("ShaderNodeMath")
    half_add.operation = "ADD"
    half_add.location = (-20, -40)
    links.new(distance_mul.outputs[0], half_add.inputs[0])
    half_add.inputs[1].default_value = spacing * 0.5

    sample = nodes.new("GeometryNodeSampleCurve")
    sample.location = (180, -80)
    sample.data_type = "FLOAT"
    sample.mode = "LENGTH"
    sample.use_all_curves = True
    links.new(curve_socket, sample.inputs["Curves"])
    links.new(half_add.outputs[0], sample.inputs["Length"])

    set_position = nodes.new("GeometryNodeSetPosition")
    set_position.location = (190, 390)
    links.new(mesh_line.outputs["Mesh"], set_position.inputs["Geometry"])
    links.new(sample.outputs["Position"], set_position.inputs["Position"])

    tangent = _vector_with_optional_negation(
        nodes,
        links,
        sample.outputs["Tangent"],
        _needs_negation(kit.forward_axis),
        (370, -110),
    )
    normal = _vector_with_optional_negation(
        nodes,
        links,
        sample.outputs["Normal"],
        _needs_negation(kit.up_axis),
        (370, -250),
    )

    axes = nodes.new("FunctionNodeAxesToRotation")
    axes.location = (540, -70)
    axes.primary_axis = _axis_letter(kit.forward_axis)
    axes.secondary_axis = _axis_letter(kit.up_axis)
    links.new(tangent, axes.inputs["Primary Axis"])
    links.new(normal, axes.inputs["Secondary Axis"])

    module_info = nodes.new("GeometryNodeObjectInfo")
    module_info.location = (220, 150)
    module_info.transform_space = "ORIGINAL"
    module_info.inputs["Object"].default_value = proxy
    module_info.inputs["As Instance"].default_value = True
    module_info.label = "Straight Module Proxy"

    instance = nodes.new("GeometryNodeInstanceOnPoints")
    instance.location = (650, 250)
    links.new(set_position.outputs["Geometry"], instance.inputs["Points"])
    links.new(module_info.outputs["Geometry"], instance.inputs["Instance"])
    links.new(axes.outputs["Rotation"], instance.inputs["Rotation"])

    links.new(instance.outputs["Instances"], output_node.inputs["Geometry"])
    return group


def build_straight_preview(context, route, kit):
    """Build v0.7 Geometry Nodes straight-instance preview for one route."""
    source = route.source_object
    if source is None or source.type not in {"CURVE", "MESH"}:
        raise ValueError("Geometry Nodes preview requires a Curve or Mesh route path.")
    if not kit.calibrated:
        raise ValueError("Run Auto Setup Selected Pieces before Geometry Nodes preview.")

    record = _straight_record(kit)
    if record is None or record.template is None:
        raise ValueError("The active kit has no calibrated Straight module.")

    spacing = max(record.span_length * route.route_scale, 1.0e-4)

    clear_preview(route.uid)
    proxy = _create_proxy(context, route, record, route.route_scale)

    host_mesh = bpy.data.meshes.new(f"CTB_GN_PREVIEW_{route.uid[:8]}_Mesh")
    preview = bpy.data.objects.new(f"CTB_GN_PREVIEW_{route.uid[:8]}", host_mesh)
    preview[_PREVIEW_TAG] = route.uid
    preview["ctb_route_generated"] = route.uid
    preview["ctb_route_role"] = "GN_PREVIEW"
    preview.matrix_world = source.matrix_world.copy()
    context.collection.objects.link(preview)

    group = _new_geometry_group(route, source, proxy, kit, spacing)
    modifier = preview.modifiers.new("CTB Route GN v0.7", type="NODES")
    modifier.node_group = group

    graph = builder.extract_route_graph(source, route.merge_distance)
    piece_count = max(0, int(math.floor(graph.total_length / spacing)))
    triangle_count = piece_count * builder._object_triangles(record.template)
    material_slots = piece_count * len(record.template.material_slots)

    route.point_count = len(graph.points)
    route.segment_count = len(graph.edges)
    route.component_count = len(graph.components) if graph.points else 0
    route.total_length = graph.total_length
    route.generated_piece_count = piece_count
    route.generated_triangle_count = triangle_count
    route.generated_material_slot_count = material_slots
    route.engine_mode = "GEOMETRY_NODES"
    route.status = (
        f"GN v0.7 live preview: {piece_count:,} exact Straight instances "
        f"@ {spacing:.3f} m"
    )

    return preview


def bake_preview(context, route):
    preview = preview_object(route.uid)
    if preview is None:
        raise ValueError("No Geometry Nodes preview exists for this route.")

    depsgraph = context.evaluated_depsgraph_get()
    evaluated = preview.evaluated_get(depsgraph)
    try:
        mesh = bpy.data.meshes.new_from_object(
            evaluated,
            preserve_all_data_layers=True,
            depsgraph=depsgraph,
        )
    except TypeError:
        mesh = bpy.data.meshes.new_from_object(evaluated, depsgraph=depsgraph)

    if mesh is None or not mesh.vertices:
        if mesh is not None and mesh.users == 0:
            bpy.data.meshes.remove(mesh)
        raise RuntimeError("Geometry Nodes preview did not evaluate to a mesh.")

    source = route.source_object
    baked = bpy.data.objects.new(f"{route.name}_GN_BAKED", mesh)
    baked.matrix_world = preview.matrix_world.copy()
    baked["ctb_route_baked"] = route.uid
    target_collection = (
        source.users_collection[0]
        if source is not None and source.users_collection
        else context.collection
    )
    target_collection.objects.link(baked)
    return baked
