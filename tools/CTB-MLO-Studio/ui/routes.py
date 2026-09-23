import textwrap

import bpy


def _format_int(value: int) -> str:
    return f"{value:,}"


def _draw_wrapped(layout, text: str, width: int = 52):
    for line in textwrap.wrap(text, width=width) or [""]:
        layout.label(text=line)


class CTB_UL_route_kits(bpy.types.UIList):
    def draw_item(
        self, context, layout, data, item, icon, active_data, active_propname, index
    ):
        row = layout.row(align=True)
        row.label(text=item.name or f"Kit {index + 1}", icon="PACKAGE")
        row.label(
            text="Ready" if item.calibrated else "Setup",
            icon="CHECKMARK" if item.calibrated else "TOOL_SETTINGS",
        )


class CTB_UL_route_systems(bpy.types.UIList):
    def draw_item(
        self, context, layout, data, item, icon, active_data, active_propname, index
    ):
        row = layout.row(align=True)
        row.prop(item, "enabled", text="")
        row.label(text=item.name or f"Route {index + 1}", icon="CURVE_DATA")
        row.label(text=f"{_format_int(item.generated_piece_count)} pcs")
        row.prop(item, "auto_update", text="", icon="FILE_REFRESH")


class CTB_UL_route_modules(bpy.types.UIList):
    def draw_item(
        self, context, layout, data, item, icon, active_data, active_propname, index
    ):
        row = layout.row(align=True)
        row.prop(item, "enabled", text="")
        row.label(text=item.name or f"Module {index + 1}", icon="MESH_CUBE")
        row.label(text=item.role.replace("_", " ").title())
        row.label(text=f"{item.socket_count} sockets")


