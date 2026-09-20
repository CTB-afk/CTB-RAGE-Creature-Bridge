# v0.7.14-alpha compile hotfix checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## v0.7.13 local build result

The owner's real CodeX build failed before preflight:

```text
Rdr2AnimationDiscoveryProbe.cs(2626,25): CS0103 ReadUInt32LE does not exist in the current context
Rdr2AnimationDiscoveryProbe.cs(2626,60): CS0103 ReadUInt32BE does not exist in the current context
```

Cause: `ReadUInt32LE` and `ReadUInt32BE` already exist in the file, but as **local functions inside another method**. The new v0.7.13 `ResolveYcdByLogicalClipDictionaryHash` method cannot access them.

## v0.7.14 fix

The logical-YCD raw prefilter's local `ContainsHash` now decodes the same 4-byte little-endian and big-endian values inline.

No change to:

- YCD entry/byte budgets;
- logical clip-dictionary matching;
- authoritative movement promotion rules;
- animation hydration;
- 311-bone skeleton semantics;
- production RSC7 bake gate.

Build kit SHA-256:

`232b582e2a705fe5320d87d8e33916a88d8cb649256d497e327db07b60b8160e`

Source patch SHA-256:

`58c90bedd99d628fbe4814586cfed98223b32087b6c0cfea527de08c3b216796`
