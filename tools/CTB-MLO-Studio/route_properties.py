import bpy


_AXIS_ITEMS = (
    ("POS_X", "+X", "Local positive X axis"),
    ("NEG_X", "-X", "Local negative X axis"),
    ("POS_Y", "+Y", "Local positive Y axis"),
    ("NEG_Y", "-Y", "Local negative Y axis"),
    ("POS_Z", "+Z", "Local positive Z axis"),
    ("NEG_Z", "-Z", "Local negative Z axis"),
)

_MODULE_ROLE_ITEMS = (
    ("UNKNOWN", "Unassigned", "Set the purpose of this modular piece"),
    ("STRAIGHT", "Straight", "Repeatable straight module; multiple lengths are supported"),
    ("ELBOW_45", "45° Elbow", "Two-socket 45 degree bend"),
    ("ELBOW_90", "90° Elbow", "Two-socket 90 degree bend"),
    ("TEE", "T-Junction", "Three-socket branch fitting"),
    ("CROSS", "Cross", "Four-socket branch fitting"),
    ("END_CAP", "End Cap", "One-socket route termination"),
    ("CLAMP", "Clamp / Support", "Decoration placed along straight spans"),
)


class CTBRouteIssueItem(bpy.types.PropertyGroup):
    severity: bpy.props.EnumProperty(
        name="Severity",
        items=(("INFO", "Info", ""), ("WARNING", "Warning", ""), ("ERROR", "Error", "")),
        default="INFO",
    )
    code: bpy.props.StringProperty(name="Code")
    message: bpy.props.StringProperty(name="Message")
    subject: bpy.props.StringProperty(name="Subject")


class CTBRouteModuleItem(bpy.types.PropertyGroup):
    name: bpy.props.StringProperty(name="Module Name", default="Module")
    object: bpy.props.PointerProperty(name="Object", type=bpy.types.Object)
    role: bpy.props.EnumProperty(name="Role", items=_MODULE_ROLE_ITEMS, default="UNKNOWN")
    enabled: bpy.props.BoolProperty(name="Enabled", default=True)
    socket_count: bpy.props.IntProperty(name="Sockets", default=0, min=0)
    calibrated_length: bpy.props.FloatProperty(
        name="Socket Length", default=0.0, min=0.0, subtype="DISTANCE"
    )
    calibration_status: bpy.props.StringProperty(default="Not calibrated")


class CTBRouteKitItem(bpy.types.PropertyGroup):
    name: bpy.props.StringProperty(name="Kit Name", default="Route Kit")
    modules: bpy.props.CollectionProperty(type=CTBRouteModuleItem)
    module_index: bpy.props.IntProperty(default=0, min=0)
    straight: bpy.props.PointerProperty(name="Straight", type=bpy.types.Object)
    elbow_45: bpy.props.PointerProperty(name="45° Elbow", type=bpy.types.Object)
    elbow_90: bpy.props.PointerProperty(name="90° Elbow", type=bpy.types.Object)
    tee: bpy.props.PointerProperty(name="T-Junction", type=bpy.types.Object)
    cross: bpy.props.PointerProperty(name="Cross", type=bpy.types.Object)
    end_cap: bpy.props.PointerProperty(name="End Cap", type=bpy.types.Object)
    clamp: bpy.props.PointerProperty(name="Clamp / Support", type=bpy.types.Object)
    forward_axis: bpy.props.EnumProperty(
        name="Forward Axis",
        description="Local axis that follows the route",
        items=_AXIS_ITEMS,
        default="POS_X",
    )
    up_axis: bpy.props.EnumProperty(
        name="Up Axis",
        description="Local axis that should point toward the route up direction",
        items=_AXIS_ITEMS,
        default="POS_Z",
    )
    module_length: bpy.props.FloatProperty(
        name="Module Length",
        description="Calibrated length of the straight module along the forward axis",
        default=1.0,
        min=0.001,
        soft_max=20.0,
        subtype="DISTANCE",
    )
    nominal_radius: bpy.props.FloatProperty(
        name="Nominal Radius",
        description="Approximate pipe or duct radius used for reporting and defaults",
        default=0.1,
        min=0.0,
        soft_max=5.0,
        subtype="DISTANCE",
    )
    junction_clearance: bpy.props.FloatProperty(
        name="Fitting Clearance",
        description="Distance reserved at each end of a segment for elbows and junctions",
        default=0.2,
        min=0.0,
        soft_max=10.0,
        subtype="DISTANCE",
    )
    calibrated: bpy.props.BoolProperty(name="Calibrated", default=False)


