# RedM Lab v0.3.5 — Skeleton + Map ESP / Full Research Arsenal

Date: 2026-09-19

Status: **SOURCE READY / REAL RUNTIME TEST PENDING**

## Why this checkpoint exists

The owner requested a stronger private-lab research view for the selected Deer target:

- moving target marker on the RedM map/radar;
- a real bone skeleton ESP instead of only a vertical marker;
- skeleton visibility through world occluders for research;
- a larger black ESP information panel;
- a much broader RDR2/RedM weapon catalog than the v0.3.3 23-item set.

This remains a **private CTB Vanilla RedM research utility**. Ambient Native Deer remains observer-only; ESP does not inject tasks or behavior into the selected Deer.

## ESP changes

v0.3.5 adds:

- RDR entity blip attached to the selected non-player target;
- animal blip sprite;
- automatic 150-bone resolution for the current ESP target;
- screen-space skeleton built from the existing seed-bone parent graph;
- core skeleton lines emphasized separately from helper/secondary bones;
- NUI canvas rendering, so world LOS is not used to decide whether skeleton lines are drawn;
- large black HUD showing target/profile, distance, LOS, resolved bones, map state and XYZ;
- ESP layer remains visible after the Insert menu is closed;
- target scanner radius raised from 120 m to 500 m.

Important runtime limitation: ESP can only update while the native Deer entity is still streamed to the client. Increasing scan/ESP range does not bypass RedM entity streaming.

## Research arsenal changes

The old 23-name list is replaced by a catalog of **123 distinct named weapon / held-item hashes** covering melee, story variants, revolvers, pistols, repeaters, rifles/snipers, shotguns, bows, throwables, lassos and utility items.

Runtime behavior:

- each hash is checked with `IsWeaponValid` when available;
- unsupported build-specific hashes are skipped;
- RedM `GiveWeaponToPed_2` is preferred;
- 42 ammo-type hashes are refilled after the grant pass;
- the log reports catalog / valid / granted / verified / invalid / failed counts.

## UI changes

- main menu widened and made substantially darker;
- Research ESP button renamed to **Skeleton + Map ESP**;
- arsenal button renamed to **Give Full Research Arsenal**;
- live weapon catalog count added;
- dedicated large black ESP HUD added outside the menu layer.

## Static validation performed

- JavaScript passed `node --check`;
- deer profile JSON parsed successfully;
- weapon catalog contains 123 unique entries;
- ammo catalog contains 42 unique entries;
- v0.3.4 `createPedRdr` scope hotfix remains preserved;
- `resolveBones` was forward-declared before the new ESP frame builder to avoid repeating the v0.3.3 Lua scope regression.

ZIP SHA-256:

`cfe0c1d97db4a7acc1de697df0382824b60b25e047de7658c807241cb04d476c`

Local exact patch SHA-256:

`a8a327397f8a1ac84c21aad1821a4e055bf12cd59a9f1643746408cc2627de0e`

## Required runtime acceptance test

1. Restart `ctb_creature_probe`.
2. Confirm console reports **v0.3.5**.
3. Select an Ambient Native Deer.
4. Enable **Skeleton + Map ESP**.
5. Close the menu with Insert.
6. Verify black ESP HUD, moving map/radar blip, skeleton tracking, behind-wall rendering while streamed, and live distance/XYZ/LOS.
7. Walk farther away and record where RedM stops streaming the entity.
8. Click **Give Full Research Arsenal** as a Human and send back the arsenal log line.
9. Retest Research Horse from v0.3.4.

Do not mark v0.3.5 verified until this real RedM test passes.


## Real runtime boot verification

Owner restarted the resource and provided the following live RedM log:

```text
Stopping resource ctb_creature_probe
Creating script environments for ctb_creature_probe
[CTB-LAB] server loaded v0.3.5 | 3-file capture + finalize ACK
Started resource ctb_creature_probe

[CTB-LAB] Profile loaded: A_C_Deer_01 | bones=150 | alternates=104
[CTB-LAB] CTB RedM Creature Lab v0.3.5 ready. Press Insert to open the menu.
```

Result:
- server resource load: PASS;
- client script environment creation: PASS;
- v0.3.5 server/client version alignment: PASS;
- Deer profile load: PASS;
- 150 seed bones + 104 alternates loaded: PASS;
- no startup Lua error observed.

Feature-level runtime validation for Skeleton + Map ESP, Full Research Arsenal and Research Horse remains pending.
