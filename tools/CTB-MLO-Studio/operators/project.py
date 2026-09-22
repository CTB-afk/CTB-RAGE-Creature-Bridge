import bpy

from ..core.scanner import scan_project
from ..qa.validators import validate_project


class CTB_OT_scan_mlo_project(bpy.types.Operator):
    bl_idname = "ctb_mlo.scan_project"
    bl_label = "Scan MLO Project"
    bl_description = "Scan the current scene and selected Sollumz MLO"
    bl_options = {"REGISTER"}

    def execute(self, context):
        snapshot = scan_project(context)
        issues = validate_project(snapshot)

        state = context.scene.ctb_mlo_studio
        state.scan_ready = True
        state.sollumz_available = snapshot.sollumz_available
        state.mlo_found = snapshot.mlo is not None

        state.object_count = snapshot.object_count
        state.mesh_object_count = snapshot.mesh_object_count
        state.triangle_count = snapshot.triangle_count
        state.material_count = snapshot.material_count
        state.texture_count = snapshot.texture_count
        state.light_count = snapshot.light_count
        state.estimated_texture_mb = snapshot.estimated_texture_mb

        state.rooms.clear()
        state.issues.clear()

        if snapshot.mlo is not None:
            state.archetype_name = snapshot.mlo.archetype_name
            state.room_count = len(snapshot.mlo.rooms)
            state.portal_count = len(snapshot.mlo.portals)
            state.entity_count = snapshot.mlo.entity_count
            state.entity_set_count = snapshot.mlo.entity_set_count
            state.collision_material_count = len(snapshot.mlo.collision_materials)

            for room in snapshot.mlo.rooms:
                item = state.rooms.add()
                item.room_id = room.room_id
                item.name = room.name
                item.entity_count = room.entity_count
                item.floor_id = room.floor_id
        else:
            state.archetype_name = ""
            state.room_count = 0
            state.portal_count = 0
            state.entity_count = 0
            state.entity_set_count = 0
            state.collision_material_count = 0

        state.issue_count_error = 0
        state.issue_count_warning = 0
        state.issue_count_info = 0

        for issue in issues:
            item = state.issues.add()
            item.severity = issue.severity.value
            item.code = issue.code
            item.subject = issue.subject
            item.message = issue.message

            if issue.severity.value == "ERROR":
                state.issue_count_error += 1
            elif issue.severity.value == "WARNING":
                state.issue_count_warning += 1
            else:
                state.issue_count_info += 1

        self.report(
            {"INFO"},
            f"CTB scan complete: {state.issue_count_error} errors, "
            f"{state.issue_count_warning} warnings.",
        )
        return {"FINISHED"}


_CLASSES = (CTB_OT_scan_mlo_project,)


def register():
    for cls in _CLASSES:
        bpy.utils.register_class(cls)


def unregister():
    for cls in reversed(_CLASSES):
        bpy.utils.unregister_class(cls)
