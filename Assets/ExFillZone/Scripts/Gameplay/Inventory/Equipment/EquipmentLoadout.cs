using System;
using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    [Serializable]
    public sealed class EquipmentLoadout
    {
        [SerializeReference] private ItemInstance helmet;
        [SerializeReference] private ItemInstance bodyArmor;
        [SerializeReference] private ItemInstance tacticalRig;
        [SerializeReference] private ItemInstance backpack;
        [SerializeReference] private ItemInstance primaryWeapon;
        [SerializeReference] private ItemInstance secondaryWeapon;

        public InventoryGrid RigInventory => tacticalRig?.Contents;
        public InventoryGrid BackpackInventory => backpack?.Contents;

        [Header("Armor Balance")]
        [SerializeField, Range(0f, 1f)] private float maxArmorMitigation = 0.8f;

        public float ArmorMitigation
        {
            get
            {
                float total = GetArmorMitigation(helmet) + GetArmorMitigation(bodyArmor);
                return Mathf.Min(total, maxArmorMitigation);
            }
        }

        // Fictional gameplay rule: combine equipped protection and reduce it by the ammo's bypass stat.
        // Condition is stored on the actual item, so damage persists through all inventory transfers.
        public float ResolveProjectileDamage(float damage, float protectionBypass)
        {
            if (damage <= 0f) return 0f;

            float helmetProtection = GetArmorMitigation(helmet);
            float bodyProtection = GetArmorMitigation(bodyArmor);
            float protection = Mathf.Min(helmetProtection + bodyProtection, Mathf.Clamp01(maxArmorMitigation));
            float effectiveProtection = protection * (1f - Mathf.Clamp01(protectionBypass));

            if (effectiveProtection > 0f)
            {
                WearArmor(helmet, helmetProtection);
                WearArmor(bodyArmor, bodyProtection);
            }

            return damage * (1f - effectiveProtection);
        }

        private static void WearArmor(ItemInstance item, float contribution)
        {
            if (contribution <= 0f || item?.Definition is not ArmorDefinition armor) return;
            item.SetDurability(item.Durability - armor.ConditionLossPerHit);
        }

        private float GetArmorMitigation(ItemInstance item)
        {
            if (item?.Definition is not ArmorDefinition armor) return 0f;
            return armor.GetMitigation(item.Durability);
        }

        public float TotalWeight =>
            GetWeight(helmet) + GetWeight(bodyArmor) + GetWeight(tacticalRig) +
            GetWeight(backpack) + GetWeight(primaryWeapon) + GetWeight(secondaryWeapon);

        public int TotalValue =>
            GetValue(helmet) + GetValue(bodyArmor) + GetValue(tacticalRig) +
            GetValue(backpack) + GetValue(primaryWeapon) + GetValue(secondaryWeapon);

        private float GetWeight(ItemInstance item) => item?.TotalWeight ?? 0f;
        private int GetValue(ItemInstance item) => item?.TotalValue ?? 0;

        public ItemInstance GetItem(EquipmentSlotType slot)
        {
            return slot switch
            {
                EquipmentSlotType.Helmet => helmet,
                EquipmentSlotType.BodyArmor => bodyArmor,
                EquipmentSlotType.TacticalRig => tacticalRig,
                EquipmentSlotType.Backpack => backpack,
                EquipmentSlotType.PrimaryWeapon => primaryWeapon,
                EquipmentSlotType.SecondaryWeapon => secondaryWeapon,
                _ => null
            };
        }

        private void SetItem(EquipmentSlotType slot, ItemInstance item)
        {
            switch (slot)
            {
                case EquipmentSlotType.Helmet: helmet = item; break;
                case EquipmentSlotType.BodyArmor: bodyArmor = item; break;
                case EquipmentSlotType.TacticalRig: tacticalRig = item; break;
                case EquipmentSlotType.Backpack: backpack = item; break;
                case EquipmentSlotType.PrimaryWeapon: primaryWeapon = item; break;
                case EquipmentSlotType.SecondaryWeapon: secondaryWeapon = item; break;
            }
        }

        public bool IsValidForSlot(ItemDefinition definition, EquipmentSlotType slot)
        {
            if (definition == null) return false;

            return slot switch
            {
                EquipmentSlotType.Helmet => definition.Category == ItemCategory.Helmet,
                EquipmentSlotType.BodyArmor => definition.Category == ItemCategory.BodyArmor,
                EquipmentSlotType.TacticalRig => definition.Category == ItemCategory.TacticalRig && definition is ContainerDefinition,
                EquipmentSlotType.Backpack => definition.Category == ItemCategory.Backpack && definition is ContainerDefinition,
                EquipmentSlotType.PrimaryWeapon => definition.Category == ItemCategory.Weapon,
                EquipmentSlotType.SecondaryWeapon => definition.Category == ItemCategory.Weapon,
                _ => false
            };
        }

        public bool TryEquipNew(ItemDefinition definition, EquipmentSlotType slot)
        {
            if (!IsValidForSlot(definition, slot) || GetItem(slot) != null)
                return false;

            ItemInstance item = new ItemInstance(definition);

            if (!item.TryClaim(this))
                return false;

            SetItem(slot, item);
            return true;
        }

        public bool CanTransferEquippedTo(EquipmentLoadout destination, EquipmentSlotType from, EquipmentSlotType to)
        {
            if (destination == null || ReferenceEquals(this, destination)) return false;

            ItemInstance incoming = GetItem(from);
            ItemInstance outgoing = destination.GetItem(to);

            if (incoming?.Definition == null || incoming.Quantity != 1 ||
                !incoming.IsOwnedBy(this) || !destination.IsValidForSlot(incoming.Definition, to))
                return false;

            return outgoing == null ||
                   (outgoing.IsOwnedBy(destination) && IsValidForSlot(outgoing.Definition, from));
        }

        public bool TryTransferEquippedTo(EquipmentLoadout destination, EquipmentSlotType from, EquipmentSlotType to)
        {
            if (!CanTransferEquippedTo(destination, from, to)) return false;

            ItemInstance incoming = GetItem(from);
            ItemInstance outgoing = destination.GetItem(to);

            if (!incoming.TryRelease(this)) return false;

            if (outgoing != null && !outgoing.TryRelease(destination))
            {
                incoming.TryClaim(this);
                return false;
            }

            if (!incoming.TryClaim(destination))
            {
                if (outgoing != null) outgoing.TryClaim(destination);
                incoming.TryClaim(this);
                return false;
            }

            if (outgoing != null && !outgoing.TryClaim(this))
            {
                incoming.TryRelease(destination);
                incoming.TryClaim(this);
                outgoing.TryClaim(destination);
                return false;
            }

            SetItem(from, outgoing);
            destination.SetItem(to, incoming);

            return true;
        }

        public bool TryTransferEquippedTo(EquipmentLoadout destination, EquipmentSlotType slot)
        {
            if (destination == null || ReferenceEquals(this, destination)) return false;

            ItemInstance item = GetItem(slot);

            if (item == null || !item.IsOwnedBy(this) || destination.GetItem(slot) != null)
                return false;

            if (!destination.IsValidForSlot(item.Definition, slot))
                return false;

            if (!item.TryRelease(this)) return false;

            if (!item.TryClaim(destination))
            {
                item.TryClaim(this);
                return false;
            }

            destination.SetItem(slot, item);
            SetItem(slot, null);

            return true;
        }
        public bool TryEquip(InventoryGrid source, ItemInstance item, EquipmentSlotType slot)
        {
            if (source == null || item?.Definition == null) return false;
            if (!source.Contains(item) || GetItem(slot) != null) return false;
            if (item.Quantity != 1 || !IsValidForSlot(item.Definition, slot)) return false;

            InventoryPlacement original = null;

            foreach (InventoryPlacement placement in source.Placements)
            {
                if (ReferenceEquals(placement.Item, item))
                {
                    original = placement;
                    break;
                }
            }

            if (original == null) return false;

            Vector2Int previousPosition = original.Position;
            bool previousRotation = original.Rotated;

            if (!source.TryRemove(item)) return false;

            if (!item.TryClaim(this))
            {
                source.TryPlace(item, previousPosition, previousRotation);
                return false;
            }

            SetItem(slot, item);
            return true;
        }

        public bool TryUnequip(EquipmentSlotType slot, InventoryGrid destination, Vector2Int position, bool rotated = false)
        {
            ItemInstance item = GetItem(slot);

            if (item == null || destination == null) return false;
            if (ReferenceEquals(item.Contents, destination)) return false;
            if (!item.IsOwnedBy(this) || !destination.CanPlace(item, position, rotated)) return false;

            if (!item.TryRelease(this)) return false;

            if (!destination.TryPlace(item, position, rotated))
            {
                item.TryClaim(this);
                return false;
            }

            SetItem(slot, null);
            return true;
        }

        public bool TryUnequipAuto(EquipmentSlotType slot, InventoryGrid destination)
        {
            ItemInstance item = GetItem(slot);

            if (item?.Definition == null || destination == null) return false;
            if (ReferenceEquals(item.Contents, destination)) return false;

            for (int orientation = 0; orientation < 2; orientation++)
            {
                bool rotated = orientation == 1;

                if (rotated && item.Definition.GridSize.x == item.Definition.GridSize.y) break;

                for (int y = 0; y < destination.Height; y++)
                {
                    for (int x = 0; x < destination.Width; x++)
                    {
                        Vector2Int position = new Vector2Int(x, y);

                        if (destination.CanPlace(item, position, rotated))
                            return TryUnequip(slot, destination, position, rotated);
                    }
                }
            }

            if (destination.AutoExpandRows)
            {
                Vector2Int size = item.Definition.GridSize;
                bool rotated = size.x > destination.Width;

                if (!rotated || size.y <= destination.Width)
                    return TryUnequip(slot, destination, new Vector2Int(0, destination.Height), rotated);
            }

            return false;
        }
        public bool CanEquipOrSwap(InventoryGrid source, ItemInstance incoming, EquipmentSlotType slot)
        {
            if (source == null || incoming?.Definition == null || incoming.Quantity != 1)
                return false;

            if (!source.Contains(incoming) || !incoming.IsOwnedBy(source) ||
                !IsValidForSlot(incoming.Definition, slot))
                return false;

            ItemInstance old = GetItem(slot);

            if (old == null) return true;

            if (!old.IsOwnedBy(this) || ReferenceEquals(source, old.Contents))
                return false;

            return TryFindSwapSpace(source, incoming, old, out _, out _);
        }

        public bool TryEquipOrSwap(InventoryGrid source, ItemInstance incoming, EquipmentSlotType slot)
        {
            if (!CanEquipOrSwap(source, incoming, slot)) return false;

            ItemInstance old = GetItem(slot);

            if (old == null)
                return TryEquip(source, incoming, slot);

            InventoryPlacement original = null;

            foreach (InventoryPlacement placement in source.Placements)
            {
                if (!ReferenceEquals(placement.Item, incoming)) continue;
                original = placement;
                break;
            }

            if (original == null ||
                !TryFindSwapSpace(source, incoming, old, out Vector2Int position, out bool rotated))
                return false;

            Vector2Int previousPosition = original.Position;
            bool previousRotation = original.Rotated;

            if (!source.TryRemove(incoming)) return false;

            if (!old.TryRelease(this))
            {
                source.TryPlace(incoming, previousPosition, previousRotation);
                return false;
            }

            if (!source.TryPlace(old, position, rotated))
            {
                old.TryClaim(this);
                source.TryPlace(incoming, previousPosition, previousRotation);
                return false;
            }

            if (!incoming.TryClaim(this))
            {
                source.TryRemove(old);
                old.TryClaim(this);
                source.TryPlace(incoming, previousPosition, previousRotation);
                return false;
            }

            SetItem(slot, incoming);
            return true;
        }

        private bool TryFindSwapSpace(InventoryGrid source, ItemInstance incoming, ItemInstance old,
            out Vector2Int position, out bool rotated)
        {
            position = Vector2Int.zero;
            rotated = false;

            if (source == null || old?.Definition == null) return false;

            for (int orientation = 0; orientation < 2; orientation++)
            {
                bool testRotation = orientation == 1;

                if (testRotation && old.Definition.GridSize.x == old.Definition.GridSize.y)
                    break;

                for (int y = 0; y < source.Height; y++)
                {
                    for (int x = 0; x < source.Width; x++)
                    {
                        Vector2Int candidate = new Vector2Int(x, y);

                        if (!source.CanPlaceReplacing(old, incoming, candidate, testRotation))
                            continue;

                        position = candidate;
                        rotated = testRotation;
                        return true;
                    }
                }
            }

            if (source.AutoExpandRows)
            {
                Vector2Int size = old.Definition.GridSize;
                bool appendRotated = size.x > source.Width;
                Vector2Int appendPosition = new Vector2Int(0, source.Height);

                if ((!appendRotated || size.y <= source.Width) &&
                    source.CanPlaceReplacing(old, incoming, appendPosition, appendRotated))
                {
                    position = appendPosition;
                    rotated = appendRotated;
                    return true;
                }
            }

            return false;
        }

        public bool CanMoveBetweenSlots(EquipmentSlotType from, EquipmentSlotType to)
        {
            if (from == to) return false;

            ItemInstance first = GetItem(from);
            ItemInstance second = GetItem(to);

            if (first?.Definition == null || !first.IsOwnedBy(this) ||
                !IsValidForSlot(first.Definition, to))
                return false;

            return second == null ||
                   (second.Definition != null && second.IsOwnedBy(this) &&
                    IsValidForSlot(second.Definition, from));
        }

        public bool TryMoveBetweenSlots(EquipmentSlotType from, EquipmentSlotType to)
        {
            if (!CanMoveBetweenSlots(from, to)) return false;

            ItemInstance first = GetItem(from);
            ItemInstance second = GetItem(to);

            SetItem(from, second);
            SetItem(to, first);
            return true;
        }
    }
}