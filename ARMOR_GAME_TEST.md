# Armor gameplay verification

This is an abstract game balancing rule, not a simulation of physical armor or ammunition. Existing armor protection and maximum condition values are unchanged.

- Equipped armor and helmet contribute to one global protection value, capped by EquipmentLoadout.
- Ammo Penetration is a normalized gameplay bypass fraction. All four current ammo families intentionally use the same placeholder value (0.2).
- Each equipped armor piece that contributes to protection loses Condition Loss Per Hit points on a projectile impact that is mitigated; no wear if protection is zero or fully bypassed.
- Protection decreases with condition and reaches zero at zero durability. Broken items remain in inventory.
- No changes to non-projectile damage, health pools, damage multipliers, death handling or inventory transfers.
- Durability percentages are visible in equipment slots and inventory grids.

## Play Mode checklist
1. Compare incoming projectile damage with no armor, a fresh T1 set, then T2/T3 under identical conditions. Stronger game protection should lower damage.
2. Observe helmet and armor condition decrease on hit and update in inventory.
3. Test at zero durability: the item remains equipped but provides no protection.
4. In a temporary test, compare Ammo Penetration values 0 and 1 using the same ammo definition (restore 0.2 afterward).
5. Confirm enemy armor affects projectile damage and damaged gear retains its condition after death, looting, dropping, and equipping.
6. Check player and enemy ammunition/recarga, death and loot still work. Verify no new gameplay errors.
7. Confirm non-projectile damage remains unchanged.

Prototype_01 uses a CharacterInventory on a separate test object; the existing InventoryVisualTestController now binds it explicitly to PlayerHealth as well as PlayerShooter.
