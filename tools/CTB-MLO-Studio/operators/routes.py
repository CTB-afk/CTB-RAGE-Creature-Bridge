from __future__ import annotations

import uuid

import bpy

from ..routes import builder
from ..routes import geometry_nodes


def active_kit(state, route=None):
    if not state.kits:
        return None
    index = route.kit_index if route is not None else state.kit_index
    return state.kits[min(max(0, index), len(state.kits) - 1)]


def active_route(state):
    if not state.routes:
        return None
    return state.routes[min(max(0, state.route_index), len(state.routes) - 1)]


def active_module(kit):
    if kit is None or not kit.modules:
        return None
    return kit.modules[min(max(0, kit.module_index), len(kit.modules) - 1)]


def _set_issues(state, problems):
    state.issues.clear()
    state.issue_count_error = 0
    state.issue_count_warning = 0
    state.issue_count_info = 0
    for problem in problems:
        item = state.issues.add()
        item.severity = problem.severity
        item.code = problem.code
        item.message = problem.message
        item.subject = problem.subject
        if problem.severity == "ERROR":
            state.issue_count_error += 1
        elif problem.severity == "WARNING":
            state.issue_count_warning += 1
        else:
            state.issue_count_info += 1


def _performance_problems(route):
    problems = []
    if route.generated_piece_count >= 1000:
        problems.append(
            builder.RouteProblem(
                "WARNING",
                "HIGH_PIECE_COUNT",
                f"Live output contains {route.generated_piece_count:,} objects. Bake only after splitting the route into practical GTA drawable groups.",
                route.name,
            )
        )
    elif route.generated_piece_count >= 400:
        problems.append(
            builder.RouteProblem(
                "INFO",
                "PIECE_COUNT",
                f"Live output contains {route.generated_piece_count:,} linked objects. This is efficient for editing but should be baked for export.",
                route.name,
            )
        )
    if route.generated_triangle_count >= 250_000:
        problems.append(
            builder.RouteProblem(
                "WARNING",
                "ROUTE_TRIANGLE_BUDGET",
                f"The generated route is approximately {route.generated_triangle_count:,} triangles. Split it by room or streaming area before export.",
                route.name,
            )
        )
    if route.generated_material_slot_count >= 200:
        problems.append(
            builder.RouteProblem(
                "WARNING",
                "ROUTE_MATERIAL_SLOTS",
                f"Generated pieces expose {route.generated_material_slot_count:,} material slots before joining. Keep the kit on a small shared material set.",
                route.name,
            )
        )
    return problems


def _ensure_default_kit(state):
    if state.kits:
        return state.kits[min(state.kit_index, len(state.kits) - 1)]
    kit = state.kits.add()
    kit.name = "New Route Kit"
    state.kit_index = 0
    return kit


_ROLE_TO_SLOT = {
    "STRAIGHT": "straight",
    "ELBOW_45": "elbow_45",
    "ELBOW_90": "elbow_90",
    "TEE": "tee",
    "CROSS": "cross",
    "END_CAP": "end_cap",
    "CLAMP": "clamp",
}


def _sync_simple_kit_slots(kit):
    """Expose the first enabled module of each role in the compact UI."""
    for slot in _ROLE_TO_SLOT.values():
        current = getattr(kit, slot)
        if current is not None and current.type != "MESH":
            setattr(kit, slot, None)

    for role, slot in _ROLE_TO_SLOT.items():
        if getattr(kit, slot) is not None:
            continue
        for item in kit.modules:
            if item.enabled and item.object is not None and item.role == role:
                setattr(kit, slot, item.object)
                break


def _rebuild_simple_kit_slots(kit):
    """Rebuild compact role slots from the auto-classified module registry."""
    for slot in _ROLE_TO_SLOT.values():
        setattr(kit, slot, None)
    _sync_simple_kit_slots(kit)


def _object_long_extent(obj) -> float:
    if obj is None or obj.type != "MESH":
        return 0.0
    return max((abs(float(value)) for value in obj.dimensions), default=0.0)




def _add_selected_meshes_to_kit(context, kit) -> int:
    existing = {item.object for item in kit.modules if item.object is not None}
    added = 0
    for obj in context.selected_objects:
        if obj.type != "MESH" or obj in existing or obj.get("ctb_route_generated"):
            continue
        item = kit.modules.add()
        item.name = obj.name
        item.object = obj
        item.role = builder.infer_module_role(obj)[0]
        existing.add(obj)
        added += 1
    if added:
        kit.module_index = len(kit.modules) - 1
        kit.calibrated = False
    return added


