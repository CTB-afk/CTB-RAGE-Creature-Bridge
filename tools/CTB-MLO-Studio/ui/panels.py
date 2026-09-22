import bpy
import textwrap


def _format_int(value: int) -> str:
    return f"{value:,}"


def _draw_wrapped(layout, text: str, width: int = 48):
    for line in textwrap.wrap(text, width=width) or [""]:
        layout.label(text=line)


class CTB_UL_mlo_rooms(bpy.types.UIList):
    def draw_item(
        self, context, layout, data, item, icon, active_data, active_propname, index
    ):
        row = layout.row(align=True)
        row.alert = item.performance_risk in {"HIGH", "CRITICAL"}
        row.label(text=item.name or f"Room {item.room_id}", icon="OUTLINER_COLLECTION")
        row.label(text=f"{_format_int(item.triangle_count)} tris")


class CTB_PT_mlo_dashboard(bpy.types.Panel):
    bl_label = "CTB MLO Studio"
    bl_idname = "CTB_PT_mlo_dashboard"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "CTB MLO"

    def draw(self, context):
        layout = self.layout
        state = context.scene.ctb_mlo_studio

        row = layout.row()
        row.scale_y = 1.35
        row.operator("ctb_mlo.scan_project", icon="VIEWZOOM")

        status = layout.box()
        status.label(text="Integration", icon="PLUGIN")
        status.label(
            text=f"Sollumz: {'Detected' if state.sollumz_available else 'Not detected'}",
            icon="CHECKMARK" if state.sollumz_available else "ERROR",
        )
        if not state.scan_ready:
            layout.label(text="Run Scan MLO Project to build the report.")
            return

        scene_box = layout.box()
        scene_box.label(text="Scene Profile", icon="SCENE_DATA")
        grid = scene_box.grid_flow(columns=2, align=True)
        grid.label(text=f"Objects: {_format_int(state.object_count)}")
        grid.label(text=f"Meshes: {_format_int(state.mesh_object_count)}")
        grid.label(text=f"Triangles: {_format_int(state.triangle_count)}")
        grid.label(text=f"Materials: {_format_int(state.material_count)}")
        grid.label(text=f"Material Slots: {_format_int(state.material_slot_count)}")
        grid.label(text=f"Textures: {_format_int(state.texture_count)}")
        grid.label(text=f"4K+ Textures: {_format_int(state.large_texture_count)}")
        grid.label(text=f"Lights: {_format_int(state.light_count)}")
        grid.label(text=f"Mesh Data: {_format_int(state.unique_mesh_data_count)}")
        grid.label(text=f"Mesh Reuses: {_format_int(state.instanced_mesh_object_count)}")
        scene_box.label(text=f"Texture upper estimate: {state.estimated_texture_mb:.1f} MB")

        if state.mlo_found:
            mlo_box = layout.box()
            mlo_box.label(text=state.archetype_name or "Selected MLO", icon="HOME")
            grid = mlo_box.grid_flow(columns=2, align=True)
            grid.label(text=f"Rooms: {state.room_count}")
            grid.label(text=f"Portals: {state.portal_count}")
            grid.label(text=f"Entities: {state.entity_count}")
            grid.label(text=f"Entity Sets: {state.entity_set_count}")
            grid.label(text=f"Collision Mats: {state.collision_material_count}")

            rooms_box = layout.box()
            rooms_box.label(text="Room Manager", icon="OUTLINER_COLLECTION")
            rooms_box.template_list(
                "CTB_UL_mlo_rooms",
                "",
                state,
                "rooms",
                state,
                "room_index",
                rows=7,
            )
            if state.rooms and state.room_index < len(state.rooms):
                room = state.rooms[state.room_index]
                title = rooms_box.row()
                title.label(text=room.name or f"Room {room.room_id}", icon="HOME")
                title.label(text=f"Floor {room.floor_id}")

                actions = rooms_box.row(align=True)
                op = actions.operator(
                    "ctb_mlo.select_room", text="Select", icon="RESTRICT_SELECT_OFF"
                )
                op.room_id = room.room_id
                op = actions.operator("ctb_mlo.frame_room", text="Frame", icon="VIEWZOOM")
                op.room_id = room.room_id

                isolate_actions = rooms_box.row(align=True)
                op = isolate_actions.operator(
                    "ctb_mlo.isolate_room", text="Entities Only", icon="HIDE_OFF"
                )
                op.room_id = room.room_id
                op = isolate_actions.operator(
                    "ctb_mlo.isolate_room_context",
                    text="Room + Shell",
                    icon="CUBE",
                )
                op.room_id = room.room_id
                rooms_box.prop(state, "room_context_padding")

                if state.isolation_active:
                    restore = rooms_box.row()
                    restore.scale_y = 1.15
                    restore.operator(
                        "ctb_mlo.restore_visibility",
                        text="Restore Previous Visibility",
                        icon="LOOP_BACK",
                    )

                stats = rooms_box.grid_flow(columns=2, align=True)
                stats.label(text=f"Entities: {_format_int(room.entity_count)}")
                stats.label(text=f"Objects: {_format_int(room.object_count)}")
                stats.label(text=f"Meshes: {_format_int(room.mesh_object_count)}")
                stats.label(text=f"Triangles: {_format_int(room.triangle_count)}")
                stats.label(text=f"Materials: {_format_int(room.material_count)}")
                stats.label(
                    text=f"Material Slots: {_format_int(room.material_slot_count)}"
                )
                stats.label(text=f"Textures: {_format_int(room.texture_count)}")
                stats.label(text=f"4K+ Textures: {_format_int(room.large_texture_count)}")
                stats.label(text=f"Lights: {_format_int(room.light_count)}")
                stats.label(
                    text=f"Light Overlap: {_format_int(room.overlapping_light_count)}"
                )
                stats.label(text=f"Portals: {_format_int(room.portal_count)}")
                stats.label(
                    text=f"Context Objects: {_format_int(room.context_object_count)}"
                )
                rooms_box.label(text=f"Texture upper estimate: {room.estimated_texture_mb:.1f} MB")
                rooms_box.label(
                    text=(
                        f"Textures shared/exclusive: {room.shared_texture_count} / "
                        f"{room.exclusive_texture_count}"
                    )
                )
                rooms_box.label(
                    text=f"Connected: {room.connected_rooms or 'None'}",
                    icon="LINKED",
                )

                performance = rooms_box.box()
                risk_row = performance.row()
                risk_row.alert = room.performance_risk in {"HIGH", "CRITICAL"}
                risk_row.label(
                    text=(
                        f"Performance Risk: {room.performance_risk} "
                        f"(score {room.performance_score})"
                    ),
                    icon="ERROR"
                    if room.performance_risk in {"HIGH", "CRITICAL"}
                    else "INFO",
                )
                _draw_wrapped(performance, room.recommendation)

                heavy = [
                    item for item in state.heavy_objects if item.room_id == room.room_id
                ][:10]
                if heavy:
                    rooms_box.separator()
                    rooms_box.label(text="Heaviest Objects", icon="MESH_DATA")
                    for item in heavy:
                        row = rooms_box.row(align=True)
                        row.label(text=item.object_name)
                        row.label(text=f"{_format_int(item.triangle_count)} tris")
                        op = row.operator(
                            "ctb_mlo.select_profile_object", text="", icon="VIEWZOOM"
                        )
                        op.object_name = item.object_name

            hotspots = sorted(
                state.rooms,
                key=lambda item: (item.performance_score, item.triangle_count),
                reverse=True,
            )[:5]
            if hotspots:
                heavy_rooms = layout.box()
                heavy_rooms.label(text="Performance Hotspots", icon="SORT_DESC")
                for room in hotspots:
                    row = heavy_rooms.row(align=True)
                    row.alert = room.performance_risk in {"HIGH", "CRITICAL"}
                    row.label(text=room.name or f"Room {room.room_id}")
                    row.label(text=f"{_format_int(room.triangle_count)} tris")
                    row.label(text=room.performance_risk)

        issues_box = layout.box()
        issues_box.label(
            text=(
                f"QA: {state.issue_count_error} errors / "
                f"{state.issue_count_warning} warnings / "
                f"{state.issue_count_info} info"
            ),
            icon="CHECKMARK" if state.issue_count_error == 0 else "ERROR",
        )
        for issue in state.issues[:12]:
            icon = (
                "ERROR"
                if issue.severity == "ERROR"
                else "INFO"
                if issue.severity == "INFO"
                else "QUESTION"
            )
            col = issues_box.column(align=True)
            col.label(text=f"{issue.code} — {issue.subject}", icon=icon)
            col.label(text=issue.message)
        if len(state.issues) > 12:
            issues_box.label(text=f"+ {len(state.issues) - 12} more issues")


_CLASSES = (CTB_UL_mlo_rooms, CTB_PT_mlo_dashboard)


def register():
    for cls in _CLASSES:
        bpy.utils.register_class(cls)


def unregister():
    for cls in reversed(_CLASSES):
        bpy.utils.unregister_class(cls)
