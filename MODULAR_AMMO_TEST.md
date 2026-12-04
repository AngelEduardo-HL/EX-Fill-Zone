# Modular ammunition – first integration pass

Four fictional compatibility families share test definitions by weapon gameplay class. These are not final weapon-specific configurations.

- Each newly created configured weapon starts with a partially filled independent magazine.
- Ground catalog adds four ammunition stacks and four empty magazines. Collect them into player grids.
- Drag a compatible ammo stack onto a magazine in player inventory to fill it.
- Right-click a magazine in a player grid to unload into an existing stack or a free cell in the same grid.
- Right-click an equipped player weapon to eject its magazine into a free inventory cell. If there is no space, it stays in the weapon.
- Press R with inventory closed to exchange the selected weapon magazine for a compatible, fuller one in rig, pockets or backpack. The old magazine occupies the spare's original position.
- HUD shows the active magazine count and capacity. Configured weapons do not bypass ammo even if UnlimitedTestAmmo is enabled.
- Existing non-inventory weapons retain legacy ammo behavior. Enemy firing and legacy ammo pickups have not been migrated.
- Penetration is a reserved balance property; armor interaction is not implemented here.
- Temporary physical cube fallback for new definitions until real meshes/icons are assigned.

## Unity verification
Open Prototype_01; check compile errors first. Confirm the original 20 weapons and four medical items plus eight new test objects. Pick up ammunition and a compatible magazine, fill it, unload and refill, equip a matching weapon, fire until empty, reload, switch weapons, drop and recover a weapon/magazine. Verify wrong-family loading fails, full magazine rejects further ammo, unload with no room does not lose rounds, and repeated reload and ground transfers do not duplicate items. Verify HUD changes when switching magazines with equal counts but different capacities.
