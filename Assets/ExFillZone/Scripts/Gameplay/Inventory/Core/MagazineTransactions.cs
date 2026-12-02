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
            if (character == null || weapon?.Magazine == null ||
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
                    if (old != null && !grid.CanPlaceReplacing(old, candidate, placement.Position, placement.Rotated)) continue;
                    best = candidate.RoundCount;
                    chosen = placement;
                    source = grid;
                }
            }
            return chosen != null;
        }

        public static bool CanReload(CharacterInventory character, ItemInstance weapon)
        {
            return TryFindReload(character, weapon, out _, out _);
        }

        public static bool TryReload(CharacterInventory character, ItemInstance weapon)
        {
            if (!TryFindReload(character, weapon, out InventoryGrid source, out InventoryPlacement chosen)) return false;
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
            weapon.RemoveMagazine();
            weapon.TryInsertMagazine(old);
            source.TryPlace(incoming, chosen.Position, chosen.Rotated);
            return false;
        }
    }
}
