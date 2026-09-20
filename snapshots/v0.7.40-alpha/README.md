# v0.7.40-alpha

Status: **SOURCE READY / LOCAL BUILD + PREFLIGHT PENDING**

Real v0.7.39 proved `Rsc8AnimTrack.EvaluateQuaternion(int)` does not exist and the temporal probe failed closed.

v0.7.40 switches to channel-aware RSC8 decoding:
- StaticQuaternion -> already-unit EvaluateVector payload;
- CachedQuaternion1 -> XYZ + omitted W reconstructed as positive hemisphere sqrt(1-x²-y²-z²);
- unsupported non-unit channel forms fail closed.

The +W hypothesis must pass the 46 known-anchor temporal calibration before any of the 104 alternate IDs can be trusted.

ZIP SHA-256:
`822b9d58064e9cd0814108f51dc8888683c7548c083571c46a8d56fb3cb0b942`

Patch SHA-256:
`73ac67a521f93e6e8576dd7af1cb6db1cf1125b96046261e2bc83085557fa7fc`
