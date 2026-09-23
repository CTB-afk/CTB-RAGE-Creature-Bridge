# CTB MLO Studio

CTB MLO Studio is a Blender 5.2 extension focused on production workflow,
QA and profiling for GTA V / FiveM MLO work.

## Version 0.4.1 — Live Modular Route Builder

Version 0.4.1 adds a non-destructive modular routing workflow for pipes, vents,
electrical conduit, cable trays, sewers, sprinklers and similar environment
details.

The default workflow is kit-first and fully live: assign and calibrate modules
once, select a skeleton, click **Add Route System**, then extend or edit the
skeleton. Full-size Straight modules repeat end-to-end automatically as the
route length grows. Only the final remainder module is scaled when **Fill Final
Gap** is enabled; the complete module chain is never evenly stretched unless
**Fit Entire Span** is selected explicitly.

### Route Builder workflow

1. Create a **Route Kit** and assign reusable Blender mesh objects:
   Straight, 45° Elbow, 90° Elbow, T-Junction, Cross, End Cap and Clamp.
2. Set the mesh-local Forward and Up axes, then click **Calibrate Kit**.
   Calibration measures the straight module, its nominal radius and fitting
   clearance without modifying the source meshes.
3. Click **New Route Curve**, or select a Curve / Mesh skeleton and use
   **Use Selected Skeleton**. In Mesh Edit Mode, selected edges are used; when
   no edges are selected, the full mesh edge graph is used.
4. Click **Add Route System**. CTB immediately creates linked module objects
   inside a dedicated `CTB_ROUTE_*` collection. The source skeleton stays editable.
5. **Live Route** is enabled by default. Extending a segment repeats additional
   full-size modules automatically. Disable it only for very large networks and
   use **Rebuild Now** manually.
6. Run **Audit** before baking. CTB reports missing fitting types, short spans,
   disconnected components, invalid kit axes and GTA-oriented piece, triangle
   and material-slot risks.
7. Use **Bake Optimized Mesh** to realize linked pieces into exportable meshes.
   Baking can join the result, hide the skeleton and optionally clear only the
   live output. Kit source objects and the route skeleton are preserved.

### Route behavior and conventions

- Straight modules are tiled along every skeleton edge.
- **Repeat Exact** preserves the calibrated module length and places copies
  end-to-end. **Fill Final Gap** scales only one final copy when the remaining
  span is shorter than a full module.
- **Fit Entire Span** is an optional mode that slightly scales all copies so a
  segment closes evenly.
- Degree-one nodes receive End Caps; two-edge bends select 45° or 90° Elbows;
  degree-three nodes receive T-Junctions; nodes with four or more connections
  receive Cross fittings.
- Curves may contain multiple splines. Endpoints closer than Merge Distance are
  welded, allowing separately drawn splines to form junctions.
- Mesh skeletons support true branches and are the recommended authoring method
  for complex networks.
- Fitting meshes should use the configured Forward axis for the primary leg and
  Up axis as the fitting-plane normal. Applying transforms before kit
  calibration gives the most predictable result.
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
