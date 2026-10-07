# V2B Pre-encryption Transform Analysis

Status: **SOURCE READY / OWNER RUN PENDING**

V2A established 11/11 matched OPEN/FXAP pairs, unique 12-byte nonces, canonical Ed25519-signature scalar shape across all 11 signature-like fields, zero cross-file payload-block reuse, and no bounded simple static relation.

V2B asks a narrower question:

**Does FXAP first transform/recompress the decompressed RSC7 resource before encryption?**

The observed payload sizes are highly linear with OPEN RSC7 sizes, so the analyzer compares each FXAP payload length against deterministic candidate transforms of the matched OPEN resource.

Candidates include:

- original RSC7 whole/body lengths;
- raw DEFLATE at Fastest / Optimal / SmallestSize / NoCompression;
- RSC7-header + recompressed raw DEFLATE;
- zlib;
- gzip;
- Brotli;
- recompression of the already-compressed whole RSC7;
- assumed trailing crypto overheads 0 / 16 / 32 / 64 bytes.

The gate reports exact matches, mean absolute size delta, maximum delta, and the aggregate best candidate across all 11 pairs.

Run:

`RUN_FXAP_V2B_TRANSFORM.cmd`
