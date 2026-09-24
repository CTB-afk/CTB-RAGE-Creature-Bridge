# CTB Route Builder v0.7 — Hybrid Geometry Nodes Architecture

## Decision

CTB Route Builder v0.7 uses a hybrid architecture:

- **Python remains the controller and analyzer.**
- **Geometry Nodes becomes the live route-generation engine.**

The existing connector builder is retained as a fallback while the Geometry
Nodes engine is validated against real GTA V / FiveM modular kits.

## Why

The v0.6 automatic test proved that route topology and automatic kit setup work,
but also exposed two limits of object-by-object Python generation:

1. live editing creates/rebuilds many Blender objects;
2. a wrong module classification is amplified into repeated overlaps.

Geometry Nodes is better suited to procedural instancing and immediate path
editing. Python remains better for kit analysis, sockets, compatibility, QA,
presets, diagnostics and export orchestration.

## Team review

### Blender / Geometry Nodes

Use Geometry Nodes for:

- exact modular instancing;
- tangent/normal based orientation;
- live Curve/Mesh path updates;
- variants, supports and details;
- later junction placement;
- preview performance.

Do not deform GTA source meshes by default.

### Python / Add-on architecture

Keep Python responsible for:

- automatic module classification;
- connector/socket analysis;
- compatible-family grouping;
- UI and presets;
- route QA;
- bake/export orchestration;
- migration and diagnostics.

### Modular 3D pipeline

The default mode must preserve original source geometry:

- Repeat Exact is the default.
- Stretch/Fit is opt-in only.
- Placement is socket/axis aware.
- UVs and materials must survive preview and bake.

### GTA V / FiveM pipeline

Geometry Nodes is authoring-only. Final output must become ordinary mesh data
before Sollumz / GTA resource export.

## v0.7 roadmap

### v0.7.0 — GN Foundation

Goal: prove the engine with Straight modules before adding fitting complexity.

- dedicated Geometry Nodes preview object;
- exact Straight spacing from calibrated socket span;
- path sampling by distance;
- orientation from tangent + normal;
- Curve and Mesh-edge paths;
- native GN live updates with no Python depsgraph rebuild;
- legacy Python builder remains available;
- GN bake path;
- route-owned preview/proxy cleanup.

Acceptance gate:

1. Auto Setup reaches Kit Ready.
2. Build GN Live Preview.
3. Straight pieces repeat with no scaling.
4. Editing/extruding the path updates instantly.
5. No object-per-piece rebuild occurs.
6. Bake produces ordinary mesh output.

### v0.7.1 — Corner Solver

- measure real socket angle;
- distinguish Straight / 45 / 90 using connector directions;
- reserve fitting clearances;
- place exact 45° and 90° modules;
- QA gaps and overlaps at every connector.

### v0.7.2 — Compatible Module Families

- compare opening width/height/profile;
- group only mutually compatible modules;
- prevent unrelated pieces from becoming Straight variants;
- expose confidence and incompatibility reasons.

### v0.7.3 — Details / Variation

- supports and clamps;
- detail placement;
- sequential/random/weighted variants;
- seed controls.

### v0.7.4 — Junctions

- T;
- Y;
- Cross;
- branch topology.

### v0.7.5 — Production Bake

- realize instances;
- preserve UVs/materials;
- join/split strategy;
- GTA/FiveM-oriented QA;
- handoff to Sollumz workflow.

## v0.7.0 node pipeline

The first Geometry Nodes graph is intentionally small:

```text
Route Object Info
      |
Curve (or Mesh -> Curve)
      |
Curve Length -----------------------------+
      |                                    |
floor(length / module_length)              |
      |                                    |
Mesh Line points                           |
      |                                    |
Index * module_length + module_length/2    |
      |                                    |
Sample Curve <-----------------------------+
      |
Position + Tangent + Normal
      |
Axes to Rotation
      |
Instance on Points <--- normalized Straight proxy
      |
GN Preview
```

The Straight proxy is a private route-owned mesh copy centered on its connector
pair. Source kit objects are never modified.

## Safety rules

- Never delete source kit objects.
- Never delete user-authored route paths.
- GN preview/proxy resources carry the route UID and can be removed independently.
- Switching to Legacy removes only the GN preview.
- Clearing/removing a route removes both live engines' generated output.
- Legacy remains available until the GN acceptance gates pass on real kits.
