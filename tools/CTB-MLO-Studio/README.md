# CTB MLO Studio

CTB MLO Studio is a Blender 5.2 add-on focused on production workflow, QA and profiling for GTA V / FiveM MLO work.

Version 0.1.0 is the foundation milestone.

Current features:
- Blender 5.2 Extension manifest.
- Non-invasive Sollumz detection.
- Selected MLO bridge using Blender-exposed Sollumz data.
- Scene profiling: objects, meshes, triangles, materials, textures and lights.
- Approximate uncompressed texture-memory upper estimate.
- Room, portal, entity, entity-set and collision-material discovery.
- Baseline MLO validation.
- RSC7-aware collision checks:
  - collision Room ID must fit the 5-bit RSC7 field;
  - Ped Density must fit the 3-bit RSC7 field;
  - collision Room ID must reference an existing zero-based MLO room index.
- Portal checks for missing rooms, same-room links, degenerate area, opacity and audio-occlusion ranges.
- Limbo room entity-limit check.

Design rules:
- Do not replace Sollumz.
- Do not copy upstream implementation code into CTB.
- Read stable Blender data exposed by Sollumz where possible.
- Use the repository Ref sources as engineering references and validation evidence.
- Keep GTA resource authoring/export owned by Sollumz.
- Keep CTB focused on production management, QA, performance and workflow automation.

Install during development:
1. Zip the contents of tools/CTB-MLO-Studio so blender_manifest.toml is at the ZIP root.
2. In Blender 5.2, use Install from Disk in Extensions/Add-ons.
3. Enable Sollumz.
4. Open 3D View > N-panel > CTB MLO.
5. Select the target YTYP/MLO in Sollumz and click Scan MLO Project.

Next milestone (v0.2):
- Room Manager with isolate/select workflow.
- Per-room geometry/material/light stats.
- Heavy object list with viewport selection.
- Portal graph and stronger portal topology validation.
