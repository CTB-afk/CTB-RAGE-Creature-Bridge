# v0.7.41-alpha

Status: **SOURCE READY / LOCAL BUILD + GOLDEN DEER PREFLIGHT PENDING**

Real v0.7.40 reached CachedQuaternion1 but stopped safely on a tiny quantization boundary overshoot:
`XYZ norm^2=1.0002022681576432`.

v0.7.41:
- permits only CachedQuaternion1 norm^2 overshoot <= 0.001;
- projects such samples to the unit boundary;
- counts clamp events;
- reports maximum observed XYZ norm^2;
- fails closed above the tolerance;
- emits temporal fingerprint format v4;
- keeps +W as a hypothesis;
- keeps the 46 anchors as the calibration gate;
- promotes no alternate IDs;
- keeps production bake blocked.

ZIP SHA-256:
`a333a399ae1ebb6b481e550199f450fa80fe87cc47e58ea098316ff35645bd03`

Patch SHA-256:
`22fb45c97a31a61b938e0f8f36edf6c5ae666bd563933d136f5d4c43a1b4348c`
