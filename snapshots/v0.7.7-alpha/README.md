# CTB Creature Bridge v0.7.7-alpha

Status: **SOURCE CHECKPOINT — pending local CodeX compile + Golden Deer preflight**

## Why this checkpoint exists

The real v0.7.6 run proved that second-order TASK_LOCO gait/state hashes are not the missing authoritative resource edge. It derived 30 second-order keys, but none matched MOTION_SETS; the only two CLIP_SETS semantic hits were the generic literal `walk` hash inside unrelated human wander clip sets.

## v0.7.7 focus — Motion Network Resolver Probe

Use the exact DEER motion-task network identifiers instead of generic gait hashes:

```text
QuadIdleNetworkName = DeerIdles
SwimmingNetworkName = MotionSwimming_Mammal
DivingNetworkName = MotionSwimming_Mammal
onFoot.Type = DEER_ON_FOOT
```

v0.7.7:

- computes exact Jenk hashes for those identifiers;
- scans all enabled DataFileMgr type names and paths for network/loco/graph/state/blend/move families;
- records direct file/path/name/hash hits;
- DataBag-decodes a bounded set of relevant files and searches semantic values for exact network strings/hashes;
- records field paths plus bounded semantic context for exact hits;
- persists `SignalScalars` and bounded `SemanticScalars` for ranked MOTION_SETS profiles so the two `creature` entries can be interpreted;
- leaves every network result diagnostic-only.

## Safety gate

`ReadyForRsc7Bake` is unchanged. No network hit can open the production bake gate in this checkpoint. A later checkpoint must first prove the network schema and a deterministic network -> clip set/YCD relationship.

## Expected diagnostics

```text
[RDR-ANIM] Motion network probe:
[RDR-ANIM] movement-network-token
[RDR-ANIM] movement-network-type
[RDR-ANIM] movement-network-direct
[RDR-ANIM] movement-network-hit
[RDR-ANIM] Motion network result:
[RDR-ANIM] movement-xref-motion-profile-detail
[RDR-ANIM] Summary:
```

## Build artifacts

Build kit SHA-256:

`dd811ddc61fd7aa654e340b522c2cbf0528b163f699a01e55735c69cf60b60a9`

Source patch SHA-256:

`522ed7b432a2e06f1b765ac285518bb3746e046fc18893d1d51fac37cc580080`

Source was statically reviewed for balanced braces and local helper scope. This environment does not contain `dotnet`, so no claim of CodeX compile success is made before the owner's local build.