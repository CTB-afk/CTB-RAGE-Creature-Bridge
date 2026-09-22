from __future__ import annotations

import bpy

from ..core.models import (
    CollisionMaterialRecord,
    MLORecord,
    PortalRecord,
    RoomRecord,
)


COLLISION_MATERIAL_TYPE = "sollumz_material_collision"


def _enum_value(value) -> str:
    raw = getattr(value, "value", value)
    return str(raw)


def _safe_int(value, default: int = -1) -> int:
    try:
        return int(value)
    except (TypeError, ValueError):
        return default


def _vec3(value) -> tuple[float, float, float]:
    return (float(value[0]), float(value[1]), float(value[2]))


def is_available(context: bpy.types.Context) -> bool:
    return hasattr(context.scene, "ytyps") and hasattr(bpy.types.Object, "sollum_type")


def get_selected_mlo_archetype(context: bpy.types.Context):
    if not is_available(context):
        return None

    ytyps = context.scene.ytyps
    ytyp_index = getattr(context.scene, "ytyp_index", -1)

    if ytyp_index < 0 or ytyp_index >= len(ytyps):
        return None

    ytyp = ytyps[ytyp_index]
    archetype = getattr(ytyp, "selected_archetype", None)
    if archetype is None:
        return None

    if not hasattr(archetype, "rooms") or not hasattr(archetype, "portals"):
        return None

    return archetype


def _count_entities_by_room(archetype) -> dict[int, int]:
    counts: dict[int, int] = {}
    for entity in getattr(archetype, "entities", ()):
        room_id = _safe_int(getattr(entity, "attached_room_id", -1))
        if room_id >= 0:
            counts[room_id] = counts.get(room_id, 0) + 1
    return counts


def read_collision_materials() -> list[CollisionMaterialRecord]:
    result: list[CollisionMaterialRecord] = []

    for material in bpy.data.materials:
        if _enum_value(getattr(material, "sollum_type", "")) != COLLISION_MATERIAL_TYPE:
            continue

        props = getattr(material, "collision_properties", None)
        if props is None:
            continue

        result.append(
            CollisionMaterialRecord(
                name=material.name,
                room_id=int(getattr(props, "room_id", 0)),
                ped_density=int(getattr(props, "ped_density", 0)),
                collision_index=int(getattr(props, "collision_index", 0)),
            )
        )

    return result


def read_selected_mlo(context: bpy.types.Context) -> MLORecord | None:
    archetype = get_selected_mlo_archetype(context)
    if archetype is None:
        return None

    entities_by_room = _count_entities_by_room(archetype)

    rooms: list[RoomRecord] = []
    for room in archetype.rooms:
        room_id = int(getattr(room, "id", -1))
        rooms.append(
            RoomRecord(
                room_id=room_id,
                name=str(getattr(room, "name", "")),
                floor_id=int(getattr(room, "floor_id", 0)),
                bb_min=_vec3(getattr(room, "bb_min", (0.0, 0.0, 0.0))),
                bb_max=_vec3(getattr(room, "bb_max", (0.0, 0.0, 0.0))),
                exterior_visibility_depth=int(
                    getattr(room, "exterior_visibility_depth", -1)
                ),
                entity_count=entities_by_room.get(room_id, 0),
            )
        )

    portals: list[PortalRecord] = []
    for index, portal in enumerate(archetype.portals):
        portals.append(
            PortalRecord(
                index=index,
                room_from_id=_safe_int(getattr(portal, "room_from_id", -1)),
                room_to_id=_safe_int(getattr(portal, "room_to_id", -1)),
                corners=(
                    _vec3(portal.corner1),
                    _vec3(portal.corner2),
                    _vec3(portal.corner3),
                    _vec3(portal.corner4),
                ),
                mirror_priority=int(getattr(portal, "mirror_priority", 0)),
                opacity=int(getattr(portal, "opacity", 0)),
                audio_occlusion=_safe_int(getattr(portal, "audio_occlusion", 0), 0),
            )
        )

    return MLORecord(
        archetype_name=str(getattr(archetype, "name", "")),
        rooms=rooms,
        portals=portals,
        entity_count=len(getattr(archetype, "entities", ())),
        entity_set_count=len(getattr(archetype, "entity_sets", ())),
        collision_materials=read_collision_materials(),
    )
