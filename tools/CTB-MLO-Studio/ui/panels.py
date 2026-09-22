import bpy


def _format_int(value: int) -> str:
    return f"{value:,}"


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
            layout.label(text="Run Scan MLO Project to build the first report.")
            return

        scene_box = layout.box()
        scene_box.label(text="Scene Profile", icon="SCENE_DATA")
        col = scene_box.column(align=True)
        col.label(text=f"Objects: {_format_int(state.object_count)}")
        col.label(text=f"Mesh Objects: {_format_int(state.mesh_object_count)}")
        col.label(text=f"Triangles: {_format_int(state.triangle_count)}")
        col.label(text=f"Materials: {_format_int(state.material_count)}")
        col.label(text=f"Textures: {_format_int(state.texture_count)}")
        col.label(text=f"Lights: {_format_int(state.light_count)}")
        col.label(text=f"Texture upper estimate: {state.estimated_texture_mb:.1f} MB")

        if state.mlo_found:
            mlo_box = layout.box()
            mlo_box.label(
                text=state.archetype_name or "Selected MLO",
                icon="HOME",
            )
            col = mlo_box.column(align=True)
            col.label(text=f"Rooms: {state.room_count}")
            col.label(text=f"Portals: {state.portal_count}")
            col.label(text=f"Entities: {state.entity_count}")
            col.label(text=f"Entity Sets: {state.entity_set_count}")
            col.label(text=f"Collision Materials: {state.collision_material_count}")

            if state.rooms:
                rooms_box = layout.box()
                rooms_box.label(text="Rooms", icon="OUTLINER_COLLECTION")
                for room in state.rooms[:12]:
                    rooms_box.label(
                        text=f"{room.room_id} | {room.name} | Entities {room.entity_count}"
                    )
                if len(state.rooms) > 12:
                    rooms_box.label(text=f"+ {len(state.rooms) - 12} more rooms")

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


_CLASSES = (CTB_PT_mlo_dashboard,)


def register():
    for cls in _CLASSES:
        bpy.utils.register_class(cls)


def unregister():
    for cls in reversed(_CLASSES):
        bpy.utils.unregister_class(cls)
