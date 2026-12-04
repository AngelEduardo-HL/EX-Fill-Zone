using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    public sealed class CharacterInventory : MonoBehaviour
    {
        [Header("Pockets")]
        [SerializeField, Min(1)] private int pocketColumns = 4;
        [SerializeField, Min(1)] private int pocketRows = 2;

        [Header("Equipment")]
        [SerializeReference] private EquipmentLoadout equipment = new EquipmentLoadout();

        [Header("Runtime Inventory")]
        [SerializeReference] private InventoryGrid pockets;

        public int SelectedWeaponSlot { get; private set; } = 1;

        public void SelectWeapon(int slot)
        {
            if (slot == 1 || slot == 2) SelectedWeaponSlot = slot;
        }

        public InventoryGrid Pockets => pockets;
        public EquipmentLoadout Equipment => equipment;

        public int MedicalQuickSlots
        {
            get
            {
                if (equipment?.GetItem(EquipmentSlotType.TacticalRig)?.Definition is not ContainerDefinition rig || !rig.SupportsQuickAccess) return 0;
                return rig.Tier switch { EquipmentTier.T1 => 1, EquipmentTier.T2 => 3, EquipmentTier.T3 => 4, _ => 0 };
            }
        }

        public InventoryGrid RigInventory => equipment.RigInventory;
        public InventoryGrid BackpackInventory => equipment.BackpackInventory;

        public float TotalWeight => (pockets?.TotalWeight ?? 0f) + equipment.TotalWeight;
        public int TotalValue => (pockets?.TotalValue ?? 0) + equipment.TotalValue;
        public float ArmorMitigation => equipment?.ArmorMitigation ?? 0f;

        private void Awake()
        {
            pockets = new InventoryGrid(pocketColumns, pocketRows);
            if (equipment == null) equipment = new EquipmentLoadout();
        }
    }
}