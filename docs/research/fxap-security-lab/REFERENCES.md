# Reference Anchors

## CodeX GTA V

Primary anchors inside this repository:

- `Ref/CodeX-main/CodeX.Games.GTA5/Files/YdrFile.cs`
- `Ref/CodeX-main/CodeX.Games.GTA5/RSC7/Rsc7Data.cs`
- `Ref/CodeX-main/CodeX.Games.GTA5/RSC7/Rsc7Drawable.cs`
- `Ref/CodeX-main/CodeX.Games.GTA5/RPF7/Rpf7File.cs`
- `Ref/CodeX-main/CodeX.Games.GTA5/RPF7/Rpf7Crypto.cs`

Important distinction:

`Rpf7Crypto.cs` documents GTA V RPF7 AES/NG behavior. It must **not** be assumed to be the FXAP protection algorithm.

## CodeWalker

Repository reference:

- `Ref/CodeWalker/REFERENCE.md`

Pinned research commit recorded there:

`485d56bec00262ed7fa472261cce7bbc6202b96e`

The full owner-local clone is expected under:

`Ref/_sources/CodeWalker`

Relevant upstream areas named by the repository reference include:

- `ResourceFile.cs`
- `ResourceData.cs`
- `ResourceBuilder.cs`
- `Drawable.cs`

## Sollumz GTA5

Repository reference mirror:

`Ref/Sollumz_GTA5/`

Use Sollumz mainly for independent drawable/material/asset semantic cross-checking; do not treat Blender/editor metadata as cryptographic truth.

## Reference policy

These are research references. Their existence does not automatically promote them into the active verified dependency baseline.
