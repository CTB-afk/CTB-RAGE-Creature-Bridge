# v0.6.7-alpha source checkpoint

Status: **pending local CodeX compile + deer preflight validation**.

This checkpoint follows the v0.6.6 real preflight result.

## Why v0.6.7 exists

v0.6.6 successfully:

- ran the real deer preflight;
- preserved the 311-bone / 9,052-vertex RDR-FULL path;
- scanned 160 locomotion YCD candidates;
- loaded 62 YCDs with zero scan errors;
- found genuine deer locomotion-like sources.

But its final animation ranking selected a dog transition because generic skeleton coverage outweighed target-species identity.

Selected v0.6.6 false-positive:

`pack:/mammal_q3@dog@0_1.anim`

This decoded 48/48 finite samples, proving the decoder, but it is not a valid deer locomotion candidate.

## v0.6.7 change

- add explicit target animal matching (`deer/buck/doe` for `A_C_Deer_01`);
- add a strong target-species score bonus;
- prioritize target-species YCDs before generic mammal/dog/badger sources;
- require `TargetAnimalMatch` for the selected locomotion candidate;
- require `TargetAnimalMatch` for `LocomotionCandidateReady`;
- keep non-target animal animations visible diagnostically but prevent them from becoming the deer candidate;
- keep the production RSC7 bake blocked until authoritative locomotion metadata is proven.

## Expected next result

The selected candidate must be deer/buck/doe, not dog/badger.

If a target deer candidate decodes correctly, the next gate is authoritative resolution of:

`MovementClipSet = NbzbDDA_0xBB22CDED`

before writing the first production GTA RSC7 YCD.

Local build kit:

`CTB-CreatureBridge-EngineBuild-v0.6.7-alpha.zip`

SHA-256:

`fc114be824517bfd588ce744421a428cef32e843340adb83e37626bc0de5cf5e`

See `docs/checkpoints/V0.6.6_PREFLIGHT_RESULT.md` for the evidence that triggered this checkpoint.
