# RedM Creature Lab v0.3.7 — Full-map Overlay Guard Hotfix

Status: SOURCE READY / REAL RUNTIME TEST PENDING

Owner screenshot proved v0.3.6 still projected the NUI Skeleton into the full-map camera because IsPauseMenuActive alone did not identify the RedM world-map frontend state.

v0.3.7:
- requires real gameplay-camera rendering before any Skeleton/HUD frame is sent;
- combines pause check with IS_GAMEPLAY_CAM_RENDERING;
- hides NUI ESP on full map/frontend;
- leaves native moving Deer blip alive;
- restores ESP automatically after returning to gameplay.

ZIP SHA-256:
`be317984d65f5b2bc6e279e59df038a63e9f2c9d596636d7ff88d45d9c311f46`

Patch SHA-256:
`5e10927c5ae5c6ef38b8bbbad33758b319dadf22284091ecf5257f1b70a396ca`
