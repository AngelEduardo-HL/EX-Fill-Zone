using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    [CreateAssetMenu(fileName = "GroundTestCatalog", menuName = "ExFillZone/Inventory/Ground Test Catalog")]
    public sealed class GroundTestCatalog : ScriptableObject
    {
        [SerializeField] private ItemDefinition[] items;
        public ItemDefinition[] Items => items;
    }
}
