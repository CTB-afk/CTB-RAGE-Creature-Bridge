from __future__ import annotations

from dataclasses import dataclass, field
from enum import Enum
from typing import Optional


class Severity(str, Enum):
    INFO = "INFO"
    WARNING = "WARNING"
    ERROR = "ERROR"


@dataclass(slots=True)
class Issue:
    severity: Severity
    code: str
    message: str
    subject: str = ""


@dataclass(slots=True)
class RoomRecord:
    room_id: int
    name: str
    floor_id: int
    bb_min: tuple[float, float, float]
    bb_max: tuple[float, float, float]
    exterior_visibility_depth: int
    entity_count: int = 0
    object_count: int = 0
    mesh_object_count: int = 0
    triangle_count: int = 0
    material_count: int = 0
    material_slot_count: int = 0
    texture_count: int = 0
    shared_texture_count: int = 0
    exclusive_texture_count: int = 0
    large_texture_count: int = 0
    light_count: int = 0
    overlapping_light_count: int = 0
    context_object_count: int = 0
    estimated_texture_bytes: int = 0
    performance_score: int = 0
    performance_risk: str = "LOW"
    recommendation: str = ""
    portal_count: int = 0
    connected_room_ids: list[int] = field(default_factory=list)
    object_names: list[str] = field(default_factory=list)
    heavy_meshes: list[tuple[str, int]] = field(default_factory=list)

    @property
    def estimated_texture_mb(self) -> float:
        return self.estimated_texture_bytes / (1024.0 * 1024.0)


@dataclass(slots=True)
class PortalRecord:
    index: int
    room_from_id: int
    room_to_id: int
    corners: tuple[
        tuple[float, float, float],
        tuple[float, float, float],
        tuple[float, float, float],
        tuple[float, float, float],
    ]
    mirror_priority: int
    opacity: int
    audio_occlusion: int


@dataclass(slots=True)
class CollisionMaterialRecord:
    name: str
    room_id: int
    ped_density: int
    collision_index: int


@dataclass(slots=True)
class MLORecord:
    archetype_name: str = ""
    rooms: list[RoomRecord] = field(default_factory=list)
    portals: list[PortalRecord] = field(default_factory=list)
    entity_count: int = 0
    entity_set_count: int = 0
    collision_materials: list[CollisionMaterialRecord] = field(default_factory=list)


@dataclass(slots=True)
class SceneSnapshot:
    sollumz_available: bool
    mlo: Optional[MLORecord]
    object_count: int
    mesh_object_count: int
    triangle_count: int
    material_count: int
    material_slot_count: int
    texture_count: int
    large_texture_count: int
    light_count: int
    unique_mesh_data_count: int
    instanced_mesh_object_count: int
    estimated_texture_bytes: int
    heavy_meshes: list[tuple[str, int]] = field(default_factory=list)

    @property
    def estimated_texture_mb(self) -> float:
        return self.estimated_texture_bytes / (1024.0 * 1024.0)
