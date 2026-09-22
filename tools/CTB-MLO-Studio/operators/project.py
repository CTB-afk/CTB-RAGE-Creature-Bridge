import bpy

from ..core.scanner import scan_project
from ..integrations import sollumz_bridge
from ..qa.validators import validate_project


def _restore_visibility(context, state):
    for item in state.visibility_backup:
        obj = item.object
        if obj is None:
            continue
        obj.hide_viewport = item.was_hide_viewport
        try:
            obj.hide_set(item.was_hidden, view_layer=context.view_layer)
        except (TypeError, RuntimeError):
            try:
                obj.hide_set(item.was_hidden)
            except RuntimeError:
                pass
    state.visibility_backup.clear()
    state.isolation_active = False


def _room_objects(context, room_id):
    return sollumz_bridge.get_room_object_map(context).get(room_id, set())


def _objects_with_ancestors(objects):
    result = set(objects)
    for obj in tuple(objects):
        parent = getattr(obj, "parent", None)
        while parent is not None:
            result.add(parent)
            parent = getattr(parent, "parent", None)
    return result


def _select_objects(context, objects):
    if context.mode != "OBJECT":
        try:
            bpy.ops.object.mode_set(mode="OBJECT")
        except RuntimeError:
            pass
    bpy.ops.object.select_all(action="DESELECT")
    selected = []
    for obj in objects:
        if obj.name not in context.scene.objects:
            continue
        obj.hide_viewport = False
        try:
            obj.hide_set(False, view_layer=context.view_layer)
        except TypeError:
            obj.hide_set(False)
        try:
            obj.select_set(True, view_layer=context.view_layer)
        except TypeError:
            obj.select_set(True)
        selected.append(obj)
    if selected:
        context.view_layer.objects.active = selected[0]
    return selected


def _frame_selected(context):
    area = next((area for area in context.screen.areas if area.type == "VIEW_3D"), None)
    if area is None:
        return
    region = next((region for region in area.regions if region.type == "WINDOW"), None)
    if region is None:
        return
    with context.temp_override(area=area, region=region, space_data=area.spaces.active):
        bpy.ops.view3d.view_selected(use_all_regions=False)


def _apply_isolation(context, visible_objects, selected_objects):
    state = context.scene.ctb_mlo_studio
    if state.isolation_active:
        _restore_visibility(context, state)

    if not visible_objects:
        return 0, 0

    visible_target = _objects_with_ancestors(visible_objects)
    scene_objects = tuple(context.scene.objects)
    for obj in scene_objects:
        item = state.visibility_backup.add()
        item.object = obj
        item.was_hide_viewport = obj.hide_viewport
        try:
            item.was_hidden = obj.hide_get(view_layer=context.view_layer)
        except TypeError:
            item.was_hidden = obj.hide_get()
        obj.hide_viewport = False
        try:
            obj.hide_set(obj not in visible_target, view_layer=context.view_layer)
        except TypeError:
            obj.hide_set(obj not in visible_target)

    state.isolation_active = True
    _select_objects(context, selected_objects)
    visible_count = sum(1 for obj in scene_objects if obj in visible_target)
    hidden_count = len(scene_objects) - visible_count
    return visible_count, hidden_count


class CTB_OT_scan_mlo_project(bpy.types.Operator):
    bl_idname = "ctb_mlo.scan_project"
    bl_label = "Scan MLO Project"
    bl_description = "Scan the current scene and selected Sollumz MLO"
    bl_options = {"REGISTER"}

    def execute(self, context):
        state = context.scene.ctb_mlo_studio
        if state.isolation_active:
            _restore_visibility(context, state)

        snapshot = scan_project(context)
        issues = validate_project(snapshot)
        state.scan_ready = True
        state.sollumz_available = snapshot.sollumz_available
        state.mlo_found = snapshot.mlo is not None
        state.object_count = snapshot.object_count
        state.mesh_object_count = snapshot.mesh_object_count
        state.triangle_count = snapshot.triangle_count
        state.material_count = snapshot.material_count
        state.material_slot_count = snapshot.material_slot_count
        state.texture_count = snapshot.texture_count
        state.large_texture_count = snapshot.large_texture_count
        state.light_count = snapshot.light_count
        state.unique_mesh_data_count = snapshot.unique_mesh_data_count
        state.instanced_mesh_object_count = snapshot.instanced_mesh_object_count
        state.estimated_texture_mb = snapshot.estimated_texture_mb
        state.rooms.clear()
        state.heavy_objects.clear()
        state.issues.clear()

        if snapshot.mlo is not None:
            state.archetype_name = snapshot.mlo.archetype_name
            state.room_count = len(snapshot.mlo.rooms)
            state.portal_count = len(snapshot.mlo.portals)
            state.entity_count = snapshot.mlo.entity_count
            state.entity_set_count = snapshot.mlo.entity_set_count
            state.collision_material_count = len(snapshot.mlo.collision_materials)
            room_names = {room.room_id: room.name for room in snapshot.mlo.rooms}

            for room in snapshot.mlo.rooms:
                item = state.rooms.add()
                item.room_id = room.room_id
                item.name = room.name
                item.entity_count = room.entity_count
                item.floor_id = room.floor_id
                item.object_count = room.object_count
                item.mesh_object_count = room.mesh_object_count
                item.triangle_count = room.triangle_count
                item.material_count = room.material_count
                item.material_slot_count = room.material_slot_count
                item.texture_count = room.texture_count
                item.shared_texture_count = room.shared_texture_count
                item.exclusive_texture_count = room.exclusive_texture_count
                item.large_texture_count = room.large_texture_count
                item.light_count = room.light_count
                item.overlapping_light_count = room.overlapping_light_count
                item.context_object_count = room.context_object_count
                item.estimated_texture_mb = room.estimated_texture_mb
                item.performance_score = room.performance_score
                item.performance_risk = room.performance_risk
                item.recommendation = room.recommendation
                item.portal_count = room.portal_count
                item.connected_rooms = ", ".join(
                    room_names.get(room_id, str(room_id))
                    for room_id in room.connected_room_ids
                )
                for object_name, triangles in room.heavy_meshes:
                    heavy = state.heavy_objects.add()
                    heavy.room_id = room.room_id
                    heavy.room_name = room.name
                    heavy.object_name = object_name
                    heavy.triangle_count = triangles
            state.room_index = min(state.room_index, max(0, len(state.rooms) - 1))
        else:
            state.archetype_name = ""
            state.room_count = 0
            state.portal_count = 0
            state.entity_count = 0
            state.entity_set_count = 0
            state.collision_material_count = 0
            state.room_index = 0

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


