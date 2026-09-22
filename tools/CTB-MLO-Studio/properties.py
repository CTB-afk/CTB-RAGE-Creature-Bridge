import bpy


class CTBMLOIssueItem(bpy.types.PropertyGroup):
    severity: bpy.props.EnumProperty(
        name="Severity",
        items=(("INFO", "Info", ""), ("WARNING", "Warning", ""), ("ERROR", "Error", "")),
        default="INFO",
    )
    code: bpy.props.StringProperty(name="Code")
    subject: bpy.props.StringProperty(name="Subject")
    message: bpy.props.StringProperty(name="Message")


class CTBMLORoomItem(bpy.types.PropertyGroup):
    room_id: bpy.props.IntProperty(name="Room ID", default=-1)
    name: bpy.props.StringProperty(name="Name")
    entity_count: bpy.props.IntProperty(name="Entities", default=0)
    floor_id: bpy.props.IntProperty(name="Floor ID", default=0)
    object_count: bpy.props.IntProperty(default=0)
    mesh_object_count: bpy.props.IntProperty(default=0)
    triangle_count: bpy.props.IntProperty(default=0)
    material_count: bpy.props.IntProperty(default=0)
    material_slot_count: bpy.props.IntProperty(default=0)
    texture_count: bpy.props.IntProperty(default=0)
    shared_texture_count: bpy.props.IntProperty(default=0)
    exclusive_texture_count: bpy.props.IntProperty(default=0)
    large_texture_count: bpy.props.IntProperty(default=0)
    light_count: bpy.props.IntProperty(default=0)
    overlapping_light_count: bpy.props.IntProperty(default=0)
    context_object_count: bpy.props.IntProperty(default=0)
    estimated_texture_mb: bpy.props.FloatProperty(default=0.0)
    performance_score: bpy.props.IntProperty(default=0)
    performance_risk: bpy.props.StringProperty(default="LOW")
    recommendation: bpy.props.StringProperty(default="")
    portal_count: bpy.props.IntProperty(default=0)
    connected_rooms: bpy.props.StringProperty(default="")


class CTBMLOHeavyObjectItem(bpy.types.PropertyGroup):
    room_id: bpy.props.IntProperty(default=-1)
    room_name: bpy.props.StringProperty(default="")
    object_name: bpy.props.StringProperty(default="")
    triangle_count: bpy.props.IntProperty(default=0)


class CTBMLOVisibilityItem(bpy.types.PropertyGroup):
    object: bpy.props.PointerProperty(type=bpy.types.Object)
    was_hide_viewport: bpy.props.BoolProperty(default=False)
    was_hidden: bpy.props.BoolProperty(default=False)


class CTBMLOState(bpy.types.PropertyGroup):
    scan_ready: bpy.props.BoolProperty(default=False)
    sollumz_available: bpy.props.BoolProperty(default=False)
    mlo_found: bpy.props.BoolProperty(default=False)
    archetype_name: bpy.props.StringProperty(default="")
    object_count: bpy.props.IntProperty(default=0)
    mesh_object_count: bpy.props.IntProperty(default=0)
    triangle_count: bpy.props.IntProperty(default=0)
    material_count: bpy.props.IntProperty(default=0)
    material_slot_count: bpy.props.IntProperty(default=0)
    texture_count: bpy.props.IntProperty(default=0)
    large_texture_count: bpy.props.IntProperty(default=0)
    light_count: bpy.props.IntProperty(default=0)
    unique_mesh_data_count: bpy.props.IntProperty(default=0)
    instanced_mesh_object_count: bpy.props.IntProperty(default=0)
    estimated_texture_mb: bpy.props.FloatProperty(default=0.0)
    room_count: bpy.props.IntProperty(default=0)
    portal_count: bpy.props.IntProperty(default=0)
    entity_count: bpy.props.IntProperty(default=0)
    entity_set_count: bpy.props.IntProperty(default=0)
    collision_material_count: bpy.props.IntProperty(default=0)
    issue_count_error: bpy.props.IntProperty(default=0)
    issue_count_warning: bpy.props.IntProperty(default=0)
    issue_count_info: bpy.props.IntProperty(default=0)
    room_index: bpy.props.IntProperty(default=0, min=0)
    room_context_padding: bpy.props.FloatProperty(
        name="Context Padding",
        description="Extra world-space distance around room bounds for context isolation",
        default=0.15,
        min=0.0,
        max=5.0,
        subtype="DISTANCE",
    )
    isolation_active: bpy.props.BoolProperty(default=False)
    rooms: bpy.props.CollectionProperty(type=CTBMLORoomItem)
    heavy_objects: bpy.props.CollectionProperty(type=CTBMLOHeavyObjectItem)
    visibility_backup: bpy.props.CollectionProperty(type=CTBMLOVisibilityItem)
    issues: bpy.props.CollectionProperty(type=CTBMLOIssueItem)


_CLASSES = (
    CTBMLOIssueItem,
    CTBMLORoomItem,
    CTBMLOHeavyObjectItem,
    CTBMLOVisibilityItem,
    CTBMLOState,
)


def register():
    for cls in _CLASSES:
        bpy.utils.register_class(cls)
    bpy.types.Scene.ctb_mlo_studio = bpy.props.PointerProperty(type=CTBMLOState)


def unregister():
    if hasattr(bpy.types.Scene, "ctb_mlo_studio"):
        del bpy.types.Scene.ctb_mlo_studio
    for cls in reversed(_CLASSES):
        bpy.utils.unregister_class(cls)
