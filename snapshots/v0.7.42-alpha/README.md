# v0.7.42-alpha

Status: **SOURCE READY / LOCAL BUILD + GOLDEN DEER PREFLIGHT PENDING**

v0.7.41 successfully decoded all 120,138 quaternion samples and proved a key structural fact: all 104 alternate full-body rotation tracks are static.

v0.7.42 therefore stops trying to identify those IDs by temporal motion and tests the independent static bind-pose rotation evidence instead.

New probe:
`*.rsc8-animation-static-rotation-bind-probe.json`

It calibrates direct vs inverse seed local-rest quaternion convention on known static anchors, ranks those anchors against all 150 bones, and emits a diagnostic 104x104 rotation-only assignment for the alternates.

No mapping is promoted.
Production RSC7 bake remains blocked.

ZIP SHA-256:
`881b4c70deb31e45644022cd3df351e4b9a96b8a79e5f824cf6d407d3894c5d8`

Patch SHA-256:
`c06eb572c48d0ed8d0cfbdd8681a8c8a0ec0bb084581ca972d95c366e7e40b67`
