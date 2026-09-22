from __future__ import annotations

from mathutils import Vector

from ..core.models import Issue, SceneSnapshot, Severity


RSC7_COLLISION_ROOM_ID_MAX = 31
SOLLUMZ_LIMBO_ENTITY_LIMIT = 12
UINT32_MAX = 0xFFFFFFFF


def _quad_area(corners) -> float:
    a, b, c, d = (Vector(p) for p in corners)
    return 0.5 * (b - a).cross(c - a).length + 0.5 * (c - a).cross(d - a).length


def _validate_uint32(value: int, code: str, label: str, subject: str) -> Issue | None:
    if 0 <= value <= UINT32_MAX:
        return None
    return Issue(
        Severity.ERROR,
        code,
        f"{label} must fit an unsigned 32-bit value.",
        subject,
    )


def validate_project(snapshot: SceneSnapshot) -> list[Issue]:
    issues: list[Issue] = []

    if not snapshot.sollumz_available:
        issues.append(
            Issue(
                Severity.ERROR,
                "SOLLUMZ_NOT_FOUND",
                "Sollumz is not active. Enable Sollumz before using MLO validation.",
                "Integration",
            )
        )
        return issues

    if snapshot.mlo is None:
        issues.append(
            Issue(
                Severity.WARNING,
                "NO_SELECTED_MLO",
                "No selected Sollumz MLO archetype was found.",
                "MLO",
            )
        )
        return issues

    mlo = snapshot.mlo
    room_ids = [room.room_id for room in mlo.rooms]
    room_id_set = set(room_ids)

    if len(room_ids) != len(room_id_set):
        issues.append(
            Issue(
                Severity.ERROR,
                "DUPLICATE_ROOM_ID",
                "The selected MLO contains duplicate room IDs.",
                mlo.archetype_name,
            )
        )

    for room in mlo.rooms:
        if any(room.bb_min[i] >= room.bb_max[i] for i in range(3)):
            issues.append(
                Issue(
                    Severity.ERROR,
                    "INVALID_ROOM_BOUNDS",
                    "Room bounds are empty or inverted.",
                    room.name or f"Room {room.room_id}",
                )
            )

        if room.name.lower() == "limbo" and room.entity_count > SOLLUMZ_LIMBO_ENTITY_LIMIT:
            issues.append(
                Issue(
                    Severity.ERROR,
                    "LIMBO_ENTITY_LIMIT",
                    f"Limbo has {room.entity_count} entities; Sollumz limit is {SOLLUMZ_LIMBO_ENTITY_LIMIT}.",
                    room.name,
                )
            )

    for portal in mlo.portals:
        subject = f"Portal {portal.index + 1}"

        if portal.room_from_id not in room_id_set:
            issues.append(
                Issue(
                    Severity.ERROR,
                    "PORTAL_FROM_ROOM_MISSING",
                    f"Room From ID {portal.room_from_id} does not exist.",
                    subject,
                )
            )

        if portal.room_to_id not in room_id_set:
            issues.append(
                Issue(
                    Severity.ERROR,
                    "PORTAL_TO_ROOM_MISSING",
                    f"Room To ID {portal.room_to_id} does not exist.",
                    subject,
                )
            )

        if portal.room_from_id == portal.room_to_id and portal.room_from_id >= 0:
            issues.append(
                Issue(
                    Severity.WARNING,
                    "PORTAL_SAME_ROOM",
                    "Portal connects a room to itself.",
                    subject,
                )
            )

        if _quad_area(portal.corners) < 0.001:
            issues.append(
                Issue(
                    Severity.ERROR,
                    "PORTAL_ZERO_AREA",
                    "Portal corners produce a near-zero area.",
                    subject,
                )
            )

        for issue in (
            _validate_uint32(
                portal.mirror_priority,
                "PORTAL_MIRROR_PRIORITY_RANGE",
                "Mirror Priority",
                subject,
            ),
            _validate_uint32(
                portal.opacity,
                "PORTAL_OPACITY_RANGE",
                "Opacity",
                subject,
            ),
            _validate_uint32(
                portal.audio_occlusion,
                "PORTAL_AUDIO_OCCLUSION_RANGE",
                "Audio Occlusion",
                subject,
            ),
        ):
            if issue is not None:
                issues.append(issue)

    room_count = len(mlo.rooms)
    for material in mlo.collision_materials:
        room_id = material.room_id

        if room_id > RSC7_COLLISION_ROOM_ID_MAX:
            issues.append(
                Issue(
                    Severity.ERROR,
                    "RSC7_COLLISION_ROOM_ID_OVERFLOW",
                    f"Collision Room ID {room_id} exceeds the RSC7 5-bit maximum ({RSC7_COLLISION_ROOM_ID_MAX}).",
                    material.name,
                )
            )

        # Collision RoomId is a zero-based room index in the RSC7 bound material.
        if room_count and room_id >= room_count:
            issues.append(
                Issue(
                    Severity.ERROR,
                    "COLLISION_ROOM_MISSING",
                    f"Collision Room ID {room_id} points outside the {room_count} MLO rooms.",
                    material.name,
                )
            )

        if not 0 <= material.ped_density <= 7:
            issues.append(
                Issue(
                    Severity.ERROR,
                    "RSC7_PED_DENSITY_OVERFLOW",
                    f"Ped Density {material.ped_density} exceeds the 3-bit RSC7 range (0..7).",
                    material.name,
                )
            )

    if not issues:
        issues.append(
            Issue(
                Severity.INFO,
                "BASELINE_OK",
                "Foundation checks passed. Deeper performance and visibility checks will be added in later milestones.",
                mlo.archetype_name,
            )
        )

    return issues
