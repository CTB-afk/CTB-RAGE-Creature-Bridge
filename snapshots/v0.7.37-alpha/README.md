# v0.7.37-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.36

```text
Type0/Track0 rows      = 113
strict anchors         = 5/8 at 1 mm
alternate rows         = 103/104
static alternate rows  = 103
independent links      = 0
ReadyForRsc7Bake       = NO
```

Row-level evidence shows the root is a root-motion track and the seven non-root anchors fit seed local positions within ~2.115 mm.

## v0.7.37 action

- preserves the v0.7.36 position-signature output;
- excludes BoneId 0/root-motion from position calibration;
- requires all seven non-root anchors to pass a 2.5 mm diagnostic tolerance;
- builds the full 103 x 104 Euclidean position cost matrix;
- solves the rectangular one-to-one minimum-cost assignment with a Hungarian solver;
- reports assignment total/mean/median/max residuals;
- reports how many assignments are also each row's nearest seed bone;
- reports near-equivalent geometric ambiguity within 0.1 mm of each row's best candidate;
- reports counts within 2.5 mm / 5 mm / 10 mm;
- reports the one alternate without a static position row and unmatched seed bone(s);
- writes `.rsc8-animation-global-position-assignment-probe.json`;
- does not alter `ReadyForRsc7Bake`;
- writes no production RSC7 YCD.

Build ZIP SHA-256: `379fa8954fb290abd1be0ca7396b3f072941fd8c83c2047d36d147e736677767`
Patch SHA-256: `0bc24d856a8c12f194041a00147acaa7d2a67be5581e526f1d72d5f2ae60f5af`

Static validation:
- exactly 6 changed/added files;
- generated directly from full v0.7.36 baseline;
- no accidental BOM/encoding changes;
- `git diff --check` passed;
- `git apply --check` passed on pristine v0.7.36;
- applied files matched staged v0.7.37 byte-for-byte;
- C# delimiter/lexer checks passed;
- ZIP integrity passed;
- production bake gate expression is unchanged;
- local CodeX/.NET compile remains pending.