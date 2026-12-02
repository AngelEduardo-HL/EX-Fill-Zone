using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    public static class MagazineTransactions
    {
        public static bool TryLoad(InventoryGrid source, ItemInstance ammo, InventoryGrid destination, ItemInstance magazine)
        {
            if (source == null || destination == null || ammo?.Definition == null || magazine?.Definition == null ||
                !ammo.IsOwnedBy(source) || !magazine.IsOwnedBy(destination) ||
                !source.Contains(ammo) || !destination.Contains(magazine) ||
                !magazine.Definition.AcceptsAmmo(ammo.Definition)) return false;
            int count = Mathf.Min(ammo.Quantity, magazine.Definition.MagazineCapacity - magazine.RoundCount);
            if (count <= 0) return false;
            if (count == ammo.Quantity && !source.TryRemove(ammo)) return false;
            int added = magazine.AddRounds(ammo.Definition, count);
            ammo.RemoveQuantity(added);
            return added > 0;
        }

        public static bool TryUnload(InventoryGrid grid, ItemInstance magazine)
        {
            if (grid == null || magazine?.NextRound == null || !magazine.IsOwnedBy(grid) || !grid.Contains(magazine)) return false;
            ItemDefinition ammo = magazine.NextRound;
            int count = Mathf.Min(ammo.MaxStack, magazine.CountTopRounds(ammo));
            if (count <= 0) return false;
            foreach (InventoryPlacement placement in grid.Placements)
            {
                ItemInstance stack = placement.Item;
                if (stack.Definition != ammo || stack.Quantity >= ammo.MaxStack) continue;
                int added = stack.AddQuantity(count);
                for (int i = 0; i < added; i++) magazine.ConsumeRound();
                return added > 0;
            }
            ItemInstance newStack = new ItemInstance(ammo, count);
            if (!grid.TryAutoPlace(newStack)) return false;
            for (int i = 0; i < count; i++) magazine.ConsumeRound();
            return true;
        }

        public static bool TryEject(CharacterInventory character, ItemInstance weapon)
        {
            if (character == null || weapon?.Magazine == null || weapon.Definition.HasInternalMagazine ||
                (!ReferenceEquals(character.Equipment.GetItem(EquipmentSlotType.PrimaryWeapon), weapon) &&
                 !ReferenceEquals(character.Equipment.GetItem(EquipmentSlotType.SecondaryWeapon), weapon))) return false;

            ItemInstance magazine = weapon.RemoveMagazine();
            if (magazine == null) return false;
            InventoryGrid[] grids = { character.RigInventory, character.Pockets, character.BackpackInventory };
            foreach (InventoryGrid grid in grids)
                if (grid != null && grid.TryAutoPlace(magazine)) return true;

            weapon.TryInsertMagazine(magazine);
            return false;
        }

        private static bool IsEquipped(CharacterInventory character, ItemInstance weapon)
        {
            return character != null && weapon?.Definition != null &&
                (ReferenceEquals(character.Equipment.GetItem(EquipmentSlotType.PrimaryWeapon), weapon) ||
                 ReferenceEquals(character.Equipment.GetItem(EquipmentSlotType.SecondaryWeapon), weapon));
        }

        private static InventoryGrid[] PlayerGrids(CharacterInventory character) =>
            new[] { character.RigInventory, character.Pockets, character.BackpackInventory };

        private static bool FindInternalAmmo(CharacterInventory character, ItemInstance weapon, out InventoryGrid source, out ItemInstance ammo)
        {
            source = null;
            ammo = null;
            if (!IsEquipped(character, weapon) || !weapon.Definition.HasInternalMagazine || weapon.Magazine == null ||
                weapon.Magazine.RoundCount >= weapon.Magazine.Definition.MagazineCapacity) return false;
            foreach (InventoryGrid grid in PlayerGrids(character))
            {
                if (grid == null) continue;
                foreach (InventoryPlacement placement in grid.Placements)
                {
                    if (!weapon.Magazine.Definition.AcceptsAmmo(placement.Item.Definition) || placement.Item.Quantity <= 0) continue;
                    source = grid;
                    ammo = placement.Item;
                    return true;
                }
            }
            return false;
        }

        private static bool CanStoreOld(CharacterInventory character, InventoryGrid source, InventoryPlacement incoming, ItemInstance old)
        {
            if (old == null) return true;
            foreach (InventoryGrid grid in PlayerGrids(character))
            {
                if (grid == null) continue;
                for (int y = 0; y < grid.Height; y++)
                    for (int x = 0; x < grid.Width; x++)
                        for (int r = 0; r < 2; r++)
                        {
                            Vector2Int pos = new Vector2Int(x, y);
                            if (ReferenceEquals(grid, source)
                                ? grid.CanPlaceReplacing(old, incoming.Item, pos, r == 1)
                                : grid.CanPlace(old, pos, r == 1)) return true;
                        }
            }
            return false;
        }

        private static bool TryFindReload(CharacterInventory character, ItemInstance weapon, out InventoryGrid source, out InventoryPlacement chosen)
        {
            source = null;
            chosen = null;
            if (character == null || weapon?.Definition?.UsesModularAmmo != true ||
                (!ReferenceEquals(character.Equipment.GetItem(EquipmentSlotType.PrimaryWeapon), weapon) &&
                 !ReferenceEquals(character.Equipment.GetItem(EquipmentSlotType.SecondaryWeapon), weapon))) return false;
            ItemInstance old = weapon.Magazine;
            int best = old?.RoundCount ?? 0;
            InventoryGrid[] grids = { character.RigInventory, character.Pockets, character.BackpackInventory };
            foreach (InventoryGrid grid in grids)
            {
                if (grid == null) continue;
                foreach (InventoryPlacement placement in grid.Placements)
                {
                    ItemInstance candidate = placement.Item;
                    if (!weapon.Definition.AcceptsMagazine(candidate.Definition) || candidate.RoundCount <= best) continue;
                    if (!CanStoreOld(character, grid, placement, old)) continue;
                    best = candidate.RoundCount;
                    chosen = placement;
                    source = grid;
                }
            }
            return chosen != null;
        }

        public static bool CanReload(CharacterInventory character, ItemInstance weapon)
        {
            return weapon?.Definition?.HasInternalMagazine == true ? FindInternalAmmo(character, weapon, out _, out _) : TryFindReload(character, weapon, out _, out _);
        }

        private static InventoryPlacement FindPlayerPlacement(CharacterInventory character, InventoryGrid grid, ItemInstance item)
        {
            if (character == null || grid == null || item == null || !item.IsOwnedBy(grid)) return null;
            bool playerGrid = false;
            foreach (InventoryGrid candidate in PlayerGrids(character)) if (ReferenceEquals(candidate, grid)) playerGrid = true;
            if (!playerGrid) return null;
            foreach (InventoryPlacement placement in grid.Placements)
                if (ReferenceEquals(placement.Item, item)) return placement;
            return null;
        }

        public static bool CanInstallMagazine(CharacterInventory character, ItemInstance weapon, InventoryGrid source, ItemInstance incoming)
        {
            if (!IsEquipped(character, weapon) || weapon.Definition.HasInternalMagazine || incoming?.Definition == null ||
                !weapon.Definition.AcceptsMagazine(incoming.Definition)) return false;
            InventoryPlacement placement = FindPlayerPlacement(character, source, incoming);
            return placement != null && CanStoreOld(character, source, placement, weapon.Magazine);
        }

        public static bool TryInstallMagazine(CharacterInventory character, ItemInstance weapon, InventoryGrid source, ItemInstance incoming)
        {
            if (!CanInstallMagazine(character, weapon, source, incoming)) return false;
            return SwapMagazine(character, weapon, source, FindPlayerPlacement(character, source, incoming));
        }

        public static bool CanLoadInternal(CharacterInventory character, ItemInstance weapon, InventoryGrid source, ItemInstance ammo)
        {
            return IsEquipped(character, weapon) && weapon.Definition.HasInternalMagazine && weapon.Magazine != null &&
                FindPlayerPlacement(character, source, ammo) != null && ammo.Quantity > 0 &&
                weapon.Magazine.Definition.AcceptsAmmo(ammo.Definition) &&
                weapon.Magazine.RoundCount < weapon.Magazine.Definition.MagazineCapacity;
        }

        public static bool TryLoadInternal(CharacterInventory character, ItemInstance weapon, InventoryGrid source, ItemInstance ammo)
        {
            if (!CanLoadInternal(character, weapon, source, ammo)) return false;
            int count = Mathf.Min(ammo.Quantity, weapon.Magazine.Definition.MagazineCapacity - weapon.Magazine.RoundCount);
            if (count == ammo.Quantity && !source.TryRemove(ammo)) return false;
            int added = weapon.Magazine.AddRounds(ammo.Definition, count);
            ammo.RemoveQuantity(added);
            return added > 0;
        }

        public static bool TryReload(CharacterInventory character, ItemInstance weapon)
        {
            if (weapon?.Definition?.HasInternalMagazine == true)
            {
                if (!FindInternalAmmo(character, weapon, out InventoryGrid ammoGrid, out ItemInstance ammo)) return false;
                // Internal reservoir: consume one inventory unit for each successful reload.
                if (ammo.Quantity == 1 && !ammoGrid.TryRemove(ammo)) return false;
                if (weapon.Magazine.AddRounds(ammo.Definition, 1) != 1) return false;
                ammo.RemoveQuantity(1);
                return true;
            }
            if (!TryFindReload(character, weapon, out InventoryGrid source, out InventoryPlacement chosen)) return false;
            return SwapMagazine(character, weapon, source, chosen);
        }

        private static bool SwapMagazine(CharacterInventory character, ItemInstance weapon, InventoryGrid source, InventoryPlacement chosen)
        {
            if (chosen == null) return false;
            ItemInstance old = weapon.Magazine;
            ItemInstance incoming = chosen.Item;
            if (!source.TryRemove(incoming)) return false;
            if (old != null && weapon.RemoveMagazine() == null)
            {
                source.TryPlace(incoming, chosen.Position, chosen.Rotated);
                return false;
            }
            if (!weapon.TryInsertMagazine(incoming))
            {
                if (old != null) weapon.TryInsertMagazine(old);
                source.TryPlace(incoming, chosen.Position, chosen.Rotated);
                return false;
            }
            if (old == null || source.TryPlace(old, chosen.Position, chosen.Rotated)) return true;
            foreach (InventoryGrid grid in PlayerGrids(character))
                if (grid != null && grid.TryAutoPlace(old)) return true;
            weapon.RemoveMagazine();
            weapon.TryInsertMagazine(old);
            source.TryPlace(incoming, chosen.Position, chosen.Rotated);
            return false;
        }
    }
}
