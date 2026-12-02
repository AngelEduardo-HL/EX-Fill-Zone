using UnityEngine;
using ExFillZone.Gameplay.Inventory;

namespace ExFillZone.Gameplay.Player
{
    public sealed class PlayerAmmo : MonoBehaviour
    {
        [Header("Ammo")]
        [SerializeField, Min(0)]
        private int currentAmmo = 10;

        [SerializeField, Min(1)]
        private int maxAmmo = 30;

        private CharacterInventory inventory;
        private ItemInstance SelectedWeapon => inventory == null ? null : inventory.Equipment.GetItem(inventory.SelectedWeaponSlot == 1 ? EquipmentSlotType.PrimaryWeapon : EquipmentSlotType.SecondaryWeapon);
        private bool Modular => SelectedWeapon?.Definition?.UsesModularAmmo == true;
        public void BindInventory(CharacterInventory character) => inventory = character;
        public int CurrentAmmo => Modular ? SelectedWeapon.Magazine?.RoundCount ?? 0 : inventory != null && SelectedWeapon == null ? 0 : currentAmmo;
        public int MaxAmmo => Modular ? SelectedWeapon.Magazine?.Definition.MagazineCapacity ?? 0 : inventory != null && SelectedWeapon == null ? 0 : maxAmmo;
        public bool HasAmmo => CurrentAmmo > 0;

        public bool UseAmmo()
        {
            if (Modular || !HasAmmo)
            {
                return false;
            }

            currentAmmo--;

            Debug.Log(
                $"Munición: {currentAmmo}/{maxAmmo}"
            );

            return true;
        }

        public int AddAmmo(int amount)
        {
            if (Modular || amount <= 0) return 0;

            int previousAmmo = currentAmmo;
            currentAmmo = Mathf.Clamp(currentAmmo + amount, 0, maxAmmo);

            int addedAmmo = currentAmmo - previousAmmo;

            if (addedAmmo > 0) Debug.Log($"Munición: {currentAmmo}/{maxAmmo}");

            return addedAmmo;
        }
    }
}