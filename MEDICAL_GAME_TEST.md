# Medical quick-access prototype
- Hold 4, point toward an occupied cardinal slot, release 4. The first medical stacks/items in the currently equipped rig (sorted row then column) are accessible. No rig: 0; T1: 1; T2: 3; T3: 4. Pockets/backpack are excluded. A stack counts as one slot.
- Selected medical item replaces the visible weapon at WeaponSocket. The model is a visual-only copy, no colliders or scripts. Existing EquippedPrefab overrides WorldPrefab, otherwise visual is scaled to ~0.35 world units. CMS and SMS use provisional medical-box models.
- Hold left mouse to apply; release early cancels progress without consumption. At full health no consumption. On completion consume one unit, restore selected weapon; 1/2, Escape, opening inventory or loss of rig access cancel selection and application. Combat blocked while wheel open or item selected; release mouse before next shot.
- Healing follows current global health model. Regeneration begins only after application, may overlap with other regeneration effects, is capped at max health and does not revive. Instant surgical effects are fictional game stats.
- AFAK 25 HP over 40s, application 3s; Salewa 40 HP over 40s, application 4s; CAR 60 HP over 45s, application 5s; CMS 65 HP instant, application 14s; SMS 90 HP instant, application 16s; Army Bandage 8–15 HP over 10s, application 2s, max stack 5. All adjustable on ItemDefinition.
- Drag matching medical stacks into a player inventory stack to combine, respecting capacity and keeping leftovers at source. New ground catalog includes all six medical definitions.
- Wheel is runtime IMGUI prototype, no scene/prefab edits. Existing HUD weapon counts and inventory remain intact.
## Tests
1. Inspect console; open Prototype_01. Damage player in normal combat, then move medical items to rig and hold 4. Confirm directional highlight, release to equip, cancel by center or switch 1/2.
2. Verify rig limits and inventory-only filtering. Test no rig, tiers 1/2/3, more than four medical items, and moving selected item out of rig.
3. Hold LMB, release before complete, check no loss or healing; hold to finish, check one unit removed, weapon restored, no shot during or immediately after use.
4. Check gradual vs instant effects, health cap, full health protection, bandage random amount and stack decrements.
5. Merge two bandage stacks with capacity/overflow, including from Ground; verify no dupes.
6. Open inventory while applying, check cancellation and cursor/crosshair restoration. Verify existing combat, ammo, armor and loot functions.
