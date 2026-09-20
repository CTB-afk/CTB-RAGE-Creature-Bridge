# v0.7.18-alpha compile hotfix checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## v0.7.17 local build result

The owner's real CodeX build failed before preflight:

```text
Rdr2AnimationDiscoveryProbe.cs(4054,21): error CS7036:
There is no argument given that corresponds to the required parameter 'text'
of TryGetHashLikeUInt(object, out uint, out string)
```

Cause: the new logical MotionSet -> YAD scan called:

```csharp
TryGetHashLikeUInt(dict.NameHash, out internalHash);
```

but the existing helper signature is:

```csharp
TryGetHashLikeUInt(object value, out uint hash, out string text)
```

## v0.7.18 fix

The call is now:

```csharp
TryGetHashLikeUInt(dict.NameHash, out internalHash, out _);
```

This is a **compile-only hotfix**. No changes were made to:

- 50,000-entry YAD scan budget;
- MotionSet DictionaryId interpretation;
- internal `YadFile.Anims.NameHash` matching;
- unique-match authoritative promotion;
- 311-bone RDR-FULL mapping;
- `ReadyForRsc7Bake` gating.

Build kit SHA-256:

`2f8005ed181423305ea1371a1c8f738c68660ff74f2de6d318d4eaef4eec430f`

Source patch SHA-256:

`5c214e8d6b4eb81b5c402f717bad7a117acd71c58d679fdf10ab7b78662fe56c`

No local .NET/CodeX compiler is available in the assistant environment, so this remains source-only until the owner's build runs.
