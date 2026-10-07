# V2C Chunked / Page-wise Pre-encryption Transform Analysis

Status: **SOURCE READY / OWNER RUN PENDING**

V2B rejected the tested single-stream built-in recompression models. The best candidate still missed the protected payload by a mean 8.38 KiB and had 0/11 exact matches.

V2C tests the stronger hypothesis that the protector decompresses RSC7 and recompresses independent chunks or logical resource sections before encryption.

Candidate families:

- fixed 4 KiB, 8 KiB, 16 KiB, 32 KiB, 64 KiB, 128 KiB and 256 KiB chunks;
- RSC7 Virtual / Physical section split;
- Deflate, Zlib and Brotli;
- Fastest, Optimal and SmallestSize levels;
- common per-chunk framing/tag overheads: 0, 4, 8, 12, 16, 20, 24, 32 bytes;
- common global tails: 0, 16, 32, 64 bytes.

Per-chunk overhead combinations intentionally include plausible length prefixes and 16-byte AEAD tags.

Run:

`RUN_FXAP_V2C_CHUNKED.cmd`

A single model that matches all 11 payload sizes exactly would be strong structural evidence for the plaintext framing before encryption. Near matches are evidence only and require an independent byte-level discriminator.
