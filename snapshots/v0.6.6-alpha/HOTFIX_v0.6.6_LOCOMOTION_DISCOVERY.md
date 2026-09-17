# v0.6.6 — Locomotion Discovery

- Continues from the successful v0.6.5 CS1628 hotfix.
- Treats `CPedModelInfo.ClipDictionaryName` as a base/reference source, not proof of general locomotion.
- Adds bounded multi-YCD locomotion discovery across creature/mammal dictionaries.
- Ranks YCDs using path + decoded clip content, with deer aliases (`deer`, `buck`, `doe`).
- Strongly rejects synchronized interactions such as cougar/prey/eat, pickup, carry, carcass and skinning.
- Animation ranking now uses dictionary/source context and skeleton coverage.
- Root-only helper tracks no longer outrank full creature motion.
- Captures additional CPedModelInfo animation/motion/loco metadata through reflection for the next exact-reference pass.
- Separates `decoderReady`, `locomotionCandidateReady` and `readyForRsc7Bake` gates.
- No changes to the proven 311-bone RDR-FULL geometry path.
- Default owner CodeX path remains `F:\Project_and_myfile\app\CodeX-main`.

Status: **source checkpoint pending local compile/preflight validation**.
