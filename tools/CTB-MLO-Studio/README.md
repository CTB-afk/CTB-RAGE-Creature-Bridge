# CTB MLO Studio

## Version 0.7.0 — Geometry Nodes Core Foundation

CTB Route Builder now includes the first hybrid Geometry Nodes engine while
keeping the existing Python connector builder available for comparison and
fallback.

After a route is created or selected, click **Build GN Live Preview**:

- CTB creates one procedural preview object instead of one Blender object per
  Straight piece.
- The calibrated Straight module is copied into a private route-owned proxy;
  source kit meshes are not modified.
- Pieces are sampled at exact connector-span intervals.
- Orientation comes from the route tangent and normal using the kit's detected
  Forward/Up axes.
- Curve paths and Mesh edge paths are supported.
- Editing the path updates the Geometry Nodes preview natively; the Python
  depsgraph rebuild loop is bypassed for GN routes.
- **Legacy Build** remains available beside the GN engine.
- **Bake to Mesh** recognizes the active engine and can bake the GN preview into
  ordinary mesh output.

v0.7.0 deliberately validates Straight placement first. 45°/90° fitting
placement, compatible module families, details and junctions are staged in the
next v0.7 milestones.

Architecture and acceptance gates:
`docs/CTB_ROUTE_BUILDER_V0_7_ARCHITECTURE.md`

## Version 0.6.2 — Automatic Test Route

After a kit reaches **Kit Ready**, the Route section now includes
**Generate Auto Test Route**. CTB creates a temporary Mesh skeleton at the 3D
Cursor and immediately builds it with the active kit.

The diagnostic layout adapts to the pieces that were actually detected:
- always exercises Straight modules;
- adds 45° turns when a Soft Corner exists;
- adds 90° turns when a Corner exists;
- adds a separate 3-Way branch test when a T/Y module exists;
- adds a separate 4-Way cross test when a Cross module exists;
- includes End Caps and Supports when available.

Running the command again removes only the previous CTB-generated test route and
replaces it. User-authored routes are preserved.

CTB MLO Studio is a Blender 5.2 extension focused on production workflow,
QA and profiling for GTA V / FiveM MLO work.

## Version 0.6.1 — Automatic Kit Detection

Version 0.6.1 removes the need to manually fill Straight / Corner / T / Cross
slots for normal use.

1. Select all modular **Mesh** pieces in the viewport.
2. Click **Auto Setup Selected Pieces**.
3. CTB classifies modules from explicit names when available, then falls back to
   real mesh boundary/opening geometry for opaque Rockstar asset names.
4. CTB infers Straight / 45° / 90° / 3-Way / 4-Way / End roles, chooses a
   practical Forward/Up axis pair, creates connector sockets, and calibrates the
   kit automatically.
5. Optional pieces that cannot be solved confidently are ignored instead of
   blocking the entire kit. They remain visible under **Advanced** for manual
   correction.
6. Once the status becomes **Kit Ready**, create or select a route and edit the
   path with Live Rebuild enabled.

The compact UI now focuses on one automatic setup button plus a detected-module
summary. Manual role overrides and connector tools remain under **Advanced**.

## Version 0.6.0 — Easy Route Workflow

Version 0.6 keeps the connector-based solver from 0.5, but moves the technical
setup behind a much simpler authoring flow inspired by production route tools:

1. Select modular Mesh pieces or assign the main Straight / Corner / 3-Way /
   4-Way / End / Support objects in the **Kit** section.
2. Click **Analyze Kit** once. CTB detects common Rockstar-style names such as
   `pipe_straight`, `turn_big`, `turn_small`, `joint_t`, `joint_x`,
   `joint_y`, `sucker` and `mount`.
3. Straight connectors are generated automatically. For open fitting meshes,
   CTB also detects large boundary loops and creates socket connectors from the
   real open ends. Ambiguous or closed meshes are left untouched instead of
   receiving a destructive guess.
4. Create a **New Route** or use a selected Curve / Mesh path, then click
   **Build / Rebuild**. **Live Rebuild** is enabled by default.
5. Edit or extrude the path in the viewport; linked modular pieces update live.
6. Use **Bake to Mesh** only when the route is ready for export.

The default panel now exposes only Kit, Route, Style and Output. Connector
roles, sockets, merge tolerance, solver controls and detailed diagnostics live
under **Advanced**. The old multi-variant connector workflow remains available
there and is still used internally by the builder.

## Version 0.5.0 — Connector Kit Route Builder

Version 0.5 replaces bounds-only routing with connector-based modular assembly.
Creators can select an entire set of separate vent, pipe, conduit or cable-tray
pieces and add them to one Route Kit. Every fitting uses explicit socket points,
so CTB aligns the real connection faces rather than guessing from an object's
origin or deforming its shape.

### Route Builder workflow

1. Create a **Route Kit**, select all separate modular Mesh objects, then click
   **Add Selected Pieces**.
2. Assign each module role: Straight, 45° Elbow, 90° Elbow, T-Junction, Cross,
   End Cap or Clamp. CTB detects common role names automatically; ambiguous
   pieces remain Unassigned until confirmed.