def _build_if_ready(context, state, route, kit):
    if kit is None or kit.straight is None or not kit.calibrated:
        route.status = "Assign modules and Calibrate Kit"
        return False
    graph, problems = builder.validate_route(route, kit)
    _set_issues(state, problems)
    if any(problem.severity == "ERROR" for problem in problems):
        route.status = "Route needs attention — run Audit"
        return False
    route.engine_mode = "LEGACY"
    geometry_nodes.clear_preview(route.uid)
    try:
        builder.build_route(context, route, kit)
    except (ValueError, RuntimeError) as error:
        route.status = f"Build failed: {error}"
        return False
    return True


class CTB_OT_route_add_kit(bpy.types.Operator):
    bl_idname = "ctb_route.add_kit"
    bl_label = "Add Route Kit"
    bl_description = "Create a reusable modular pipe, vent or cable route kit"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        kit = state.kits.add()
        kit.name = f"Route Kit {len(state.kits)}"
        state.kit_index = len(state.kits) - 1
        return {"FINISHED"}


class CTB_OT_route_remove_kit(bpy.types.Operator):
    bl_idname = "ctb_route.remove_kit"
    bl_label = "Remove Route Kit"
    bl_description = "Remove the active kit without deleting source mesh objects"
    bl_options = {"REGISTER", "UNDO"}

    @classmethod
    def poll(cls, context):
        state = getattr(context.scene, "ctb_route_builder", None)
        return state is not None and bool(state.kits)

    def execute(self, context):
        state = context.scene.ctb_route_builder
        index = min(state.kit_index, len(state.kits) - 1)
        state.kits.remove(index)
        for route in state.routes:
            if route.kit_index > index:
                route.kit_index -= 1
            elif route.kit_index == index:
                route.kit_index = 0
                route.status = "Kit removed — assign another kit"
        state.kit_index = min(index, max(0, len(state.kits) - 1))
        return {"FINISHED"}


class CTB_OT_route_analyze_kit(bpy.types.Operator):
    bl_idname = "ctb_route.analyze_kit"
    bl_label = "Auto Setup Selected Kit"
    bl_description = (
        "Select the modular Mesh pieces and let CTB detect Straight, corners, junctions, "
        "ends, axes and connector sockets automatically"
    )
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        kit = active_kit(state) or _ensure_default_kit(state)

        added = _add_selected_meshes_to_kit(context, kit)
        builder.migrate_legacy_modules(kit)

        detected = 0
        ignored = 0
        socketed = 0
        reasons = {}
        straight_items = []

        # First pass: classify every Mesh from its real geometry. Explicit semantic
        # names remain high-confidence hints, but opaque Rockstar names fall back
        # to boundary/opening analysis.
        for item in kit.modules:
            template = item.object
            if template is None or template.type != "MESH":
                item.enabled = False
                item.calibration_status = "Ignored - Mesh object required"
                ignored += 1
                continue

            previous_role = item.role
            role, confidence, reason = builder.infer_module_role(template)
            if role != "UNKNOWN":
                item.role = role
                item.enabled = True
                detected += 1
                reasons[role] = reasons.get(role, 0) + 1
            elif previous_role != "UNKNOWN":
                # Preserve an explicit Advanced/manual role only when automatic
                # geometry analysis cannot make a reliable decision.
                item.enabled = True
                role = previous_role
                reason = "manual fallback"
            else:
                item.enabled = False
                item.calibration_status = "Ignored - role not detected"
                ignored += 1
                continue

            item.calibration_status = f"Auto: {reason}" if confidence > 0.0 else reason
            if role == "STRAIGHT":
                straight_items.append(item)

        if not straight_items:
            _rebuild_simple_kit_slots(kit)
            kit.calibrated = False
            self.report(
                {"WARNING"},
                "No Straight module was detected. Select the modular Mesh pieces and run Auto Setup again.",
            )
            return {"FINISHED"}

        # The longest detected straight is the calibration reference. Axis setup
        # is automatic so the user does not need Forward/Up controls.
        primary_straight = max(
            straight_items,
            key=lambda item: _object_long_extent(item.object),
        )
        kit.forward_axis, kit.up_axis = builder.infer_kit_axes(primary_straight.object)

        expected = {
            "STRAIGHT": 2,
            "ELBOW_45": 2,
            "ELBOW_90": 2,
            "TEE": 3,
            "CROSS": 4,
            "END_CAP": 1,
        }

        # Second pass: create real connector sockets from open mesh ends.
        # Straight modules fall back to bounds if the source mesh is closed.
        for item in kit.modules:
            if not item.enabled or item.object is None:
                continue
            required = expected.get(item.role, 0)
            if required <= 0:
                item.socket_count = len(builder.socket_objects(item.object))
                continue

            existing = builder.socket_objects(item.object)
            sockets = existing
            if len(existing) != required:
                sockets = builder.auto_boundary_sockets(
                    context,
                    item.object,
                    item.role,
                    replace_existing=True,
                )

            if item.role == "STRAIGHT" and len(sockets) != 2:
                sockets = builder.auto_straight_sockets(
                    context,
                    item.object,
                    kit,
                    replace_existing=True,
                )

            item.socket_count = len(sockets)
            if len(sockets) == required:
                socketed += 1
            elif item.role != "STRAIGHT":
                # Optional fitting could not be solved confidently. Do not block
                # the whole kit: keep it visible in Advanced for manual repair.
                item.enabled = False
                item.calibration_status = (
                    f"Ignored - expected {required} connectors, found {len(sockets)}"
                )
                ignored += 1

        _rebuild_simple_kit_slots(kit)
        success, message = builder.calibrate_kit(context, kit)
        _rebuild_simple_kit_slots(kit)

        route = active_route(state)
        if route is not None and route.kit_index == state.kit_index:
            if success:
                _build_if_ready(context, state, route, kit)
            else:
                route.status = message

        role_summary = ", ".join(
            f"{role.replace('_', ' ').title()} {count}"
            for role, count in sorted(reasons.items())
        )
        parts = []
        if added:
            parts.append(f"{added} selected Mesh pieces added")
        if role_summary:
            parts.append(role_summary)
        parts.append(f"{socketed} modules connected")
        if ignored:
            parts.append(f"{ignored} ignored/needs review")
        parts.append(message)
        final_message = " | ".join(parts)

        self.report({"INFO"} if success else {"WARNING"}, final_message)
        return {"FINISHED"}