class CTBRouteSystemItem(bpy.types.PropertyGroup):
    uid: bpy.props.StringProperty(name="Route ID")
    name: bpy.props.StringProperty(name="Name", default="Route")
    source_object: bpy.props.PointerProperty(name="Skeleton", type=bpy.types.Object)
    generated_collection: bpy.props.PointerProperty(
        name="Generated Collection", type=bpy.types.Collection
    )
    kit_index: bpy.props.IntProperty(name="Kit", default=0, min=0)
    enabled: bpy.props.BoolProperty(name="Enabled", default=True)
    engine_mode: bpy.props.EnumProperty(
        name="Route Engine",
        description="Generation backend used by this route",
        items=(
            ("LEGACY", "Python Connector", "Existing connector/object builder"),
            (
                "GEOMETRY_NODES",
                "Geometry Nodes",
                "v0.7 live procedural instance preview",
            ),
        ),
        default="LEGACY",
    )
    auto_update: bpy.props.BoolProperty(
        name="Live Update",
        description="Rebuild this route after its Curve or Mesh skeleton changes",
        default=True,
    )
    fit_mode: bpy.props.EnumProperty(
        name="Module Placement",
        items=(
            ("REPEAT", "Repeat Exact", "Repeat full-size modules end-to-end and optionally fit only the final remainder"),
            ("FIT", "Fit Entire Span", "Slightly scale every module so the complete span closes evenly"),
        ),
        default="REPEAT",
    )
    fill_remainder: bpy.props.BoolProperty(
        name="Fill Final Gap",
        description="Add one forward-scaled final module for the remaining distance; disable to use full-size modules only",
        default=True,
    )
    route_scale: bpy.props.FloatProperty(
        name="Route Scale", default=1.0, min=0.001, soft_max=10.0
    )
    merge_distance: bpy.props.FloatProperty(
        name="Merge Distance",
        description="Weld Curve endpoints or Mesh vertices closer than this distance",
        default=0.01,
        min=0.00001,
        soft_max=1.0,
        subtype="DISTANCE",
    )
    straight_tolerance: bpy.props.FloatProperty(
        name="Straight Tolerance",
        description="Maximum bend angle still treated as straight",
        default=5.0,
        min=0.1,
        max=30.0,
    )
    up_mode: bpy.props.EnumProperty(
        name="Up Direction",
        items=(
            ("WORLD_Z", "World Z", "Keep fittings upright relative to world Z"),
            ("SOURCE_Z", "Skeleton Z", "Use the skeleton object's local Z direction"),
        ),
        default="WORLD_Z",
    )
    add_end_caps: bpy.props.BoolProperty(name="End Caps", default=True)
    add_clamps: bpy.props.BoolProperty(name="Clamps", default=True)
    clamp_spacing: bpy.props.FloatProperty(
        name="Clamp Spacing",
        default=2.0,
        min=0.01,
        soft_max=20.0,
        subtype="DISTANCE",
    )
    clamp_margin: bpy.props.FloatProperty(
        name="Clamp End Margin",
        default=0.2,
        min=0.0,
        soft_max=5.0,
        subtype="DISTANCE",
    )
    max_pieces: bpy.props.IntProperty(
        name="Safety Piece Limit",
        description="Abort generation before an accidental tiny module creates too many objects",
        default=5000,
        min=10,
        max=100000,
    )
    bake_join: bpy.props.BoolProperty(
        name="Join Baked Meshes",
        description="Join realized output into one mesh after baking",
        default=True,
    )
    hide_source_after_bake: bpy.props.BoolProperty(
        name="Hide Skeleton After Bake", default=True
    )
    clear_generated_after_bake: bpy.props.BoolProperty(
        name="Clear Live Output After Bake", default=False
    )
    last_signature: bpy.props.StringProperty(default="")
    status: bpy.props.StringProperty(default="Not built")
    point_count: bpy.props.IntProperty(default=0)
    segment_count: bpy.props.IntProperty(default=0)
    component_count: bpy.props.IntProperty(default=0)
    generated_piece_count: bpy.props.IntProperty(default=0)
    generated_triangle_count: bpy.props.IntProperty(default=0)
    generated_material_slot_count: bpy.props.IntProperty(default=0)
    total_length: bpy.props.FloatProperty(default=0.0)


class CTBRouteBuilderState(bpy.types.PropertyGroup):
    kits: bpy.props.CollectionProperty(type=CTBRouteKitItem)
    kit_index: bpy.props.IntProperty(default=0, min=0)
    routes: bpy.props.CollectionProperty(type=CTBRouteSystemItem)
    route_index: bpy.props.IntProperty(default=0, min=0)
    issues: bpy.props.CollectionProperty(type=CTBRouteIssueItem)
    issue_count_error: bpy.props.IntProperty(default=0)
    issue_count_warning: bpy.props.IntProperty(default=0)
    issue_count_info: bpy.props.IntProperty(default=0)
    show_advanced: bpy.props.BoolProperty(
        name="Advanced",
        description="Show connector, socket and diagnostic controls",
        default=False,
    )


_CLASSES = (
    CTBRouteIssueItem,
    CTBRouteModuleItem,
    CTBRouteKitItem,
    CTBRouteSystemItem,
    CTBRouteBuilderState,
)


def register():
    for cls in _CLASSES:
        bpy.utils.register_class(cls)
    bpy.types.Scene.ctb_route_builder = bpy.props.PointerProperty(
        type=CTBRouteBuilderState
    )


def unregister():
    if hasattr(bpy.types.Scene, "ctb_route_builder"):
        del bpy.types.Scene.ctb_route_builder
    for cls in reversed(_CLASSES):
        bpy.utils.unregister_class(cls)
