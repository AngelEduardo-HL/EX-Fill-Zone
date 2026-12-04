using ExFillZone.Gameplay.Loot;
using TMPro;
using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    [DisallowMultipleComponent]
    public sealed class ContainerLootUIController : MonoBehaviour
    {
        [SerializeField] private InventoryMenuController inventoryMenu;
        [SerializeField] private InventoryDragController dragController;
        [SerializeField] private GameObject groundPanel;
        [SerializeField] private GameObject containerPanel;
        [SerializeField] private InventoryGridView containerGrid;
        [SerializeField] private TMP_Text containerName;
        private LootCrate activeCrate;

        private void Awake()
        {
            if (containerPanel != null) containerPanel.SetActive(false);
            if (containerGrid != null && dragController != null) containerGrid.ConfigureDrag(dragController);
        }

        public bool OpenLoot(LootCrate crate)
        {
            if (crate == null || crate.Inventory == null || InventoryMenuController.IsOpen) return false;
            if (inventoryMenu == null || containerGrid == null || containerPanel == null || groundPanel == null || dragController == null)
            { Debug.LogError("[ContainerLootUI] Missing references.", this); return false; }
            activeCrate = crate;
            groundPanel.SetActive(false);
            containerPanel.SetActive(true);
            if (containerName != null) containerName.text = crate.ContainerName;
            containerGrid.ShowGrid(crate.Inventory);
            inventoryMenu.SetOpen(true);
            return true;
        }

        private void LateUpdate()
        {
            if (activeCrate == null) return;
            if (inventoryMenu == null || !inventoryMenu.Open) CloseLoot();
        }

        public void CloseLoot()
        {
            activeCrate = null;
            if (containerGrid != null) containerGrid.ShowGrid(null);
            if (containerPanel != null) containerPanel.SetActive(false);
            if (groundPanel != null) groundPanel.SetActive(true);
        }
    }
}
