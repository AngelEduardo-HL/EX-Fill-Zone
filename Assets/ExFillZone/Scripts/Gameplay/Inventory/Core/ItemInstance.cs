using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    [Serializable]
    public sealed class ItemInstance
    {
        [SerializeField] private string instanceId;
        [SerializeField] private ItemDefinition definition;
        [SerializeField, Min(1)] private int quantity;
        [SerializeField, Min(0f)] private float durability;
        [SerializeReference] private InventoryGrid contents;
        [SerializeReference] private ItemInstance magazine;
        [SerializeField] private List<ItemDefinition> rounds = new List<ItemDefinition>();
        [NonSerialized] private object owner;

        public bool HasOwner => owner != null;
        public string InstanceId => instanceId;
        public ItemDefinition Definition => definition;
        public int Quantity => quantity;
        public float Durability => durability;
        public InventoryGrid Contents => contents;

        public ItemInstance Magazine => magazine;
        public int RoundCount => rounds?.Count ?? 0;
        public ItemDefinition NextRound => RoundCount > 0 ? rounds[RoundCount - 1] : null;
        public float TotalWeight
        {
            get
            {
                if (definition == null) return 0f;
                float weight = definition.Weight * quantity + (contents?.TotalWeight ?? 0f) + (magazine?.TotalWeight ?? 0f);
                if (rounds != null) foreach (ItemDefinition round in rounds) if (round != null) weight += round.Weight;
                return weight;
            }
        }
        public int TotalValue
        {
            get
            {
                if (definition == null) return 0;
                int value = definition.Value * quantity + (contents?.TotalValue ?? 0) + (magazine?.TotalValue ?? 0);
                if (rounds != null) foreach (ItemDefinition round in rounds) if (round != null) value += round.Value;
                return value;
            }
        }

        internal bool IsOwnedBy(object candidate)
        {
            return ReferenceEquals(owner, candidate);
        }

        internal bool TryClaim(object newOwner)
        {
            if (newOwner == null || owner != null) return false;

            owner = newOwner;
            return true;
        }

        internal bool TryRelease(object currentOwner)
        {
            if (!ReferenceEquals(owner, currentOwner)) return false;

            owner = null;
            return true;
        }

        public ItemInstance(ItemDefinition definition, int quantity = 1)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            this.definition = definition;
            this.quantity = definition is ContainerDefinition ? 1 : Mathf.Clamp(quantity, 1, definition.MaxStack);
            instanceId = Guid.NewGuid().ToString("N");
            durability = definition.MaxDurability;

            if (definition is ContainerDefinition container)
                contents = new InventoryGrid(container.Columns, container.Rows, false);

            if (definition.AcceptsMagazine(definition.DefaultMagazine))
            {
                ItemInstance initial = new ItemInstance(definition.DefaultMagazine);
                initial.AddRounds(definition.DefaultAmmo, definition.StartingRounds);
                TryInsertMagazine(initial);
            }
        }

        internal int AddRounds(ItemDefinition ammo, int amount)
        {
            if (definition == null || !definition.AcceptsAmmo(ammo) || amount <= 0) return 0;
            int added = Mathf.Max(0, Mathf.Min(amount, definition.MagazineCapacity - RoundCount));
            if (rounds == null) rounds = new List<ItemDefinition>();
            for (int i = 0; i < added; i++) rounds.Add(ammo);
            return added;
        }

        internal int CountTopRounds(ItemDefinition ammo)
        {
            int count = 0;
            if (rounds != null) for (int i = rounds.Count - 1; i >= 0 && rounds[i] == ammo; i--) count++;
            return count;
        }

        internal bool ConsumeRound()
        {
            if (RoundCount == 0) return false;
            rounds.RemoveAt(rounds.Count - 1);
            return true;
        }

        internal bool TryInsertMagazine(ItemInstance incoming)
        {
            if (magazine != null || incoming?.Definition == null || definition == null || !definition.AcceptsMagazine(incoming.Definition) || !incoming.TryClaim(this)) return false;
            magazine = incoming;
            return true;
        }

        internal ItemInstance RemoveMagazine()
        {
            if (definition.HasInternalMagazine || magazine == null || !magazine.TryRelease(this)) return null;
            ItemInstance old = magazine;
            magazine = null;
            return old;
        }

        public void SetDurability(float value)
        {
            if (definition == null) return;
            durability = Mathf.Clamp(value, 0f, definition.MaxDurability);
        }

        public int AddQuantity(int amount)
        {
            if (definition == null || amount <= 0) return 0;

            int added = Mathf.Min(amount, definition.MaxStack - quantity);
            quantity += added;
            return added;
        }

        public int RemoveQuantity(int amount)
        {
            if (amount <= 0) return 0;

            int removed = Mathf.Min(amount, quantity);
            quantity -= removed;
            return removed;
        }
    }
}