class CTB_OT_route_calibrate_kit(bpy.types.Operator):
    bl_idname = "ctb_route.calibrate_kit"
    bl_label = "Calibrate Kit"
    bl_description = "Measure the Straight module and derive route dimensions from the chosen local axes"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        kit = active_kit(state)
        if kit is None:
            self.report({"WARNING"}, "Add a route kit first.")
            return {"CANCELLED"}
        success, message = builder.calibrate_kit(context, kit)
        route = active_route(state)
        if success and route is not None and route.kit_index == state.kit_index:
            _build_if_ready(context, state, route, kit)
        self.report({"INFO"} if success else {"ERROR"}, message)
        return {"FINISHED"} if success else {"CANCELLED"}


class CTB_OT_route_add_selected_modules(bpy.types.Operator):
    bl_idname = "ctb_route.add_selected_modules"
    bl_label = "Add Selected Pieces"
    bl_description = "Add every selected Mesh object as a reusable module and detect its role from its name"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        kit = active_kit(state) or _ensure_default_kit(state)
        added = _add_selected_meshes_to_kit(context, kit)
        _sync_simple_kit_slots(kit)
        self.report({"INFO"}, f"Added {added} modular piece(s) to {kit.name}.")
        return {"FINISHED"}


class CTB_OT_route_remove_module(bpy.types.Operator):
    bl_idname = "ctb_route.remove_module"
    bl_label = "Remove Module"
    bl_description = "Remove the active piece from the kit without deleting its Blender object"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        kit = active_kit(context.scene.ctb_route_builder)
        if kit is None or not kit.modules:
            return {"CANCELLED"}
        index = min(kit.module_index, len(kit.modules) - 1)
        kit.modules.remove(index)
        kit.module_index = min(index, max(0, len(kit.modules) - 1))
        kit.calibrated = False
        return {"FINISHED"}


class CTB_OT_route_select_module(bpy.types.Operator):
    bl_idname = "ctb_route.select_module"
    bl_label = "Select Piece"
    bl_description = "Select the active kit module in the 3D View"

    def execute(self, context):
        kit = active_kit(context.scene.ctb_route_builder)
        item = active_module(kit)
        template = item.object if item is not None else None
        if template is None:
            return {"CANCELLED"}
        if context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.select_all(action="DESELECT")
        template.hide_set(False)
        template.select_set(True)
        context.view_layer.objects.active = template
        return {"FINISHED"}


