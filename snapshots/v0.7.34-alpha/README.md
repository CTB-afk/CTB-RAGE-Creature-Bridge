# v0.7.34-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.33

```text
YFT scanned = 10,024/10,024
skeletons loaded = 8,060
best = 48/150
best alternate = 4/104
perfect = 0
errors = 0
ReadyForRsc7Bake = NO
```

No standalone YFT skeleton owns the canonical 150-entry animation namespace.

## v0.7.34 action

- loads real RDR2 YFT skeletons and gathers exact tag -> bone-name / parent-name evidence for all 150 animation rotation IDs;
- separates 46 direct-tag anchors from 104 alternate IDs;
- calibrates semantic-name evidence against the 46 known anchors;
- maps an alternate ID to a deer seed-only bone only when exact case-insensitive name equality identifies one unique deer bone;
- rejects ambiguous name links and detects collisions where multiple alternate IDs target the same deer bone;
- reports unique bijection links and remaining IDs;
- writes `.rsc8-animation-bone-name-census.json`;
- does not alter `ReadyForRsc7Bake`;
- writes no production RSC7 YCD.

Decisive diagnostics:
```text
[RDR-ANIM] RSC8 animation BoneId name census:
[RDR-ANIM] RSC8 animation BoneId name census result:
[RDR-ANIM] bone-name-link ...
[RDR-ANIM] RSC8 ANIMATION BONE NAME CENSUS REPORT:
```

High-value result:
```text
anchors=46/46 exact
uniqueLinks=104/104
ambiguous=0
collisions=0
remaining=0
```

Build ZIP SHA-256: `4860f8d4e8719509822ad3c5e857cb55f4e57e86bad419971ea302efd2180784`
Patch SHA-256: `bf520a65bd06333131d6815f2352495d543fdbe03e40c04e076e3abb50505569`

Static validation:
- generated directly from full v0.7.33 baseline;
- exactly 6 changed/added files;
- `git diff --check` passed;
- `git apply --check` passed on pristine v0.7.33;
- applied files matched staged v0.7.34 byte-for-byte;
- C# lexer errors: 0;
- braces / parentheses / brackets balanced;
- ZIP integrity passed;
- local CodeX/.NET compile remains pending.