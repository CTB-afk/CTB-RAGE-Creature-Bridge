bl_info = {
    "name": "CTB MLO Studio",
    "author": "CTB-afk",
    "description": "Production, QA and profiling tools for GTA V MLO authoring",
    "blender": (5, 2, 0),
    "version": (0, 6, 2),
    "category": "3D View",
}

from . import properties
from . import route_properties
from .operators import project as project_operators
from .operators import routes as route_operators
from .routes import live as route_live
from .ui import panels
from .ui import routes as route_panels


def register():
    properties.register()
    route_properties.register()
    project_operators.register()
    route_operators.register()
    panels.register()
    route_panels.register()
    route_live.register()


def unregister():
    route_live.unregister()
    route_panels.unregister()
    panels.unregister()
    route_operators.unregister()
    project_operators.unregister()
    route_properties.unregister()
    properties.unregister()
