# RSC7 / YDR Validation Oracle

## Purpose

This oracle decides whether a candidate recovered from a protected FXAP sample is a real GTA V YDR resource rather than a false positive.

The oracle is grounded in the repository's pinned/reference GTA V RSC7 implementations.

## Stage 1 — RSC7 header

Require:

- bytes 0..3 = `RSC7` / little-endian `0x37435352`;
- version is plausible for the target resource;
- virtual flags parse;
- physical flags parse.

For the supplied open `prop_cto_bonna.ydr` baseline, CodeX and the observed file agree on resource version `165`.

## Stage 2 — page-size contract

Use the RPF7/RSC7 page-flag logic to compute:

```text
VirtualSize
PhysicalSize
ExpectedDecompressedSize = VirtualSize + PhysicalSize
```

The decompressed resource body must match this size exactly.

For the initial open YDR baseline:

```text
VirtualSize  = 180224
PhysicalSize = 1048576
Total        = 1228800
```

The independently decompressed body also measured exactly `1228800` bytes.

## Stage 3 — compression

The bytes after the 16-byte RSC7 header must follow the resource compression behavior expected by the parser/reference implementation.

Reject candidates that:

- fail decompression;
- decompress to the wrong total page size;
- contain trailing/partial garbage inconsistent with the resource contract.

## Stage 4 — pointer-space validation

RSC7 data pointers must resolve into valid virtual or physical spaces.

CodeX reference behavior:

- virtual base: `0x50000000`;
- physical base: `0x60000000`.

Reject invalid pointer ranges and impossible offsets.

## Stage 5 — YDR root parse

Instantiate the GTA V RSC7 reader and read the root as `Rsc7Drawable`.

Require meaningful structure rather than only a non-null object:

- valid block map;
- valid drawable hierarchy;
- finite bounds/transforms where applicable;
- valid geometry/model references;
- valid shader/material references where present;
- no reader overrun or invalid-position exception.

## Stage 6 — CodeX validation

Primary repository reference anchors:

- `Ref/CodeX-main/CodeX.Games.GTA5/Files/YdrFile.cs`
- `Ref/CodeX-main/CodeX.Games.GTA5/RSC7/Rsc7Data.cs`
- `Ref/CodeX-main/CodeX.Games.GTA5/RPF7/Rpf7File.cs`

A candidate that fails CodeX semantic parsing is not a confirmed break.

## Stage 7 — CodeWalker independent validation

The owner-local CodeWalker research clone is pinned through `Ref/CodeWalker/REFERENCE.md`.

Use CodeWalker as an independent implementation check when available.

Final high-confidence break condition:

```text
RSC7 header PASS
+ decompression/page-size PASS
+ pointer-space PASS
+ Rsc7Drawable parse PASS
+ CodeX PASS
+ CodeWalker PASS
= BREAK_CONFIRMED
```

## Stage 8 — semantic comparison

If the original open asset is available, compare the recovered candidate semantically:

- drawable/model counts;
- mesh/geometry counts;
- vertex/index counts;
- shader/material identities;
- bounds;
- skeleton data when present;
- resource/page sizes.

Byte-for-byte identity is not required if a legitimate protection pipeline normalizes/rebuilds the resource before encryption.
