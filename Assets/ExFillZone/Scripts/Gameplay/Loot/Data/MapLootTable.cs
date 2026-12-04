using ExFillZone.Gameplay.Inventory;
using UnityEngine;

namespace ExFillZone.Gameplay.Loot
{
    [CreateAssetMenu(fileName = "MapLoot_New", menuName = "ExFillZone/Loot/Map Loot Table")]
    public sealed class MapLootTable : ScriptableObject
    {
        [SerializeField] private string containerName = "SUPPLY CRATE";
        [SerializeField, Min(1)] private int columns = 7;
        [SerializeField, Min(0)] private int minItems = 2;
        [SerializeField, Min(0)] private int maxItems = 4;
        [SerializeField] private WeightedItemPool equipment = new WeightedItemPool();
        [SerializeField] private WeightedItemPool supplies = new WeightedItemPool();
        public string ContainerName => containerName;

        public InventoryGrid Generate()
        {
            InventoryGrid temporary = new InventoryGrid(Mathf.Max(1, columns), 1, true, true);
            Add(temporary, equipment.Roll());
            int count = Random.Range(Mathf.Max(0, minItems), Mathf.Max(minItems, maxItems) + 1);
            for (int i = 0; i < count; i++) Add(temporary, supplies.Roll());

            // Fit the initial generated content, then keep the actual capacity stable while looting.
            InventoryGrid result = new InventoryGrid(temporary.Width, temporary.Height, true);
            for (int i = temporary.Placements.Count - 1; i >= 0; i--)
            {
                InventoryPlacement p = temporary.Placements[i];
                if (!InventoryTransfer.TryTransfer(temporary, result, p.Item, p.Position, p.Rotated))
                    Debug.LogWarning("[MapLoot] Could not transfer " + p.Item.Definition.DisplayName);
            }
            return result;
        }

        private static void Add(InventoryGrid grid, ItemDefinition definition)
        {
            if (definition == null) return;
            int quantity = definition.Category == ItemCategory.Ammunition
                ? Random.Range(1, Mathf.Max(1, definition.MaxStack) + 1)
                : definition.IsMedical && definition.MaxStack > 1 ? Random.Range(1, definition.MaxStack + 1) : 1;
            if (!grid.TryAutoPlace(new ItemInstance(definition, quantity)))
                Debug.LogWarning("[MapLoot] Item does not fit: " + definition.DisplayName);
        }
    }
}
