using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExFillZone.Gameplay.Inventory
{
    public sealed class EquipmentSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        [Header("Visual References")]
        [SerializeField] private Image itemIcon;
        [SerializeField] private TMP_Text itemName;
        [SerializeField] private TMP_Text durabilityText;
        [SerializeField] private TMP_Text ammoText;

        private InventoryDragController dragController;

        public ItemInstance Item { get; private set; }
        public EquipmentSlotType SlotType { get; private set; }

        private bool IsWeaponSlot => SlotType == EquipmentSlotType.PrimaryWeapon || SlotType == EquipmentSlotType.SecondaryWeapon;

        internal static TMP_Text FindAmmoText(Transform panel)
        {
            if (panel == null) return null;
            Transform label = panel.Find("Ammo_TXT");
            return label != null ? label.GetComponent<TMP_Text>() : null;
        }

        internal static void RefreshAmmoText(TMP_Text label, ItemInstance item)
        {
            if (label == null) return;
            ItemInstance magazine = item?.Magazine;
            string value = item?.Definition?.UsesModularAmmo == true
                ? (magazine == null ? "0/0" : $"{magazine.RoundCount}/{magazine.Definition.MagazineCapacity}")
                : "";
            if (label.text != value) label.text = value;
        }

        public void ConfigureDrag(InventoryDragController controller, EquipmentSlotType slot)
        {
            dragController = controller;
            SlotType = slot;
            if (IsWeaponSlot && ammoText == null) ammoText = FindAmmoText(transform);
        }

        public void ShowItem(ItemInstance item)
        {
            Item = item;
            bool hasItem = item?.Definition != null;

            if (itemIcon != null)
            {
                itemIcon.sprite = hasItem ? item.Definition.Icon : null;
                itemIcon.enabled = itemIcon.sprite != null;
            }

            if (itemName != null)
                itemName.text = hasItem ? item.Definition.DisplayName : "";

            if (IsWeaponSlot)
            {
                if (ammoText == null) ammoText = FindAmmoText(transform);
                RefreshAmmoText(ammoText != null ? ammoText : durabilityText, item);
            }
            else RefreshDurabilityText();
        }

        private void LateUpdate()
        {
            if (IsWeaponSlot) RefreshAmmoText(ammoText != null ? ammoText : durabilityText, Item);
            else RefreshDurabilityText();
        }

        private void RefreshDurabilityText()
        {
            if (durabilityText == null) return;
            string value = Item?.Definition != null && Item.Definition.MaxDurability > 0f
                ? $"{Mathf.RoundToInt(Mathf.Clamp01(Item.Durability / Item.Definition.MaxDurability) * 100f)}%"
                : "";
            if (durabilityText.text != value) durabilityText.text = value;
        }

        public bool ContainsScreenPoint(Vector2 position, Camera camera)
        {
            return isActiveAndEnabled &&
                   RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, position, camera);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                dragController?.OnWeaponRightClicked(this);
                return;
            }
            if (eventData.button != PointerEventData.InputButton.Left) return;
            dragController?.OnEquipmentClicked(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || Item == null) return;
            dragController?.BeginDragFromSlot(this, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            dragController?.UpdateDragFromSlot(this, eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            dragController?.EndDragFromSlot(this, eventData);
        }
    }
}