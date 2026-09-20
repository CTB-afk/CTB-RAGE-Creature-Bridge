# v0.6.8-alpha source checkpoint

Status: **pending local CodeX compile + deer preflight validation**.

Starting point: v0.6.7 successfully corrected target-species selection. The selected locomotion candidate is now deer and decodes 48/48 finite samples, but production RSC7 bake remains blocked because the candidate is still discovered heuristically rather than through an authoritative movement-metadata edge.

## Objective

Resolve the Golden Deer `MovementClipSet` reference:

`NbzbDDA_0xBB22CDED`

into an exact CodeX/RDR2 resource or YCD relationship.

## Source changes

Working source changes are concentrated in:

- `CTB-CreatureBridge.EngineHost/Program.cs`
- `CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs`

v0.6.8:

- passes captured MetaPed animation metadata into the animation probe;
- parses the `MovementClipSet` collision-label hash;
- checks exact RPF `FileHash` matches;
- probes `DataFileMgr.TryGetStreamEntry` across available RPF8 extension types;
- probes target-deer YCD dictionary/internal public hash members;
- if direct/YCD resolution fails, performs a bounded diagnostic scan of `EnabledDataFiles` for the target hash;
- records direct/YCD/data-file hints and errors in the animation JSON;
- allows `ReadyForRsc7Bake` only when the selected deer candidate has an authoritative edge through exact `ClipDictionaryName` or exact `MovementClipSet -> YCD` evidence;
- leaves the proven 311-bone RDR-FULL geometry path unchanged.

Expected new diagnostics:

```text
[RDR-ANIM] MovementClipSet probe: ...
[RDR-ANIM] MovementClipSet result: ...
[RDR-ANIM] movement-direct ...
[RDR-ANIM] movement-ycd ...
[RDR-ANIM] movement-datafile ...
```

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.6.8-alpha.zip`

SHA-256:

`40b9054045cff3dd4922a0bcff3feadf81cd69d7a7341c68dcd68b585362026c`

Do not mark v0.6.8 verified until the owner's real CodeX build and deer preflight complete.
