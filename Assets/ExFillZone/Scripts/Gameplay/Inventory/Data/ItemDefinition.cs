using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    public enum GameWeaponRole { Neutral, Close, Standard, Precision }

    public enum MedicalEffect { None, Regeneration, Instant, Bandage }

    [CreateAssetMenu(fileName = "Item_New", menuName = "ExFillZone/Inventory/Item Definition")]
    public class ItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField] private ItemCategory category = ItemCategory.Miscellaneous;
        [SerializeField, TextArea(2, 4)] private string description;

        [Header("Inventory")]
        [SerializeField] private Vector2Int gridSize = Vector2Int.one;
        [SerializeField, Min(0f)] private float weight = 0.1f;
        [SerializeField, Min(0)] private int value;
        [SerializeField, Min(1)] private int maxStack = 1;
        [SerializeField, Min(0f)] private float maxDurability;

        [Header("Modular ammunition (game balance)")]
        [SerializeField] private string ammoFamily;
        [SerializeField, Min(0)] private int magazineCapacity;
        [SerializeField, Min(0f)] private float ammoDamage = 25f;
        [SerializeField, Range(0f, 1f)] private float ammoPenetration;
        [SerializeField] private ItemDefinition defaultMagazine;
        [SerializeField] private ItemDefinition defaultAmmo;
        [SerializeField, Min(0)] private int startingRounds;
        [SerializeField] private ItemDefinition[] compatibleMagazines;
        [SerializeField] private ItemDefinition[] ammoVariants;
        [SerializeField] private bool internalMagazine;

        [Header("AI gameplay role")]
        [SerializeField] private GameWeaponRole gameWeaponRole;
        public GameWeaponRole WeaponRole => category == ItemCategory.Weapon ? gameWeaponRole : GameWeaponRole.Neutral;

        [Header("Medical gameplay")]
        [SerializeField] private MedicalEffect medicalEffect;
        [SerializeField, Min(0.1f)] private float medicalUseSeconds = 3f;
        [SerializeField, Min(0f)] private float medicalHealMin;
        [SerializeField, Min(0f)] private float medicalHealMax;
        [SerializeField, Min(0f)] private float medicalRegenSeconds;

        public bool IsMedical => category == ItemCategory.Consumable && medicalEffect != MedicalEffect.None;
        public MedicalEffect MedicalEffectType => medicalEffect;
        public float MedicalUseSeconds => Mathf.Max(0.1f, medicalUseSeconds);
        public float MedicalHealMin => Mathf.Max(0f, medicalHealMin);
        public float MedicalHealMax => Mathf.Max(MedicalHealMin, medicalHealMax);
        public float MedicalRegenSeconds => Mathf.Max(0f, medicalRegenSeconds);

        [Header("Visuals")]
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject worldPrefab;
        [SerializeField] private GameObject equippedPrefab;

        public bool HasInternalMagazine => category == ItemCategory.Weapon && internalMagazine;
        public ItemDefinition[] AmmoVariants => ammoVariants;
        public string AmmoFamily => ammoFamily;
        public int MagazineCapacity => category == ItemCategory.Magazine ? Mathf.Max(1, magazineCapacity) : 0;
        public float AmmoDamage => ammoDamage;
        public float AmmoPenetration => ammoPenetration;
        public ItemDefinition DefaultMagazine => defaultMagazine;
        public ItemDefinition DefaultAmmo => defaultAmmo;
        public int StartingRounds => startingRounds;
        public bool UsesModularAmmo => category == ItemCategory.Weapon && !string.IsNullOrWhiteSpace(ammoFamily);
        public bool AcceptsMagazine(ItemDefinition magazine)
        {
            if (!UsesModularAmmo || magazine == null || magazine.Category != ItemCategory.Magazine || ammoFamily != magazine.AmmoFamily) return false;
            if (HasInternalMagazine) return magazine == defaultMagazine;
            if (compatibleMagazines == null || compatibleMagazines.Length == 0) return true; // legacy definitions
            foreach (ItemDefinition candidate in compatibleMagazines) if (candidate == magazine) return true;
            return false;
        }
        public bool AcceptsAmmo(ItemDefinition ammo) => category == ItemCategory.Magazine && ammo != null && ammo.Category == ItemCategory.Ammunition && !string.IsNullOrWhiteSpace(ammoFamily) && ammoFamily == ammo.AmmoFamily;

        public string ItemId => itemId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description;
        public ItemCategory Category => category;
        public Vector2Int GridSize => gridSize;
        public float Weight => weight;
        public int Value => value;
        public int MaxStack => category == ItemCategory.Magazine || category == ItemCategory.Weapon ? 1 : maxStack;
        public float MaxDurability => maxDurability;
        public Sprite Icon => icon;
        public GameObject WorldPrefab => worldPrefab;
        public GameObject EquippedPrefab => equippedPrefab;

        private void OnValidate()
        {
            gridSize.x = Mathf.Max(1, gridSize.x);
            gridSize.y = Mathf.Max(1, gridSize.y);
            weight = Mathf.Max(0f, weight);
            value = Mathf.Max(0, value);
            maxStack = Mathf.Max(1, maxStack);
            maxDurability = Mathf.Max(0f, maxDurability);
        }
    }
}
