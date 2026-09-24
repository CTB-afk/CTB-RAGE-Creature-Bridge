from __future__ import annotations

import bpy
from bpy.app.handlers import persistent

from . import builder


_PENDING: set[tuple[str, str]] = set()
_BUILDING = False


def _find_route(scene, uid: str):
    state = getattr(scene, "ctb_route_builder", None)
    if state is None:
        return None, None
    for route in state.routes:
        if route.uid == uid:
            kit = None
            if state.kits:
                kit = state.kits[min(route.kit_index, len(state.kits) - 1)]
            return route, kit
    return None, None


def _flush_pending():
    global _BUILDING
    if _BUILDING:
        return 0.25
    _BUILDING = True
    pending = list(_PENDING)
    _PENDING.clear()
    try:
        for scene_name, uid in pending:
            scene = bpy.data.scenes.get(scene_name)
            if scene is None or bpy.context.scene != scene:
                continue
            route, kit = _find_route(scene, uid)
            if (
                route is None
                or kit is None
                or not route.auto_update
                or route.engine_mode == "GEOMETRY_NODES"
            ):
                continue
            try:
                builder.build_route(bpy.context, route, kit)
                route.status = f"Live: {route.generated_piece_count:,} pieces"
            except (ValueError, RuntimeError) as error:
                route.status = f"Live update paused: {error}"
    finally:
        _BUILDING = False
    return None


@persistent
def depsgraph_update(scene, depsgraph):
    if _BUILDING:
        return
    state = getattr(scene, "ctb_route_builder", None)
    if state is None:
        return
    updated_ids = {getattr(update.id, "original", update.id) for update in depsgraph.updates}
    for route in state.routes:
        source = route.source_object
        if (
            source is None
            or not route.enabled
            or not route.auto_update
            or route.engine_mode == "GEOMETRY_NODES"
        ):
            continue
        if source in updated_ids or source.data in updated_ids:
            _PENDING.add((scene.name, route.uid))
    if _PENDING and not bpy.app.timers.is_registered(_flush_pending):
        bpy.app.timers.register(_flush_pending, first_interval=0.35)


def register():
    if depsgraph_update not in bpy.app.handlers.depsgraph_update_post:
        bpy.app.handlers.depsgraph_update_post.append(depsgraph_update)


def unregister():
    if depsgraph_update in bpy.app.handlers.depsgraph_update_post:
        bpy.app.handlers.depsgraph_update_post.remove(depsgraph_update)
    if bpy.app.timers.is_registered(_flush_pending):
        bpy.app.timers.unregister(_flush_pending)
    _PENDING.clear()
