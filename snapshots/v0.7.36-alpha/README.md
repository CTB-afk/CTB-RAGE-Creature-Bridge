# v0.7.36-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.35 runtime

```text
GET_PED_BONE_INDEX anchors = 46/46 exact
alternates resolved        = 0/104
sentinels                  = -1
all alternates             = -1
```

Direct CPed bone-tag lookup is therefore rejected for the alternate namespace.

## v0.7.36 action

- selects the canonical 271-track body animation;
- isolates `TypeId=0 / TrackId=0` position-like rows;
- evaluates each at frame 0 / midpoint / final frame;
- records channel types and XYZ staticity;
- calibrates raw animation XYZ against known seed-bone `BoneIR.Position` anchors;
- if and only if anchor calibration passes, scores static alternate rows against the 104 seed-only deer bones;
- reports nearest/second-nearest distances, collisions, residual alternate IDs and residual seed bones;
- writes `.rsc8-animation-position-signature-probe.json`;
- does not consume any candidate mapping into the production track map;
- does not alter `ReadyForRsc7Bake`;
- writes no production RSC7 YCD.

Expected diagnostic:
```text
[RDR-ANIM] RSC8 animation position signature probe:
[RDR-ANIM] RSC8 ANIMATION POSITION SIGNATURE REPORT:
```

Build ZIP SHA-256: `83b286bf68a890775834cc0f5845bdb6e3d430fca6aca9c3a619103a855daf55`
Patch SHA-256: `2d70956e8c41e24665cebe09307ad39cbe5111868d03efe233cbe616e0d0a3f6`

Static validation:
- exactly 6 changed/added files;
- generated directly from full v0.7.35 baseline;
- `git diff --check` passed;
- `git apply --check` passed on pristine v0.7.35;
- applied files matched staged v0.7.36 byte-for-byte;
- C# delimiter/lexer checks passed;
- ZIP integrity passed;
- local CodeX/.NET compile remains pending.