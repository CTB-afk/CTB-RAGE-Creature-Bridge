# CTB FXAP / FiveM Asset Protection Security Lab

Status: **SIDE RESEARCH / ISOLATED FROM CREATURE-BRIDGE CHECKPOINTS**

Created: 2026-10-07

## Purpose

This lab exists to evaluate CTB-owned FiveM asset-protection packages using authorized black-box, known-plaintext, mutation, and format-validation tests.

The lab is intentionally separate from the Creature Bridge production checkpoint flow.

Primary goals:

1. characterize the protected container/framing;
2. distinguish packaging from real confidentiality;
3. test integrity and fail-closed behavior;
4. test nonce/IV hygiene and cross-file binding;
5. validate any recovered candidate as a real GTA V RSC7 resource;
6. use CodeX and CodeWalker as independent RSC7/YDR validation oracles;
7. convert findings into concrete hardening work.

## Current baseline

The initial authorized sample set established:

- the outer 7z layer is packaging, not a security boundary;
- protected files begin with `FXAP`;
- the tested protected samples expose filenames/resource metadata outside the protected payload;
- the inferred framing contains a stable 64-byte signature-like field followed by a 12-byte nonce/IV-like field;
- all tested 12-byte nonce candidates were unique;
- the 64-byte field is strongly compatible with an Ed25519-style signature shape;
- one exact open/protected YDR pair did not yield a reusable XOR mask, keystream, static key, or direct in-place plaintext relationship;
- the open YDR is a valid `RSC7` resource and its decompressed size matches the RSC7 virtual+physical page sizes exactly.

Current static classification:

`CONTAINER/METADATA EXPOSED — PROTECTED YDR PLAINTEXT NOT RECOVERED`

## Lab layout

- [SCOPE.md](SCOPE.md) — authorization, boundaries, and fail-safe rules.
- [ARCHITECTURE.md](ARCHITECTURE.md) — lab pipeline and component boundaries.
- [TEST_MATRIX.md](TEST_MATRIX.md) — mutation and known-plaintext tests.
- [RSC7_ORACLE.md](RSC7_ORACLE.md) — exact acceptance contract for recovered YDR candidates.
- [RESULTS.md](RESULTS.md) — live findings for this side-research track.
- [LAB_LOG.md](LAB_LOG.md) — chronological research log.
- [REFERENCES.md](REFERENCES.md) — CodeX/CodeWalker/Sollumz reference anchors.

Evidence belonging to this lab is stored under:

`evidence/fxap-security-lab/`

Tooling belongs under:

`tools/CTB-FXAP-Lab/`

## Separation from the main scientific program

This lab does **not** alter:

- v0.7.55 owner-verified results;
- v0.7.56A gates;
- the 104 alternate BoneId blocker;
- `Rsc7TrackMapAuthoritative`;
- `ReadyForRsc7Bake`;
- production RSC7 bake status.

Any future integration into Creature Bridge must go through the normal checkpoint and reproducibility rules.