class CTB_PT_route_builder(bpy.types.Panel):
    bl_label = "CTB Route Builder"
    bl_idname = "CTB_PT_route_builder"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "CTB MLO"

    def draw(self, context):
        layout = self.layout
        state = context.scene.ctb_route_builder

        intro = layout.box()
        intro.label(text="Modular Pipes, Vents, Conduits & Cable Trays", icon="MOD_CURVE")
        intro.label(text="Assign modules once, then extend the skeleton to repeat them live.")

        kit_box = layout.box()
        header = kit_box.row(align=True)
        header.label(text="1. Route Kit", icon="PACKAGE")
        header.operator("ctb_route.add_kit", text="", icon="ADD")
        header.operator("ctb_route.remove_kit", text="", icon="REMOVE")
        kit_box.template_list(
            "CTB_UL_route_kits",
            "",
            state,
            "kits",
            state,
            "kit_index",
            rows=2,
        )

        if state.kits and state.kit_index < len(state.kits):
            kit = state.kits[state.kit_index]
            kit_box.prop(kit, "name")
            modules_header = kit_box.row(align=True)
            modules_header.label(text="Modular Pieces", icon="MESH_CUBE")
            modules_header.operator(
                "ctb_route.add_selected_modules", text="Add Selected Pieces", icon="ADD"
            )
            modules_header.operator("ctb_route.remove_module", text="", icon="REMOVE")
            kit_box.template_list(
                "CTB_UL_route_modules",
                "",
                kit,
                "modules",
                kit,
                "module_index",
                rows=6,
            )
            if kit.modules and kit.module_index < len(kit.modules):
                module = kit.modules[kit.module_index]
                module_box = kit_box.box()
                module_box.prop(module, "object")
                module_box.prop(module, "name")
                module_box.prop(module, "role")
                module_box.prop(module, "enabled")
                select_row = module_box.row(align=True)
                select_row.operator(
                    "ctb_route.select_module", text="Select Piece", icon="RESTRICT_SELECT_OFF"
                )
                select_row.operator(
                    "ctb_route.select_module_sockets", text="Select Sockets", icon="EMPTY_ARROWS"
                )
                module_box.label(
                    text=f"Sockets: {module.socket_count} — {module.calibration_status}",
                    icon="SNAP_ON",
                )
                sockets = module_box.row(align=True)
                if module.role == "STRAIGHT":
                    sockets.operator(
                        "ctb_route.auto_straight_sockets",
                        text="Auto IN / OUT",
                        icon="DRIVER_DISTANCE",
                    )
                sockets.operator("ctb_route.add_socket", text="Add Socket", icon="EMPTY_ARROWS")
                sockets.operator(
                    "ctb_route.remove_selected_sockets", text="Remove Socket", icon="TRASH"
                )
                module_box.label(text="Socket local +X must point outward from the piece.")

            axes = kit_box.row(align=True)
            axes.prop(kit, "forward_axis")
            axes.prop(kit, "up_axis")
            if kit.forward_axis[-1] == kit.up_axis[-1]:
                warning = kit_box.row()
                warning.alert = True
                warning.label(text="Forward and Up must use different axes.", icon="ERROR")

            calibrate = kit_box.row()
            calibrate.scale_y = 1.2
            calibrate.operator("ctb_route.calibrate_kit", icon="DRIVER_DISTANCE")
            dimensions = kit_box.grid_flow(columns=2, align=True)
            dimensions.prop(kit, "module_length")
            dimensions.prop(kit, "nominal_radius")
        else:
            kit_box.label(text="Add a kit, select all modular pieces, then Add Selected Pieces.")

        route_box = layout.box()
        header = route_box.row(align=True)
        header.label(text="2. Route Systems", icon="CURVE_DATA")
        header.operator("ctb_route.remove", text="", icon="REMOVE")
        create = route_box.row(align=True)
        create.scale_y = 1.25
        create.operator("ctb_route.add_curve", text="New Route Curve", icon="ADD")
        create.operator(
            "ctb_route.register_selected", text="Add Route System", icon="MOD_CURVE"
        )
        route_box.template_list(
            "CTB_UL_route_systems",
            "",
            state,
            "routes",
            state,
            "route_index",
            rows=3,
        )

        if not state.routes or state.route_index >= len(state.routes):
            route_box.label(text="Select a Curve / Mesh skeleton, then Add Route System.")
            route_box.label(text="Or create a new Curve and extrude points in Edit Mode.")
            return

        route = state.routes[state.route_index]
        route_box.prop(route, "name")
        route_box.prop(route, "source_object")
        assigned = None
        if state.kits:
            assigned = state.kits[min(route.kit_index, len(state.kits) - 1)]
        assigned_row = route_box.row(align=True)
        assigned_row.label(text=f"Assigned Kit: {assigned.name if assigned else 'None'}")
        assigned_row.operator("ctb_route.assign_active_kit", text="Use Active Kit", icon="LINKED")

        primary = route_box.row(align=True)
        primary.scale_y = 1.3
        primary.prop(route, "auto_update", text="Live Route", toggle=True, icon="REC")
        primary.operator("ctb_route.build", text="Rebuild Now", icon="FILE_REFRESH")
        primary.operator("ctb_route.validate", text="Audit", icon="CHECKMARK")
        live = route_box.row(align=True)
        live.operator("ctb_route.select_source", text="Skeleton", icon="RESTRICT_SELECT_OFF")
        live.operator("ctb_route.select_output", text="Output", icon="OUTLINER_COLLECTION")
        route_box.label(text=route.status, icon="INFO")
        if route.auto_update:
            route_box.label(text="Edit skeleton length or branches: modules update automatically.", icon="PLAY")

        generation = route_box.box()
        generation.label(text="Generation Settings", icon="PREFERENCES")
        row = generation.row(align=True)
        if assigned is not None and assigned.modules:
            row.label(text="Connector Assembly: Exact Modules", icon="SNAP_ON")
        else:
            row.prop(route, "fit_mode")
        row.prop(route, "route_scale")
        if (assigned is None or not assigned.modules) and route.fit_mode == "REPEAT":
            generation.prop(route, "fill_remainder")
        row = generation.row(align=True)
        row.prop(route, "add_end_caps")
        row.prop(route, "add_clamps")
        if route.add_clamps:
            row = generation.row(align=True)
            row.prop(route, "clamp_spacing")
            row.prop(route, "clamp_margin")
        row = generation.row(align=True)
        row.prop(route, "up_mode")
        row.prop(route, "straight_tolerance")
        row = generation.row(align=True)
        row.prop(route, "merge_distance")
        row.prop(route, "max_pieces")

        stats = route_box.box()
        stats.label(text="Route Profile", icon="GRAPH")
        grid = stats.grid_flow(columns=2, align=True)
        grid.label(text=f"Points: {_format_int(route.point_count)}")
        grid.label(text=f"Segments: {_format_int(route.segment_count)}")
        grid.label(text=f"Components: {_format_int(route.component_count)}")
        grid.label(text=f"Length: {route.total_length:.2f} m")
        grid.label(text=f"Pieces: {_format_int(route.generated_piece_count)}")
        grid.label(text=f"Triangles: {_format_int(route.generated_triangle_count)}")
        grid.label(text=f"Material Slots: {_format_int(route.generated_material_slot_count)}")

        bake = route_box.box()
        bake.label(text="3. Bake for Export", icon="MESH_DATA")
        row = bake.row(align=True)
        row.prop(route, "bake_join")
        row.prop(route, "hide_source_after_bake")
        bake.prop(route, "clear_generated_after_bake")
        actions = bake.row(align=True)
        actions.scale_y = 1.2
        actions.operator("ctb_route.bake", icon="CHECKMARK")
        actions.operator("ctb_route.clear", icon="TRASH")

        if state.issues:
            issues = layout.box()
            issues.label(
                text=(
                    f"Route QA: {state.issue_count_error} errors / "
                    f"{state.issue_count_warning} warnings / {state.issue_count_info} info"
                ),
                icon="ERROR" if state.issue_count_error else "CHECKMARK",
            )
            for issue in state.issues[:10]:
                row = issues.row()
                row.alert = issue.severity == "ERROR"
                icon = "ERROR" if issue.severity == "ERROR" else "INFO"
                row.label(text=f"{issue.code} — {issue.subject}", icon=icon)
                _draw_wrapped(issues, issue.message)
            if len(state.issues) > 10:
                issues.label(text=f"+ {len(state.issues) - 10} more issues")


_CLASSES = (
    CTB_UL_route_kits,
    CTB_UL_route_systems,
    CTB_UL_route_modules,
    CTB_PT_route_builder,
)


def register():
    for cls in _CLASSES:
        bpy.utils.register_class(cls)


def unregister():
    for cls in reversed(_CLASSES):
        bpy.utils.unregister_class(cls)
