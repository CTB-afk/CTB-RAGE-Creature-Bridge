# v0.7.10-alpha — CS1628 dictHash compile hotfix

Status: **SOURCE CHECKPOINT / PENDING LOCAL VALIDATION**

Built directly from v0.7.9-alpha after the owner's real local CodeX build failed with CS1628 in `Rdr2AnimationDiscoveryProbe.ResolveExactYcd`.

## Change

`dictHash` is an `out` parameter and was referenced inside a LINQ lambda. v0.7.10 copies it to an ordinary local first:

```csharp
var resolvedDictHash = dictHash;
var byHash = manager.EntryDict.Values
    .OfType<Rpf8FileEntry>()
    .FirstOrDefault(x => x.FileExtId == Rpf8FileExt.ycd && x.FileHash.Hash == resolvedDictHash);
```

No resolver behavior is intentionally changed.

## Build kit

`CTB-CreatureBridge-EngineBuild-v0.7.10-alpha.zip`

SHA-256:

`4d012dc3b10ffb095187d786f36d925f9afe6ac49df0c1635fe96386b238efa5`

## Source patch

`CTB-CreatureBridge-v0.7.10.patch`

SHA-256:

`76ff279acf500393f4bb5f5b571c5bbefcbc479b6ae3ce400ef7e95815a27f20`

## Next gate

Run `BUILD_ENGINE.bat` against the owner's real CodeX tree. Only after a successful compile should the same Golden Deer preflight be run to test the v0.7.9 authoritative ClipSet-chain logic.
