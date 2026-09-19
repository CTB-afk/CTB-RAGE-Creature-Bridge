# RedM Creature Lab v0.3.8 — Gameplay ESP Guard Hotfix

Status: SOURCE READY / REAL RUNTIME TEST PENDING

Real v0.3.7 screenshot proved:
- 150/150 Bones resolve correctly;
- full-map overlay isolation works;
- but gameplay ESP is suppressed after menu close because IS_GAMEPLAY_CAM_RENDERING can return false in normal RedM gameplay research states.

v0.3.8 changes the guard:
- pause/frontend => hide;
- gameplayCam false + radar hidden => hide as full-map/frontend;
- otherwise allow gameplay ESP.

ZIP SHA-256:
`d825444847f02695a17862509c07783a49ca83fba00346b02a1c3666ae5c35db`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.8_GAMEPLAY_ESP_GUARD.md`