class CTB_OT_route_select_module_sockets(bpy.types.Operator):
    bl_idname = "ctb_route.select_module_sockets"
    bl_label = "Select Sockets"
    bl_description = "Select every connector Empty belonging to the active module"

    def execute(self, context):
        kit = active_kit(context.scene.ctb_route_builder)
        item = active_module(kit)
        template = item.object if item is not None else None
        if template is None:
            return {"CANCELLED"}
        if context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.select_all(action="DESELECT")
        sockets = builder.socket_objects(template)
        for socket in sockets:
            socket.hide_set(False)
            socket.select_set(True)
        if sockets:
            context.view_layer.objects.active = sockets[0]
        self.report({"INFO"}, f"Selected {len(sockets)} socket(s).")
        return {"FINISHED"}


class CTB_OT_route_auto_straight_sockets(bpy.types.Operator):
    bl_idname = "ctb_route.auto_straight_sockets"
    bl_label = "Auto Straight Sockets"
    bl_description = "Create two outward-facing connector sockets at the Straight module bounds"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        kit = active_kit(context.scene.ctb_route_builder)
        item = active_module(kit)
        if item is None or item.object is None:
            return {"CANCELLED"}
        if item.role != "STRAIGHT":
            self.report({"ERROR"}, "Set the active module role to Straight first.")
            return {"CANCELLED"}
        sockets = builder.auto_straight_sockets(
            context, item.object, kit, replace_existing=True
        )
        item.socket_count = len(sockets)
        kit.calibrated = False
        self.report({"INFO"}, "Straight IN/OUT sockets created. Calibrate the kit.")
        return {"FINISHED"}


class CTB_OT_route_add_socket(bpy.types.Operator):
    bl_idname = "ctb_route.add_socket"
    bl_label = "Add Socket"
    bl_description = "Add a connector at selected mesh geometry, or at the 3D Cursor in Object Mode; local +X points outward"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        kit = active_kit(context.scene.ctb_route_builder)
        item = active_module(kit)
        template = item.object if item is not None else None
        if template is None:
            return {"CANCELLED"}

        local_position = template.matrix_world.inverted_safe() @ context.scene.cursor.location
        local_direction = builder._AXIS_VECTORS[kit.forward_axis].copy()
        if template.mode == "EDIT":
            try:
                import bmesh

                mesh = bmesh.from_edit_mesh(template.data)
                selected_vertices = [vertex for vertex in mesh.verts if vertex.select]
                if selected_vertices:
                    local_position = sum(
                        (vertex.co for vertex in selected_vertices),
                        template.data.vertices[0].co.copy() * 0.0,
                    ) / len(selected_vertices)
                    local_direction = sum(
                        (vertex.normal for vertex in selected_vertices),
                        template.data.vertices[0].co.copy() * 0.0,
                    )
                    if local_direction.length_squared <= 1.0e-10:
                        local_direction = builder._AXIS_VECTORS[kit.forward_axis].copy()
            except (ImportError, RuntimeError, IndexError):
                pass
        socket = builder._new_socket_empty(
            context, template, local_position, local_direction
        )
        item.socket_count = len(builder.socket_objects(template))
        kit.calibrated = False
        if template.mode == "EDIT":
            bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.select_all(action="DESELECT")
        socket.select_set(True)
        context.view_layer.objects.active = socket
        self.report({"INFO"}, "Socket added. Rotate it so local +X points outward from the module.")
        return {"FINISHED"}


class CTB_OT_route_remove_selected_sockets(bpy.types.Operator):
    bl_idname = "ctb_route.remove_selected_sockets"
    bl_label = "Remove Selected Sockets"
    bl_description = "Delete selected CTB connector empties only"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        removed = 0
        for obj in list(context.selected_objects):
            if obj.type == "EMPTY" and obj.get("ctb_route_socket"):
                bpy.data.objects.remove(obj, do_unlink=True)
                removed += 1
        kit = active_kit(context.scene.ctb_route_builder)
        if kit is not None:
            kit.calibrated = False
        self.report({"INFO"}, f"Removed {removed} connector socket(s).")
        return {"FINISHED"}


class CTB_OT_route_assign_active_kit(bpy.types.Operator):
    bl_idname = "ctb_route.assign_active_kit"
    bl_label = "Assign Active Kit"
    bl_description = "Use the kit selected above for the active route system"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        route = active_route(state)
        if route is None or not state.kits:
            return {"CANCELLED"}
        route.kit_index = min(state.kit_index, len(state.kits) - 1)
        route.status = f"Assigned kit: {state.kits[route.kit_index].name}"
        _build_if_ready(context, state, route, state.kits[route.kit_index])
        self.report({"INFO"}, route.status)
        return {"FINISHED"}


