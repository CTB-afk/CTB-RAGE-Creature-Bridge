# v0.7.22-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.21

The explicit gait fallback chain is now exact:

```text
trot_slow
  -> FallbackId 0x0978B445
  -> exact CLIP_SETS entry 1472
  -> creatures_mammal@deer@normal@trot (0x24F29F3A)
  -> no next fallback
  -> no physical YCD

canter_slow
  -> FallbackId 0xCBC5944A
  -> exact CLIP_SETS entry 30541
  -> creatures_mammal@deer@normal@canter (0xF36640B6)
  -> no next fallback
  -> no physical YCD
```

## v0.7.22 route

Test unresolved authoritative gait DictionaryIds as **internal resource identities** rather than file names/hashes.

Targets are collected from unresolved primary and fallback gait fwClipSets, including:

- `trot_slow 0x78B09332`
- `trot 0x24F29F3A`
- `canter_slow 0x1829EA97`
- `canter 0xF36640B6`
- unresolved normal idle dictionary where present

The new probe:

- semantic-scans the complete `clip_creatures_mammal` YCD family and compares loaded internal `Clips.Name / NameHash / DictionaryHash / Hash`;
- scans the complete streamed YAD set and compares loaded internal `Anims.NameHash / Name`;
- records all exact resource matches;
- promotes/hydrates only a unique target from complete non-truncated scans;
- logs animation names for a uniquely matched YAD;
- persists structured match evidence;
- does not change `ReadyForRsc7Bake`.

Expected diagnostics:

```text
[RDR-ANIM] Authoritative gait dictionary resource probe:
[RDR-ANIM] authoritative-gait-dictionary-target
[RDR-ANIM] authoritative-gait-dictionary-resource-match
[RDR-ANIM] authoritative-gait-dictionary-target-result
[RDR-ANIM] authoritative-gait-dictionary-resource
[RDR-ANIM] authoritative-gait-dictionary-animation
[RDR-ANIM] Authoritative gait dictionary resource result:
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`090883bf2fb29204ecc77a075498d36820db5e308c0e5f4c248b0dd6200c8e86`

Source patch SHA-256:

`cd29f4efdcd40418219fbf223b1feb657f0dbd07da8e878333a832063347cdf8`

Source validation in the assistant environment:

- C# Pygments lexer errors: 0
- delimiter stack balanced
- patch dry-run against pristine v0.7.21 source passed
- ZIP integrity passed
- local .NET/CodeX compiler unavailable, so build verification remains pending.
