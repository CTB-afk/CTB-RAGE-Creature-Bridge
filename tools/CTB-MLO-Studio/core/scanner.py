from __future__ import annotations

import bpy

from .models import SceneSnapshot
from ..analysis.performance import build_recommendation, score_room
from ..integrations import sollumz_bridge


def _mesh_triangles(obj: bpy.types.Object) -> int:
    if obj.type != "MESH" or obj.data is None:
        return 0
    mesh = obj.data
    try:
        mesh.calc_loop_triangles()
        return len(mesh.loop_triangles)
    except RuntimeError:
        return 0


def _collect_object_materials(objects) -> set[bpy.types.Material]:
    materials: set[bpy.types.Material] = set()
    for obj in objects:
        for slot in getattr(obj, "material_slots", ()):
            if slot.material is not None:
                materials.add(slot.material)
    return materials


def _collect_used_images(materials: set[bpy.types.Material]) -> set[bpy.types.Image]:
    images: set[bpy.types.Image] = set()
    for material in materials:
        node_tree = getattr(material, "node_tree", None)
        if node_tree is None:
            continue
        for node in node_tree.nodes:
            image = getattr(node, "image", None)
            if image is not None:
                images.add(image)
    return images


def _estimate_image_bytes(image: bpy.types.Image) -> int:
    width, height = image.size
    if width <= 0 or height <= 0:
        return 0
    channels = max(1, min(int(getattr(image, "channels", 4)), 4))
    bytes_per_channel = 4 if bool(getattr(image, "is_float", False)) else 1
    return int(width * height * channels * bytes_per_channel * (4.0 / 3.0))


def _is_large_image(image: bpy.types.Image) -> bool:
    width, height = image.size
    return max(int(width), int(height)) >= 4096


def _profile_rooms(context, mlo, triangle_cache: dict[str, int]) -> None:
    room_objects = sollumz_bridge.get_room_object_map(context)
    room_by_id = {room.room_id: room for room in mlo.rooms}
    room_images: dict[int, set[bpy.types.Image]] = {}
    state = getattr(context.scene, "ctb_mlo_studio", None)
    context_padding = float(getattr(state, "room_context_padding", 0.15))

    neighbors: dict[int, set[int]] = {room.room_id: set() for room in mlo.rooms}
    portal_counts: dict[int, int] = {room.room_id: 0 for room in mlo.rooms}
    for portal in mlo.portals:
        if portal.room_from_id in room_by_id:
            portal_counts[portal.room_from_id] += 1
        if portal.room_to_id in room_by_id:
            portal_counts[portal.room_to_id] += 1
        if portal.room_from_id in room_by_id and portal.room_to_id in room_by_id:
            neighbors[portal.room_from_id].add(portal.room_to_id)
            neighbors[portal.room_to_id].add(portal.room_from_id)

    for room in mlo.rooms:
        objects = room_objects.get(room.room_id, set())
        meshes = [obj for obj in objects if obj.type == "MESH"]
        heavy = []
        for obj in meshes:
            if obj.name not in triangle_cache:
                triangle_cache[obj.name] = _mesh_triangles(obj)
            heavy.append((obj.name, triangle_cache[obj.name]))
        heavy.sort(key=lambda item: item[1], reverse=True)
        materials = _collect_object_materials(objects)
        images = _collect_used_images(materials)

        room.object_count = len(objects)
        room.mesh_object_count = len(meshes)
        room.triangle_count = sum(count for _, count in heavy)
        room.material_count = len(materials)
        room.material_slot_count = sum(
            len(getattr(obj, "material_slots", ())) for obj in meshes
        )
        room.texture_count = len(images)
        room.large_texture_count = sum(1 for image in images if _is_large_image(image))
        room.light_count = sum(1 for obj in objects if obj.type == "LIGHT")
        room.overlapping_light_count = sollumz_bridge.count_lights_overlapping_room(
            context, room.room_id
        )
        room.context_object_count = len(
            sollumz_bridge.get_room_context_objects(
                context, room.room_id, context_padding
            )
        )
        room.estimated_texture_bytes = sum(_estimate_image_bytes(image) for image in images)
        room.portal_count = portal_counts.get(room.room_id, 0)
        room.connected_room_ids = sorted(neighbors.get(room.room_id, set()))
        room.object_names = sorted(obj.name for obj in objects)
        room.heavy_meshes = heavy[:20]
        room_images[room.room_id] = images

    image_room_usage: dict[bpy.types.Image, int] = {}
    for images in room_images.values():
        for image in images:
            image_room_usage[image] = image_room_usage.get(image, 0) + 1

    for room in mlo.rooms:
        images = room_images.get(room.room_id, set())
        room.shared_texture_count = sum(
            1 for image in images if image_room_usage.get(image, 0) > 1
        )
        room.exclusive_texture_count = len(images) - room.shared_texture_count
        room.performance_score, room.performance_risk = score_room(room)
        room.recommendation = build_recommendation(room)


def scan_project(context: bpy.types.Context) -> SceneSnapshot:
    scene = context.scene
    mesh_objects = [obj for obj in scene.objects if obj.type == "MESH"]
    triangle_cache = {obj.name: _mesh_triangles(obj) for obj in mesh_objects}
    heavy_meshes = sorted(triangle_cache.items(), key=lambda item: item[1], reverse=True)
    materials = _collect_object_materials(scene.objects)
    images = _collect_used_images(materials)
    mesh_data_usage = {}
    for obj in mesh_objects:
        mesh_data_usage[obj.data] = mesh_data_usage.get(obj.data, 0) + 1

    sollumz_available = sollumz_bridge.is_available(context)
    mlo = sollumz_bridge.read_selected_mlo(context) if sollumz_available else None
    if mlo is not None:
        _profile_rooms(context, mlo, triangle_cache)

    return SceneSnapshot(
        sollumz_available=sollumz_available,
        mlo=mlo,
        object_count=len(scene.objects),
        mesh_object_count=len(mesh_objects),
        triangle_count=sum(triangle_cache.values()),
        material_count=len(materials),
        material_slot_count=sum(
            len(getattr(obj, "material_slots", ())) for obj in mesh_objects
        ),
        texture_count=len(images),
        large_texture_count=sum(1 for image in images if _is_large_image(image)),
        light_count=sum(1 for obj in scene.objects if obj.type == "LIGHT"),
        unique_mesh_data_count=len(mesh_data_usage),
        instanced_mesh_object_count=sum(
            count - 1 for count in mesh_data_usage.values() if count > 1
        ),
        estimated_texture_bytes=sum(_estimate_image_bytes(image) for image in images),
        heavy_meshes=heavy_meshes[:20],
    )
