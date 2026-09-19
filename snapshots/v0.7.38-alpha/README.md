# v0.7.38-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

v0.7.38 moves from ambiguous static BoneId evidence to source-side temporal motion fingerprints.

It exports the seven authoritative canonical Deer animations and, for every TypeId=1/TrackId=1 rotation row:

- normalized sign-continuous quaternion samples;
- raw quaternion norm diagnostics;
- angular-motion fingerprints;
- +Y swing-direction fingerprints for RedM-derived-swing calibration;
- phase-invariant spectra;
- paired static position evidence when available;
- exact direct-anchor identity when known.

No alternate mapping is promoted and the production RSC7 bake gate is unchanged.

Build ZIP SHA-256:
`02867910f6d5ea80c6ff37e172ab55dc3ad572544aace493f2f4ff7f09cfa2cc`

Patch SHA-256:
`bbdd7d02eb67764eee156c7fd672d1d09127bc63b3363f3958688eebdd6f7b5b`

Detailed checkpoint:
`docs/checkpoints/V0.7.38_SOURCE_CHECKPOINT.md`
