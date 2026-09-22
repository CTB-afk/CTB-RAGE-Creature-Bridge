from __future__ import annotations

import bpy

from .models import SceneSnapshot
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


def _collect_used_materials(scene: bpy.types.Scene) -> set[bpy.types.Material]:
    materials: set[bpy.types.Material] = set()
    for obj in scene.objects:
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

    # 4/3 is a practical full mip-chain estimate. This is intentionally
    # an uncompressed upper estimate, not the final DDS/YTD resource size.
    return int(width * height * channels * bytes_per_channel * (4.0 / 3.0))


def scan_project(context: bpy.types.Context) -> SceneSnapshot:
    scene = context.scene
    mesh_objects = [obj for obj in scene.objects if obj.type == "MESH"]

    heavy_meshes = [(obj.name, _mesh_triangles(obj)) for obj in mesh_objects]
    triangle_count = sum(count for _, count in heavy_meshes)
    heavy_meshes.sort(key=lambda item: item[1], reverse=True)

    materials = _collect_used_materials(scene)
    images = _collect_used_images(materials)

    estimated_texture_bytes = sum(_estimate_image_bytes(image) for image in images)

    sollumz_available = sollumz_bridge.is_available(context)
    mlo = sollumz_bridge.read_selected_mlo(context) if sollumz_available else None

    return SceneSnapshot(
        sollumz_available=sollumz_available,
        mlo=mlo,
        object_count=len(scene.objects),
        mesh_object_count=len(mesh_objects),
        triangle_count=triangle_count,
        material_count=len(materials),
        texture_count=len(images),
        light_count=sum(1 for obj in scene.objects if obj.type == "LIGHT"),
        estimated_texture_bytes=estimated_texture_bytes,
        heavy_meshes=heavy_meshes[:20],
    )
