# CTB MLO Studio

CTB MLO Studio is a Blender 5.2 extension focused on production workflow,
QA and profiling for GTA V / FiveM MLO work.

## Version 0.2.1 — Room Manager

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
  - **Isolate** a room from every other scene object while keeping required
    parent objects visible;
  - **Frame** the room in the 3D View;
  - **Restore Previous Visibility** without exposing objects that were hidden before isolation.
- Heaviest-room ranking and clickable heavy-object list.
- Portal graph connectivity warning.
- RSC7-aware collision checks.
- Limbo count is now an explicit Sollumz editor guideline warning, not a claimed engine error.

### 0.2.1 isolation fix

Version 0.2.0 isolated only objects linked to other MLO entities. Large working
scenes could therefore leave unlinked shell, helper and imported objects
visible. Version 0.2.1 backs up the visibility of every scene object, hides
everything outside the selected room (except required ancestors), and restores
the exact previous object visibility when requested.

## Install

1. Zip the contents of `tools/CTB-MLO-Studio` so `blender_manifest.toml`
   is at the ZIP root.
2. In Blender 5.2 use **Edit > Preferences > Get Extensions / Add-ons >
   Install from Disk**.
3. Enable Sollumz.
4. Open **3D View > N-panel > CTB MLO**.
5. Select the target YTYP/MLO in Sollumz and click **Scan MLO Project**.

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

Version 0.3 will deepen performance analysis: shared-vs-unique texture cost,
material/draw-call pressure, overlapping light ranges and smarter split
recommendations.
