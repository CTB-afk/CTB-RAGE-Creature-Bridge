bl_info = {
    "name": "CTB MLO Studio",
    "author": "CTB-afk",
    "description": "Production, QA and profiling tools for GTA V MLO authoring",
    "blender": (5, 2, 0),
    "version": (0, 1, 0),
    "category": "3D View",
}

from . import properties
from .operators import project as project_operators
from .ui import panels


def register():
    properties.register()
    project_operators.register()
    panels.register()


def unregister():
    panels.unregister()
    project_operators.unregister()
    properties.unregister()
