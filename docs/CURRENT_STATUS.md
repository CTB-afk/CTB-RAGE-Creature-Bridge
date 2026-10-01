# CTB RAGE Creature Bridge — Current Status

Last updated: 2026-10-01

## Status at a glance

| Area | State |
|---|---|
| Creature discovery / MetaPed assembly | **PASS for Golden Deer** |
| Geometry / RDR-FULL skeleton | **PASS** |
| GTA YDR serialization | **PASS / opens in CodeWalker** |
| Authoritative deer locomotion source | **PASS** |
| RSC8 animation decoding | **PASS** |
| Exact Pose Matcher sample -> animation bridge | **PASS** |
| Direct-tag PointCloud calibration | **PASS / reconfirmed in v0.7.53** |
| v0.7.53 alternate-motion census | **PASS / evidence produced** |
| 104 alternate BoneId mapping | **BLOCKED / unresolved** |
| Complete authoritative RSC7 track map | **NO** |
| Production RSC7 YCD bake | **BLOCKED intentionally** |
| Next research target | **v0.7.54 raw quaternion / quantization discriminator** |

## Latest owner-verified checkpoint — v0.7.53

Owner-verified HEAD:

`3b947115a1c757865bdb2c6fb94612e3a822a2df`

Execution:

```text
PRE_BUILD_DELTA_GATE=PASS
RECONSTRUCTION=PASS
BUILD=PASS
GOLDEN_DEER=PASS
EXPECTED_ARTIFACT=PASS
AUTOPILOT=SUCCESS
```

Direct calibration remained valid:

```text
samples=22
successful=19
clipSets=12
orderWins=19/19
similarityPass=16/19
movingBeatsBind=15/19
directGate=YES
```

Alternate-motion census:

```text
observations=1721
directObserved=45
directMoving=41
alternateObserved=104/104
alternateMoving=13
multiClipMoving=13
positionMoving=0
```

Moving alternate IDs:

```text
0x4A20 0x5D7A 0x5D7C 0x5DA0 0x5DAC
0x5DD1 0x5DD9 0x5DDE 0x5DEE 0x5DEF
0x5DF2 0x5DFF 0x5E00
```

Signal shape:

- 91/104 have zero decoded rotation range.
- 11 moving IDs peak at ~0.03956°.
- 2 moving IDs peak at ~0.05595°.
- the same 13 move together in 8 contexts / 6 ClipSets.
- no alternate crosses the frozen position-motion threshold.

Interpretation: weak synchronized signal, consistent with quantization/compression or decoder-floor behavior, but not yet proven.

## Production blocker

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

The deterministic bake-input manifest remains valid:

```text
canonicalMappings=5/5
animationRefs=10/10
uniqueAnimations=7
trackMapAuthoritative=NO
readyForProductionBake=NO
```

## Next research target

v0.7.54 must inspect raw encoded quaternion state behind the 13 tiny synchronized signals before any mapping experiment.

Detailed latest evidence:

`docs/checkpoints/V0.7.53_GOLDEN_DEER_RESULT.md`
