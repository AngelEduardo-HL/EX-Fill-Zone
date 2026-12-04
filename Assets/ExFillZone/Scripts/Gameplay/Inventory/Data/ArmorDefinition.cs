using UnityEngine;

namespace ExFillZone.Gameplay.Inventory
{
    [CreateAssetMenu(fileName = "Armor_New", menuName = "ExFillZone/Inventory/Armor Definition")]
    public sealed class ArmorDefinition : ItemDefinition
    {
        [Header("Armor")]
        [SerializeField] private EquipmentTier tier = EquipmentTier.T1;
        [SerializeField, Range(0f, 100f)] private float mitigationPercent = 10f;

        [SerializeField, Min(0f)] private float conditionLossPerHit = 4f;

        public float ConditionLossPerHit => Mathf.Max(0f, conditionLossPerHit);
        public EquipmentTier Tier => tier;
        public float MitigationPercent => mitigationPercent;

        public float GetMitigation(float currentDurability)
        {
            if (MaxDurability <= 0f) return 0f;

            float condition = Mathf.Clamp01(currentDurability / MaxDurability);
            return Mathf.Clamp01(mitigationPercent / 100f) * condition;
        }
    }
}