def _register_source(state, source):
    route = state.routes.add()
    route.uid = uuid.uuid4().hex
    route.name = source.name
    route.source_object = source
    route.kit_index = min(state.kit_index, max(0, len(state.kits) - 1))
    source["ctb_route_uid"] = route.uid
    state.route_index = len(state.routes) - 1
    return route


class CTB_OT_route_register_selected(bpy.types.Operator):
    bl_idname = "ctb_route.register_selected"
    bl_label = "Add Route System"
    bl_description = "Attach the active calibrated kit to the selected Curve or Mesh edge skeleton"
    bl_options = {"REGISTER", "UNDO"}

    @classmethod
    def poll(cls, context):
        return context.active_object is not None

    def execute(self, context):
        source = context.active_object
        if source.type not in {"CURVE", "MESH"}:
            self.report({"ERROR"}, "Select a Curve or Mesh object.")
            return {"CANCELLED"}
        state = context.scene.ctb_route_builder
        _ensure_default_kit(state)
        for index, route in enumerate(state.routes):
            if route.source_object == source:
                state.route_index = index
                self.report({"INFO"}, f"{source.name} is already a route system.")
                return {"FINISHED"}
        route = _register_source(state, source)
        built = _build_if_ready(context, state, route, active_kit(state, route))
        self.report(
            {"INFO"},
            f"Route system added: {source.name}" + (" (live output built)" if built else ""),
        )
        return {"FINISHED"}


def _remove_previous_test_routes(state):
    """Remove CTB-generated test routes without touching user-authored routes."""
    for index in reversed(range(len(state.routes))):
        route = state.routes[index]
        source = route.source_object
        if source is None or not source.get("ctb_route_test"):
            continue
        builder.clear_generated(route, remove_collection=True)
        geometry_nodes.clear_preview(route.uid)
        if source.name in bpy.data.objects:
            bpy.data.objects.remove(source, do_unlink=True)
        state.routes.remove(index)
    state.route_index = min(state.route_index, max(0, len(state.routes) - 1))


def _append_polyline(vertices, edges, points):
    start = len(vertices)
    vertices.extend(points)
    edges.extend(
        (start + index, start + index + 1)
        for index in range(len(points) - 1)
    )


def _test_route_geometry(kit):
    """Create an adaptive diagnostic graph using only fitting types the kit owns."""
    length = max(float(kit.module_length) * 4.0, 2.0)
    diag = length * 0.7071067811865476
    vertices = []
    edges = []
    tests = ["Straight"]

    has_45 = bool(builder.kit_module_records(kit, "ELBOW_45"))
    has_90 = bool(builder.kit_module_records(kit, "ELBOW_90"))
    has_tee = bool(builder.kit_module_records(kit, "TEE"))
    has_cross = bool(builder.kit_module_records(kit, "CROSS"))

    if has_45 and has_90:
        _append_polyline(
            vertices,
            edges,
            [
                (0.0, 0.0, 0.0),
                (length, 0.0, 0.0),
                (length, length, 0.0),
                (length + diag, length + diag, 0.0),
                (length + diag * 2.0, length, 0.0),
                (length + diag * 2.0 + length, length, 0.0),
            ],
        )
        tests.extend(["90 Corner", "45 Corner"])
    elif has_90:
        _append_polyline(
            vertices,
            edges,
            [
                (0.0, 0.0, 0.0),
                (length, 0.0, 0.0),
                (length, length, 0.0),
                (length * 2.0, length, 0.0),
            ],
        )
        tests.append("90 Corner")
    elif has_45:
        _append_polyline(
            vertices,
            edges,
            [
                (0.0, 0.0, 0.0),
                (length, 0.0, 0.0),
                (length + diag, diag, 0.0),
                (length + diag + length, diag, 0.0),
            ],
        )
        tests.append("45 Corner")
    else:
        _append_polyline(
            vertices,
            edges,
            [(0.0, 0.0, 0.0), (length * 3.0, 0.0, 0.0)],
        )

    if has_tee:
        y = -length * 2.5
        start = len(vertices)
        vertices.extend(
            [
                (-length, y, 0.0),
                (0.0, y, 0.0),
                (length, y, 0.0),
                (0.0, y + length, 0.0),
            ]
        )
        edges.extend(((start, start + 1), (start + 1, start + 2), (start + 1, start + 3)))
        tests.append("3-Way")

    if has_cross:
        y = -length * 5.5
        start = len(vertices)
        vertices.extend(
            [
                (0.0, y, 0.0),
                (-length, y, 0.0),
                (length, y, 0.0),
                (0.0, y + length, 0.0),
                (0.0, y - length, 0.0),
            ]
        )
        edges.extend(
            (
                (start, start + 1),
                (start, start + 2),
                (start, start + 3),
                (start, start + 4),
            )
        )
        tests.append("4-Way")

    if kit.end_cap is not None:
        tests.append("End Caps")
    if kit.clamp is not None:
        tests.append("Supports")
    return vertices, edges, tests


