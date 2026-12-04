# EX-Fill Zone — definitive ammo catalog
Based on the supplied game-design table (20 weapons, 12 calibers, 19 removable magazines).
All damage, bypass, economy, weight and stack values are provisional fictional game balance; not real equipment specifications.
Game inventory references: https://escapefromtarkov.fandom.com/wiki/Ammunition and https://escapefromtarkov.fandom.com/wiki/Category:Magazines

- 36 ammo definitions in Items/Definitions/Miscellaneous/Ammo, 19 removable magazine definitions in Miscellaneous/Mags and three hidden internal reservoir definitions (mag_internal_*).
- M2000 retains the custom ".10 mm" label. KS-23, M3 Super and R90 have a provisional 6-unit internal capacity. All new guns spawn with the standard magazine full of FMJ; enemy generation rolls one compatible variant per loaded magazine, reserve magazine and loose stack.
- HP/FMJ/AP are game balance variants. Weights in EnemyLootTable: T1 35/60/5, T2 20/60/20, T3 10/50/40. Marksman uses its own T2 table; Assault uses T2 Military.
- Enemy primary and optional secondary pools are limited to the four archetype groups agreed with the user; reserved exploration weapons excluded. Loot boxes themselves are not implemented here.
- Original test assets retained (no deletion of user icons/prefabs). New assets have empty Icon and World Prefab references. Internal reservoir definitions must not be placed in loot catalogs.
- R swaps to a compatible fuller detachable magazine; drag a chosen magazine from your inventory to the equipped weapon for an explicit swap, even if empty or less full. Old magazine goes to an available inventory slot or the swap fails without loss. For internal reservoirs, R loads one unit; dragging compatible ammo to equipped weapon fills available capacity. No detachable magazine is ejected.
- GroundTestCatalog contains 20 weapons + 36 ammo + 19 removable mags, plus 4 medkits spawned separately by the existing test controller. Large catalog may crowd the test scene.
- Enemy damage multiplier, fire cadence, and armor rules unchanged. Enemies do not refill detachable magazines from loose ammunition yet.
## Unity tests
1. Check compile and enter Prototype_01; verify all new assets appear and references are assigned.
2. Verify same-caliber but wrong-magazine rejection (e.g. independent families in the supplied game table), shared-magazine acceptance, loading all three ammo variants, mixed content persists.
3. Test R and explicit drag swaps between small and large magazines, including full inventory rollback.
4. Verify internal reservoir loads from inventory, cannot be removed, and preserves remaining rounds on drop/loot.
5. Check each archetype pool and variant distribution, compatible reserves, enemy reload/retreat and loot integrity.
6. Confirm the old ammo/armor/inventory/HUD mechanics still work; verify no new gameplay errors.
