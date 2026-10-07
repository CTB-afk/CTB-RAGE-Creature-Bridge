# V2E Crypto Envelope / Model Discriminator

Status: **SOURCE READY / OWNER RUN PENDING**

V2D found a zlib-family size correlation, but size correlation alone is not sufficient to identify the plaintext transform.

QA discrimination on the V2D corpus compares:

- simple OPEN-size linear prediction;
- the best zlib-base linear prediction;
- the best zlib-base fixed-slope/constant-framing prediction;
- leave-one-out prediction error for each.

A zlib profile is only treated as discriminative if it materially outperforms the simple OPEN-size baseline.

V2E also strengthens the 64-byte signature-field test:

- R must be a canonical/decompressible Ed25519 compressed Edwards point encoding;
- S must be less than the Ed25519 subgroup order.

Passing both across the whole corpus is substantially stronger structural evidence than the previous S-only check, but it is still not cryptographic signature verification because the public key is unknown.

The 12-byte field is analyzed as a 96-bit nonce candidate. Unique nonces plus high-entropy payload plus Ed25519-shaped signatures supports a signed encrypted-envelope hypothesis, not a recovered cipher/key.

Run:

`RUN_FXAP_V2E_ENVELOPE.cmd`
