# v0.7.35-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD / PREFLIGHT, THEN STORY MODE RUNTIME PROBE**

## Verified input from v0.7.34

```text
anchors=46/46 exact
alternates observed=48/104
exact alternate links=0
unique links=0/104
remaining=104
ReadyForRsc7Bake=NO
```

## v0.7.35 action

The normal CodeX Golden Deer preflight now generates three additional evidence files:

- `.rdr2-runtime-bone-index-input.json`
- `.CTB_RDR2_RuntimeBoneIndexProbe.cs`
- `.RDR2_RUNTIME_BONE_INDEX_PROBE_README.txt`

The generated Story Mode script:
- spawns one `A_C_Deer_01` near the player;
- calls `PED.GET_PED_BONE_INDEX` for all 150 canonical body rotation BoneIds;
- checks 46 known anchors against their expected 311-bone composite indexes;
- queries 104 alternate IDs;
- queries sentinel IDs to identify native not-found return behavior;
- records native indexes, collisions, out-of-range values and a conservative `CompleteCandidate` flag;
- writes `CTB-deer-runtime-bone-index-map.json`;
- deletes the temporary deer afterward.

This checkpoint **does not** consume runtime results into `ReadyForRsc7Bake` and writes no production RSC7 YCD.

Story Mode only. ScriptHook/mods should be removed or disabled before Red Dead Online.

Build ZIP SHA-256: `b56f1abba256ba390d3890065ef8247c13cdc8c22d31c56bc88b0f4ead7a6ee7`
Patch SHA-256: `43a3a39258b895fb2ce3abcc6cb9ce7f40d96dfd9b5fc1af42f43fdd26f24303`

Static validation:
- exactly 6 changed/added files;
- generated directly from full v0.7.34 baseline;
- `git diff --check` passed;
- `git apply --check` passed on pristine v0.7.34;
- applied files matched staged v0.7.35 byte-for-byte;
- C# outer-source lexer errors: 0;
- braces/parentheses balanced;
- ZIP integrity passed;
- local CodeX compile and generated runtime script execution remain pending.