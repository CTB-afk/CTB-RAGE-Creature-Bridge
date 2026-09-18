# v0.7.27-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Why this checkpoint exists

v0.7.26 failed to compile before preflight with two `CS0103` errors because `WriteAuthoritativeGaitRsc7BakeManifest` referenced `AnimLeaf`, which was local to `ProbeAuthoritativeGaitMegaContainer`.

## v0.7.27 fix

- adds class-level `NormalizeAnimationLeaf(string)`;
- routes only the manifest writer's two animation-leaf comparisons through it;
- preserves the verified v0.7.25 authoritative gait proof logic unchanged;
- preserves the v0.7.26 bake-gate and manifest behavior unchanged;
- no geometry, skeleton, skin-weight, material, physics or behavior changes.

## Validation in assistant environment

- patch generated directly from the full v0.7.26 kit;
- `git apply --check` passed on a pristine v0.7.26 copy;
- patch applied successfully;
- patched source matched the staged v0.7.27 source;
- manifest writer no longer references the out-of-scope local `AnimLeaf`;
- C# delimiter counts for braces/parentheses remained balanced;
- final ZIP integrity test passed;
- local CodeX compile is still pending.

Build kit SHA-256:
`a468b6bf79a739586fe7c5e34850174a3f4615b36355fabfc0ed2429dd8d104b`

Source patch SHA-256:
`543b5fa8e37a0c0bd522276894f99f4bddb1f92350c366c847d25dfb5761ff23`