class CTB_OT_select_room(bpy.types.Operator):
    bl_idname = "ctb_mlo.select_room"
    bl_label = "Select Room"
    bl_description = "Select the objects linked to this MLO room"
    bl_options = {"REGISTER", "UNDO"}
    room_id: bpy.props.IntProperty(default=-1)

    def execute(self, context):
        objects = _room_objects(context, self.room_id)
        selected = _select_objects(context, objects)
        self.report({"INFO"}, f"Selected {len(selected)} room objects.")
        return {"FINISHED"}


class CTB_OT_frame_room(bpy.types.Operator):
    bl_idname = "ctb_mlo.frame_room"
    bl_label = "Frame Room"
    bl_description = "Select and frame the objects linked to this MLO room"
    room_id: bpy.props.IntProperty(default=-1)

    def execute(self, context):
        selected = _select_objects(context, _room_objects(context, self.room_id))
        if not selected:
            self.report({"WARNING"}, "No linked Blender objects were found for this room.")
            return {"CANCELLED"}
        _frame_selected(context)
        return {"FINISHED"}


class CTB_OT_isolate_room(bpy.types.Operator):
    bl_idname = "ctb_mlo.isolate_room"
    bl_label = "Isolate Room"
    bl_description = "Hide every other scene object while preserving previous visibility"
    bl_options = {"REGISTER", "UNDO"}
    room_id: bpy.props.IntProperty(default=-1)

    def execute(self, context):
        target = _room_objects(context, self.room_id)
        if not target:
            self.report({"WARNING"}, "No linked Blender objects were found for this room.")
            return {"CANCELLED"}

        visible_count, hidden_count = _apply_isolation(context, target, target)
        self.report(
            {"INFO"},
            (
                f"Room isolated: {len(target)} room objects visible; "
                f"{hidden_count} scene objects hidden."
            ),
        )
        return {"FINISHED"}


class CTB_OT_isolate_room_context(bpy.types.Operator):
    bl_idname = "ctb_mlo.isolate_room_context"
    bl_label = "Isolate Room Context"
    bl_description = (
        "Show linked room entities plus scene geometry intersecting the room bounds"
    )
    bl_options = {"REGISTER", "UNDO"}
    room_id: bpy.props.IntProperty(default=-1)

    def execute(self, context):
        state = context.scene.ctb_mlo_studio
        room_objects = _room_objects(context, self.room_id)
        context_objects = sollumz_bridge.get_room_context_objects(
            context, self.room_id, state.room_context_padding
        )
        if not context_objects:
            self.report({"WARNING"}, "No room or intersecting context objects were found.")
            return {"CANCELLED"}

        visible_count, hidden_count = _apply_isolation(
            context, context_objects, room_objects or context_objects
        )
        self.report(
            {"INFO"},
            (
                f"Room context isolated: {visible_count} objects visible; "
                f"{hidden_count} scene objects hidden."
            ),
        )
        return {"FINISHED"}


class CTB_OT_restore_mlo_visibility(bpy.types.Operator):
    bl_idname = "ctb_mlo.restore_visibility"
    bl_label = "Restore MLO Visibility"
    bl_description = "Restore the visibility state that existed before room isolation"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_mlo_studio
        _restore_visibility(context, state)
        self.report({"INFO"}, "Previous MLO visibility restored.")
        return {"FINISHED"}


class CTB_OT_select_profile_object(bpy.types.Operator):
    bl_idname = "ctb_mlo.select_profile_object"
    bl_label = "Select Object"
    bl_description = "Select and frame this profiled object"
    object_name: bpy.props.StringProperty(default="")

    def execute(self, context):
        obj = context.scene.objects.get(self.object_name)
        if obj is None:
            self.report({"WARNING"}, f"Object no longer exists: {self.object_name}")
            return {"CANCELLED"}
        _select_objects(context, {obj})
        _frame_selected(context)
        return {"FINISHED"}


_CLASSES = (
    CTB_OT_scan_mlo_project,
    CTB_OT_select_room,
    CTB_OT_frame_room,
    CTB_OT_isolate_room,
    CTB_OT_isolate_room_context,
    CTB_OT_restore_mlo_visibility,
    CTB_OT_select_profile_object,
)


def register():
    for cls in _CLASSES:
        bpy.utils.register_class(cls)


def unregister():
    scene = getattr(bpy.context, "scene", None)
    state = getattr(scene, "ctb_mlo_studio", None) if scene is not None else None
    if state is not None and state.isolation_active:
        _restore_visibility(bpy.context, state)
    for cls in reversed(_CLASSES):
        bpy.utils.unregister_class(cls)
