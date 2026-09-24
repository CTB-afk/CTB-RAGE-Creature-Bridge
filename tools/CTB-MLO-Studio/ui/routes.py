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

        # The default workflow intentionally hides connector internals:
        # assign a kit -> analyze once -> draw a route -> live rebuild -> bake.
        title = layout.box()
        title.label(text="Select pieces -> Auto Setup -> Draw route -> Bake.", icon="MOD_CURVE")

        kit_box = layout.box()
        header = kit_box.row(align=True)
        header.label(text="1. Kit", icon="PACKAGE")
        header.operator("ctb_route.add_kit", text="", icon="ADD")
        header.operator("ctb_route.remove_kit", text="", icon="REMOVE")

        if not state.kits:
            kit_box.label(text="Select ALL modular Mesh pieces in the viewport.")
            action = kit_box.row()
            action.scale_y = 1.45
            action.operator(
                "ctb_route.analyze_kit",
                text="Auto Setup Selected Pieces",
                icon="DRIVER_DISTANCE",
            )
        else:
            kit = state.kits[min(state.kit_index, len(state.kits) - 1)]

            if len(state.kits) > 1:
                kit_box.template_list(
                    "CTB_UL_route_kits",
                    "",
                    state,
                    "kits",
                    state,
                    "kit_index",
                    rows=2,
                )

            kit_box.prop(kit, "name", text="Name")
            kit_box.label(
                text="Select all kit Mesh pieces. CTB detects their roles and connectors.",
                icon="INFO",
            )

            analyze = kit_box.row()
            analyze.scale_y = 1.45
            analyze.operator(
                "ctb_route.analyze_kit",
                text="Auto Setup Selected Pieces",
                icon="DRIVER_DISTANCE",
            )

            counts = {}
            ignored = 0
            for item in kit.modules:
                if item.enabled:
                    counts[item.role] = counts.get(item.role, 0) + 1
                else:
                    ignored += 1

            if counts:
                detected = kit_box.box()
                detected.label(text="Detected Modules", icon="CHECKMARK")
                role_labels = (
                    ("STRAIGHT", "Straight"),
                    ("ELBOW_90", "Corner"),
                    ("ELBOW_45", "Soft Corner"),
                    ("TEE", "3-Way"),
                    ("CROSS", "4-Way"),
                    ("END_CAP", "End"),
                    ("CLAMP", "Support / Detail"),
                )
                grid = detected.grid_flow(columns=2, align=True)
                for role, label in role_labels:
                    count = counts.get(role, 0)
                    if count:
                        grid.label(text=f"{label}: {count}")
                if ignored:
                    grid.label(text=f"Needs review: {ignored}")

            status = kit_box.row()
            status.alert = not kit.calibrated
            status.label(
                text="Kit Ready" if kit.calibrated else "Setup Required",
                icon="CHECKMARK" if kit.calibrated else "INFO",
            )
            if kit.calibrated:
                status.label(text=f"Base length {kit.module_length:.3f} m")

        route_box = layout.box()
        route_box.label(text="2. Route", icon="CURVE_DATA")

        create = route_box.row(align=True)
        create.scale_y = 1.25
        create.operator("ctb_route.add_curve", text="New Route", icon="ADD")
        create.operator("ctb_route.register_selected", text="Use Selected", icon="MOD_CURVE")

        test = route_box.row()
        test.scale_y = 1.25
        test.enabled = bool(state.kits and state.kits[min(state.kit_index, len(state.kits) - 1)].calibrated)
        test.operator(
            "ctb_route.create_test",
            text="Generate Auto Test Route",
            icon="PLAY",
        )

        if state.routes:
            route_box.template_list(
                "CTB_UL_route_systems",
                "",
                state,
                "routes",
                state,
                "route_index",
                rows=2,
            )
            route = state.routes[min(state.route_index, len(state.routes) - 1)]
            route_box.prop(route, "source_object", text="Path")

            if state.kits:
                assigned = state.kits[min(route.kit_index, len(state.kits) - 1)]
                row = route_box.row(align=True)
                row.label(text=f"Kit: {assigned.name}", icon="PACKAGE")
                row.operator(
                    "ctb_route.assign_active_kit",
                    text="Use Active Kit",
                    icon="LINKED",
                )

            engine = route_box.box()
            engine.label(text="v0.7 Geometry Nodes Core", icon="NODETREE")
            row = engine.row(align=True)
            row.scale_y = 1.3
            row.operator(
                "ctb_route.build_gn_preview",
                text="Build GN Live Preview",
                icon="NODETREE",
            )
            row.operator(
                "ctb_route.build",
                text="Legacy Build",
                icon="MODIFIER",
            )
            engine.label(
                text=(
                    "Engine: Geometry Nodes (live instances)"
                    if route.engine_mode == "GEOMETRY_NODES"
                    else "Engine: Python Connector"
                ),
                icon="CHECKMARK" if route.engine_mode == "GEOMETRY_NODES" else "INFO",
            )
            if route.engine_mode == "GEOMETRY_NODES":
                engine.label(
                    text="Move/extrude the path: GN updates without Python rebuild.",
                    icon="FILE_REFRESH",
                )
            else:
                live = engine.row(align=True)
                live.prop(
                    route,
                    "auto_update",
                    text="Legacy Live Rebuild",
                    toggle=True,
                    icon="FILE_REFRESH",
                )

            controls = route_box.row(align=True)
            controls.operator(
                "ctb_route.select_source",
                text="Edit Path",
                icon="RESTRICT_SELECT_OFF",
            )
            controls.operator(
                "ctb_route.select_output",
                text="Select Output",
                icon="OUTLINER_COLLECTION",
            )
            controls.operator("ctb_route.validate", text="Audit", icon="CHECKMARK")

            status = route_box.row()
            status.label(text=route.status, icon="INFO")
            if route.auto_update:
                route_box.label(
                    text="Move or extrude path points; the route rebuilds automatically.",
                    icon="PLAY",
                )

            style = layout.box()
            style.label(text="3. Style", icon="PREFERENCES")
            if route.engine_mode == "GEOMETRY_NODES":
                style.label(
                    text="v0.7.0 Foundation: exact Straight instances first; corners follow next.",
                    icon="INFO",
                )
            row = style.row(align=True)
            row.prop(route, "route_scale", text="Scale")
            row.prop(route, "straight_tolerance", text="Gentle Angle")
            row = style.row(align=True)
            row.prop(route, "add_end_caps", text="End Caps")
            row.prop(route, "add_clamps", text="Supports / Details")
            if route.add_clamps:
                row = style.row(align=True)
                row.prop(route, "clamp_spacing", text="Spacing")
                row.prop(route, "clamp_margin", text="End Margin")

            profile = style.row(align=True)
            profile.label(text=f"{_format_int(route.generated_piece_count)} pieces")
            profile.label(text=f"{route.total_length:.2f} m")
            profile.label(text=f"{_format_int(route.generated_triangle_count)} tris")
        else:
            route = None
            route_box.label(text="Create a Route or select a Curve / Mesh path.")

        advanced_header = layout.row(align=True)
        advanced_header.prop(
            state,
            "show_advanced",
            text="Advanced",
            toggle=True,
            icon="TRIA_DOWN" if state.show_advanced else "TRIA_RIGHT",
        )

        if state.show_advanced:
            advanced = layout.box()
            advanced.label(text="Advanced Kit / Connector Setup", icon="TOOL_SETTINGS")

            if state.kits:
                kit = state.kits[min(state.kit_index, len(state.kits) - 1)]

                manual = advanced.box()
                manual.label(text="Manual Role Overrides", icon="PREFERENCES")
                manual.prop(kit, "straight", text="Straight")
                row = manual.row(align=True)
                row.prop(kit, "elbow_90", text="Corner")
                row.prop(kit, "elbow_45", text="Soft Corner")
                row = manual.row(align=True)
                row.prop(kit, "tee", text="3-Way")
                row.prop(kit, "cross", text="4-Way")
                row = manual.row(align=True)
                row.prop(kit, "end_cap", text="End")
                row.prop(kit, "clamp", text="Support / Detail")

                modules_header = advanced.row(align=True)
                modules_header.label(text="Module Variants", icon="MESH_CUBE")
                modules_header.operator(
                    "ctb_route.add_selected_modules",
                    text="Add Selected",
                    icon="ADD",
                )
                modules_header.operator(
                    "ctb_route.remove_module",
                    text="",
                    icon="REMOVE",
                )

                advanced.template_list(
                    "CTB_UL_route_modules",
                    "",
                    kit,
                    "modules",
                    kit,
                    "module_index",
                    rows=5,
                )

                if kit.modules and kit.module_index < len(kit.modules):
                    module = kit.modules[kit.module_index]
                    module_box = advanced.box()
                    module_box.prop(module, "object")
                    module_box.prop(module, "role")
                    module_box.prop(module, "enabled")
                    row = module_box.row(align=True)
                    row.operator(
                        "ctb_route.select_module",
                        text="Select Piece",
                        icon="RESTRICT_SELECT_OFF",
                    )
                    row.operator(
                        "ctb_route.select_module_sockets",
                        text="Sockets",
                        icon="EMPTY_ARROWS",
                    )
                    row = module_box.row(align=True)
                    if module.role == "STRAIGHT":
                        row.operator(
                            "ctb_route.auto_straight_sockets",
                            text="Auto IN / OUT",
                            icon="DRIVER_DISTANCE",
                        )
                    row.operator(
                        "ctb_route.add_socket",
                        text="Add Socket",
                        icon="ADD",
                    )
                    row.operator(
                        "ctb_route.remove_selected_sockets",
                        text="Remove Socket",
                        icon="TRASH",
                    )
                    module_box.label(
                        text=f"{module.socket_count} sockets — {module.calibration_status}",
                        icon="SNAP_ON",
                    )

                axes = advanced.row(align=True)
                axes.prop(kit, "forward_axis")
                axes.prop(kit, "up_axis")
                if kit.forward_axis[-1] == kit.up_axis[-1]:
                    warning = advanced.row()
                    warning.alert = True
                    warning.label(
                        text="Forward and Up must use different axes.",
                        icon="ERROR",
                    )
                advanced.operator(
                    "ctb_route.calibrate_kit",
                    text="Calibrate Connectors",
                    icon="DRIVER_DISTANCE",
                )

            if route is not None:
                settings = advanced.box()
                settings.label(text="Route Solver", icon="PREFERENCES")
                row = settings.row(align=True)
                row.prop(route, "up_mode")
                row.prop(route, "merge_distance")
                row = settings.row(align=True)
                row.prop(route, "fit_mode")
                row.prop(route, "fill_remainder")
                settings.prop(route, "max_pieces")

                stats = settings.grid_flow(columns=2, align=True)
                stats.label(text=f"Points: {_format_int(route.point_count)}")
                stats.label(text=f"Segments: {_format_int(route.segment_count)}")
                stats.label(text=f"Components: {_format_int(route.component_count)}")
                stats.label(text=f"Material slots: {_format_int(route.generated_material_slot_count)}")

        if route is not None:
            output = layout.box()
            output.label(text="4. Output", icon="MESH_DATA")
            row = output.row(align=True)
            row.prop(route, "bake_join", text="Join")
            row.prop(route, "hide_source_after_bake", text="Hide Path")
            actions = output.row(align=True)
            actions.scale_y = 1.25
            actions.operator("ctb_route.bake", text="Bake to Mesh", icon="CHECKMARK")
            actions.operator("ctb_route.clear", text="Clear Live", icon="TRASH")

        if state.issues:
            issues = layout.box()
            issues.label(
                text=(
                    f"QA: {state.issue_count_error} errors / "
                    f"{state.issue_count_warning} warnings / {state.issue_count_info} info"
                ),
                icon="ERROR" if state.issue_count_error else "CHECKMARK",
            )
            for issue in state.issues[:6]:
                row = issues.row()
                row.alert = issue.severity == "ERROR"
                row.label(
                    text=f"{issue.code} — {issue.subject}",
                    icon="ERROR" if issue.severity == "ERROR" else "INFO",
                )
                _draw_wrapped(issues, issue.message)
            if len(state.issues) > 6:
                issues.label(text=f"+ {len(state.issues) - 6} more issues")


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