class CTB_OT_route_create_test(bpy.types.Operator):
    bl_idname = "ctb_route.create_test"
    bl_label = "Generate Auto Test Route"
    bl_description = (
        "Create and build a diagnostic route automatically from the detected kit "
        "so Straight, corners and available junctions can be checked immediately"
    )
    bl_options = {"REGISTER", "UNDO"}

    @classmethod
    def poll(cls, context):
        state = getattr(context.scene, "ctb_route_builder", None)
        kit = active_kit(state) if state is not None else None
        return kit is not None and kit.calibrated and kit.straight is not None

    def execute(self, context):
        state = context.scene.ctb_route_builder
        kit = active_kit(state)
        if kit is None or not kit.calibrated:
            self.report({"WARNING"}, "Run Auto Setup Selected Pieces first.")
            return {"CANCELLED"}

        if context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")

        _remove_previous_test_routes(state)
        vertices, edges, tests = _test_route_geometry(kit)

        mesh = bpy.data.meshes.new("CTB_AutoTestRoute_Mesh")
        mesh.from_pydata(vertices, edges, [])
        mesh.update()

        source = bpy.data.objects.new("CTB_AutoTestRoute", mesh)
        source.location = context.scene.cursor.location
        source["ctb_route_test"] = True
        source.display_type = "WIRE"
        source.show_in_front = True
        context.collection.objects.link(source)

        bpy.ops.object.select_all(action="DESELECT")
        source.select_set(True)
        context.view_layer.objects.active = source

        route = _register_source(state, source)
        route.name = "CTB Auto Test"
        route.auto_update = False
        built = _build_if_ready(context, state, route, kit)
        if not built:
            self.report({"WARNING"}, f"Test route created, but build paused: {route.status}")
            return {"FINISHED"}

        route.status = "Auto Test: " + " / ".join(tests)
        self.report(
            {"INFO"},
            f"Auto test built: {route.generated_piece_count} pieces — " + ", ".join(tests),
        )
        return {"FINISHED"}


class CTB_OT_route_add_curve(bpy.types.Operator):
    bl_idname = "ctb_route.add_curve"
    bl_label = "New Route Curve"
    bl_description = "Create and register a two-point 3D Curve skeleton at the cursor"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        _ensure_default_kit(state)
        curve = bpy.data.curves.new("CTB_RouteSkeleton", type="CURVE")
        curve.dimensions = "3D"
        curve.resolution_u = 4
        spline = curve.splines.new("POLY")
        spline.points.add(1)
        spline.points[0].co = (0.0, 0.0, 0.0, 1.0)
        spline.points[1].co = (2.0, 0.0, 0.0, 1.0)
        source = bpy.data.objects.new("CTB_Route", curve)
        source.location = context.scene.cursor.location
        context.collection.objects.link(source)
        bpy.ops.object.select_all(action="DESELECT")
        source.select_set(True)
        context.view_layer.objects.active = source
        route = _register_source(state, source)
        _build_if_ready(context, state, route, active_kit(state, route))
        bpy.ops.object.mode_set(mode="EDIT")
        self.report({"INFO"}, "Live Route Curve created. Move or extrude points to extend it.")
        return {"FINISHED"}


class CTB_OT_route_remove(bpy.types.Operator):
    bl_idname = "ctb_route.remove"
    bl_label = "Remove Route System"
    bl_description = "Remove the active route system and its generated output; keep the skeleton and kit source objects"
    bl_options = {"REGISTER", "UNDO"}

    @classmethod
    def poll(cls, context):
        state = getattr(context.scene, "ctb_route_builder", None)
        return state is not None and bool(state.routes)

    def execute(self, context):
        state = context.scene.ctb_route_builder
        index = min(state.route_index, len(state.routes) - 1)
        route = state.routes[index]
        source = route.source_object
        builder.clear_generated(route, remove_collection=True)
        geometry_nodes.clear_preview(route.uid)
        if source is not None and source.get("ctb_route_uid") == route.uid:
            del source["ctb_route_uid"]
        state.routes.remove(index)
        state.route_index = min(index, max(0, len(state.routes) - 1))
        state.issues.clear()
        self.report({"INFO"}, "Route system removed; skeleton preserved.")
        return {"FINISHED"}


