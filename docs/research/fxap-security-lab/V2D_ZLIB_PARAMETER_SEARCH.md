# V2D zlib/Deflate Parameter Search

Status: **SOURCE READY / OWNER RUN PENDING**

V2C rejected the bounded built-in chunk models as an exact corpus explanation, but its best family was much closer than V2B:

- fixed 8 KiB chunks;
- Deflate;
- SmallestSize;
- 0 per-chunk overhead;
- 64-byte global tail;
- mean absolute delta about 1037 bytes;
- 0/11 exact matches.

Several individual files were within only a few bytes or a few hundred bytes of independently compressed chunk candidates.

V2D tests whether this gap comes from compressor parameters hidden behind .NET's coarse `CompressionLevel` API.

The analyzer uses Python's standard-library zlib only; no third-party package is required.

It searches:

- Deflate levels 1 through 9;
- raw Deflate, zlib wrapper, and gzip wrapper;
- zlib strategies: default, filtered, Huffman-only, RLE, fixed;
- coarse chunk sizes around the 8 KiB signal and larger controls;
- refined chunk sizes around the best coarse profiles;
- memLevel 1 through 9 in the refinement phase.

For every profile, V2D fits one corpus-wide constant framing term and measures the remaining per-file residuals. A constant term is intentional: it separates compressor behavior from fixed framing/tag/table overhead.

Run:

`RUN_FXAP_V2D_ZLIB_SEARCH.cmd`

Classification:

- `EXACT_ZLIB_PROFILE_FOUND`: all 11 residuals are exactly zero after one fitted constant;
- `STRONG_ZLIB_PROFILE`: MAD <= 64 and max residual <= 256;
- `ZLIB_PROFILE_SIGNAL`: MAD <= 512 and max residual <= 2048;
- `NO_EXACT_ZLIB_PROFILE`: bounded search did not get that close.