3. Straight pieces can use **Auto IN / OUT**. For other fittings, select the
   module's connection-face vertices and click **Add Socket**. The new Arrow
   Empty is placed at the face center; rotate it only when necessary so local
   +X points outward from the piece. Required socket counts are 2 for Straight
   and Elbows, 3 for Tee, 4 for Cross and 1 for End Cap.
4. Click **Calibrate Kit**. CTB validates every module and measures every
   Straight length variant between its sockets.
5. Create a new Route Curve, or select a Curve / Mesh edge skeleton and click
   **Add Route System**. In Mesh Edit Mode, selected edges are used; when no
   edges are selected, the complete edge graph is used.
6. **Live Route** is enabled by default. Editing route length or branches
   rebuilds linked module instances automatically.
7. Run **Audit**, then use **Bake Optimized Mesh** to realize linked pieces.
   Baking can join the result, hide the skeleton and optionally clear only the
   live output. Kit source objects and the route skeleton are preserved.

### Route behavior and conventions

- Module meshes are never stretched in Connector mode.
- Straight length variants are packed longest-first between fitting sockets.
  If a span cannot close exactly, the status reports the unmatched length so a
  shorter Straight variant can be added to the kit.
- Degree-one nodes receive End Caps; two-edge bends select 45° or 90° Elbows;
  degree-three nodes receive T-Junctions; four-edge nodes receive Cross fittings.
- Fitting orientation is solved from its socket directions and the route's
  outgoing branches. Fitting clearance comes from the real socket positions.
- Curves may contain multiple splines. Endpoints closer than Merge Distance are
  welded, allowing separately drawn splines to form junctions.
- Mesh skeletons support true branches and are the recommended authoring method
  for complex networks.
- Apply transforms before socket authoring for the most predictable result.
- Generated objects are linked duplicates of the kit meshes during authoring;
  the Route Profile reports their expanded export triangle cost.
- The Safety Piece Limit prevents accidental generation of thousands of pieces
  from a tiny module or over-sampled curve.

## MLO Manager — Room Context + Performance Analyzer

- Non-invasive Sollumz integration; CTB does not modify Sollumz.
- Selected-MLO scanner for rooms, portals, entities, entity sets and collision materials.
- Full-scene profile for objects, meshes, triangles, materials, textures and lights.
- Per-room profile:
  - linked objects and descendant meshes;
  - triangles, materials, unique textures and lights;
  - texture-memory upper estimate;
  - portal count and connected-room names;
  - twenty heaviest meshes.
- Room Manager actions:
  - **Select** all linked room objects;
  - **Entities Only** isolates linked entities for asset-level inspection;
  - **Room + Shell** adds scene geometry whose world-space bounds intersect the
    selected Sollumz room bounds;
  - **Frame** the room in the 3D View;
  - **Restore Previous Visibility** without exposing objects that were hidden before isolation.
- Configurable context padding around room bounds.
- Heaviest-room ranking and clickable heavy-object list.
- Performance Analyzer:
  - material-slot count as a transparent draw-call proxy;
  - 4K-or-larger texture count;
  - textures shared across rooms versus exclusive to one room;
  - room-overlapping light count using Sollumz/Blender cutoff distance;
  - unique mesh-data and reused-mesh counts;
  - LOW / MEDIUM / HIGH / CRITICAL room risk score;
  - actionable room-specific optimization recommendations.
- Portal graph connectivity warning.
- RSC7-aware collision checks.
- Limbo count is now an explicit Sollumz editor guideline warning, not a claimed engine error.

### Room Context behavior

Sollumz stores room bounds relative to the selected MLO archetype asset.
CTB transforms all eight bound corners through the asset world matrix, then
tests scene-object world AABBs against the resulting room AABB. This avoids
assuming that the MLO is placed at the world origin. Objects spanning multiple
rooms can appear in more than one room context; CTB never splits or modifies
their geometry.

## Install

1. Zip the contents of `tools/CTB-MLO-Studio` so `blender_manifest.toml`
   is at the ZIP root.
2. In Blender 5.2 use **Edit > Preferences > Get Extensions / Add-ons >
   Install from Disk**.
3. Enable Sollumz.
4. Open **3D View > N-panel > CTB MLO**.
5. Select the target YTYP/MLO in Sollumz and click **Scan MLO Project**.

Sollumz is required for MLO scanning, but Route Builder itself can be used in a
regular Blender scene without a selected MLO.

## Profiling interpretation

Texture memory is an uncompressed source-image upper estimate including a full
mip chain. It is not the final DDS or YTD file size. Per-room texture totals
count each unique image once inside that room; shared textures can therefore
appear in more than one room.

## Design rules

- Do not replace Sollumz.
- Do not copy upstream implementation code into CTB.
- Read Blender data exposed by Sollumz through a narrow integration adapter.
- Keep GTA resource authoring/export owned by Sollumz.
- Keep CTB focused on project management, QA, performance and workflow automation.

## Next milestone

The next milestone will add reusable kit import/export presets, room-aware route
splitting and stronger portal/collision QA.