class CTB_OT_route_validate(bpy.types.Operator):
    bl_idname = "ctb_route.validate"
    bl_label = "Audit Route"
    bl_description = "Check skeleton topology, missing modules, short spans and GTA-oriented performance risks"
    bl_options = {"REGISTER"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        route = active_route(state)
        if route is None:
            self.report({"WARNING"}, "Add or register a route first.")
            return {"CANCELLED"}
        kit = active_kit(state, route)
        graph, problems = builder.validate_route(route, kit)
        route.point_count = len(graph.points)
        route.segment_count = len(graph.edges)
        route.component_count = len(graph.components) if graph.points else 0
        route.total_length = graph.total_length
        problems.extend(_performance_problems(route))
        if not problems:
            problems.append(
                builder.RouteProblem(
                    "INFO", "ROUTE_OK", "Route topology and kit assignment passed the audit.", route.name
                )
            )
        _set_issues(state, problems)
        route.status = (
            f"Audit: {state.issue_count_error} errors, {state.issue_count_warning} warnings"
        )
        level = {"ERROR"} if state.issue_count_error else {"INFO"}
        self.report(level, route.status)
        return {"FINISHED"}


class CTB_OT_route_build(bpy.types.Operator):
    bl_idname = "ctb_route.build"
    bl_label = "Build Route"
    bl_description = "Rebuild linked modular pieces from the current skeleton"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        route = active_route(state)
        if route is None:
            self.report({"WARNING"}, "Add or register a route first.")
            return {"CANCELLED"}
        kit = active_kit(state, route)
        graph, problems = builder.validate_route(route, kit)
        _set_issues(state, problems)
        if any(problem.severity == "ERROR" for problem in problems):
            self.report({"ERROR"}, problems[0].message)
            return {"CANCELLED"}
        geometry_nodes.clear_preview(route.uid)
        route.engine_mode = "LEGACY"
        try:
            result = builder.build_route(context, route, kit)
        except (ValueError, RuntimeError) as error:
            self.report({"ERROR"}, str(error))
            route.status = f"Build failed: {error}"
            return {"CANCELLED"}
        problems.extend(_performance_problems(route))
        _set_issues(state, problems)
        self.report(
            {"INFO"},
            f"Built {result.piece_count:,} pieces / {result.triangle_count:,} triangles.",
        )
        return {"FINISHED"}


class CTB_OT_route_build_gn_preview(bpy.types.Operator):
    bl_idname = "ctb_route.build_gn_preview"
    bl_label = "Build GN Preview"
    bl_description = (
        "Build the v0.7 Geometry Nodes live preview using exact Straight instances; "
        "path edits update procedurally without rebuilding Blender objects"
    )
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        state = context.scene.ctb_route_builder
        route = active_route(state)
        if route is None:
            self.report({"WARNING"}, "Add or register a route first.")
            return {"CANCELLED"}
        kit = active_kit(state, route)
        if kit is None or not kit.calibrated:
            self.report({"WARNING"}, "Run Auto Setup Selected Pieces first.")
            return {"CANCELLED"}

        builder.clear_generated(route)
        try:
            preview = geometry_nodes.build_straight_preview(context, route, kit)
        except (ValueError, RuntimeError, KeyError) as error:
            route.engine_mode = "LEGACY"
            route.status = f"GN preview failed: {error}"
            self.report({"ERROR"}, str(error))
            return {"CANCELLED"}

        if context.mode != "OBJECT":
            try:
                bpy.ops.object.mode_set(mode="OBJECT")
            except RuntimeError:
                pass
        bpy.ops.object.select_all(action="DESELECT")
        preview.hide_set(False)
        preview.select_set(True)
        context.view_layer.objects.active = preview
        self.report(
            {"INFO"},
            f"GN v0.7 preview ready: {route.generated_piece_count:,} exact Straight instances.",
        )
        return {"FINISHED"}


class CTB_OT_route_clear(bpy.types.Operator):
    bl_idname = "ctb_route.clear"
    bl_label = "Clear Live Output"
    bl_description = "Delete only the generated linked pieces and preserve the skeleton"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        route = active_route(context.scene.ctb_route_builder)
        if route is None:
            return {"CANCELLED"}
        removed = builder.clear_generated(route)
        removed += geometry_nodes.clear_preview(route.uid)
        route.engine_mode = "LEGACY"
        route.status = "Output cleared"
        self.report({"INFO"}, f"Removed {removed:,} generated route object(s).")
        return {"FINISHED"}


class CTB_OT_route_bake(bpy.types.Operator):
    bl_idname = "ctb_route.bake"
    bl_label = "Bake Optimized Mesh"
    bl_description = "Bake the active Python or Geometry Nodes route into exportable mesh output"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        route = active_route(context.scene.ctb_route_builder)
        if route is None:
            return {"CANCELLED"}

        if route.engine_mode == "GEOMETRY_NODES":
            try:
                baked_object = geometry_nodes.bake_preview(context, route)
            except (ValueError, RuntimeError) as error:
                self.report({"ERROR"}, str(error))
                return {"CANCELLED"}
            bpy.ops.object.select_all(action="DESELECT")
            baked_object.select_set(True)
            context.view_layer.objects.active = baked_object
            if route.hide_source_after_bake and route.source_object is not None:
                route.source_object.hide_set(True)
            route.status = f"GN baked: {len(baked_object.data.vertices):,} vertices"
            self.report({"INFO"}, f"Geometry Nodes route baked to {baked_object.name}.")
            return {"FINISHED"}

        try:
            baked = builder.bake_route(context, route)
        except (ValueError, RuntimeError) as error:
            self.report({"ERROR"}, str(error))
            return {"CANCELLED"}
        bpy.ops.object.select_all(action="DESELECT")
        for obj in baked:
            obj.select_set(True)
        if baked:
            context.view_layer.objects.active = baked[0]
        self.report({"INFO"}, f"Baked route to {len(baked)} mesh object(s).")
        return {"FINISHED"}


class CTB_OT_route_select_source(bpy.types.Operator):
    bl_idname = "ctb_route.select_source"
    bl_label = "Select Skeleton"
    bl_description = "Select and frame the active route skeleton"

    def execute(self, context):
        route = active_route(context.scene.ctb_route_builder)
        source = route.source_object if route is not None else None
        if source is None:
            return {"CANCELLED"}
        if context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.select_all(action="DESELECT")
        source.hide_set(False)
        source.select_set(True)
        context.view_layer.objects.active = source
        try:
            bpy.ops.view3d.view_selected(use_all_regions=False)
        except RuntimeError:
            pass
        return {"FINISHED"}


class CTB_OT_route_select_output(bpy.types.Operator):
    bl_idname = "ctb_route.select_output"
    bl_label = "Select Output"
    bl_description = "Select the active generated route preview or generated pieces"

    def execute(self, context):
        route = active_route(context.scene.ctb_route_builder)
        if route is None:
            return {"CANCELLED"}

        if context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.select_all(action="DESELECT")

        if route.engine_mode == "GEOMETRY_NODES":
            preview = geometry_nodes.preview_object(route.uid)
            if preview is None:
                return {"CANCELLED"}
            preview.hide_set(False)
            preview.select_set(True)
            context.view_layer.objects.active = preview
            self.report({"INFO"}, "Selected Geometry Nodes route preview.")
            return {"FINISHED"}

        collection = route.generated_collection
        if collection is None:
            return {"CANCELLED"}
        selected = []
        for obj in collection.objects:
            if obj.get("ctb_route_generated") == route.uid:
                obj.select_set(True)
                selected.append(obj)
        if selected:
            context.view_layer.objects.active = selected[0]
        self.report({"INFO"}, f"Selected {len(selected):,} generated pieces.")
        return {"FINISHED"}


_CLASSES = (
    CTB_OT_route_add_kit,
    CTB_OT_route_remove_kit,
    CTB_OT_route_analyze_kit,
    CTB_OT_route_calibrate_kit,
    CTB_OT_route_add_selected_modules,
    CTB_OT_route_remove_module,
    CTB_OT_route_select_module,
    CTB_OT_route_select_module_sockets,
    CTB_OT_route_auto_straight_sockets,
    CTB_OT_route_add_socket,
    CTB_OT_route_remove_selected_sockets,
    CTB_OT_route_assign_active_kit,
    CTB_OT_route_register_selected,
    CTB_OT_route_create_test,
    CTB_OT_route_add_curve,
    CTB_OT_route_remove,
    CTB_OT_route_validate,
    CTB_OT_route_build,
    CTB_OT_route_build_gn_preview,
    CTB_OT_route_clear,
    CTB_OT_route_bake,
    CTB_OT_route_select_source,
    CTB_OT_route_select_output,
)


def register():
    for cls in _CLASSES:
        bpy.utils.register_class(cls)


def unregister():
    for cls in reversed(_CLASSES):
        bpy.utils.unregister_class(cls)
