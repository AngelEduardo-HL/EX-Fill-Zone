using DG.Tweening;
using ExFillZone.Gameplay.Inventory;
using UnityEngine;
using System;

namespace ExFillZone.Gameplay.Loot
{
    public sealed class LootCrate : MonoBehaviour
    {
        [Header("Loot")]
        [SerializeField, Min(0)] private int minMoney = 100;
        [SerializeField, Min(0)] private int maxMoney = 500;

        [Header("Map container")]
        [SerializeField] private MapLootTable lootTable;
        [SerializeField] private string containerNameOverride;
        public bool HasInventory => lootTable != null;
        public InventoryGrid Inventory { get; private set; }
        public string ContainerName => !string.IsNullOrWhiteSpace(containerNameOverride) ? containerNameOverride : lootTable != null ? lootTable.ContainerName : name;

        public bool TryOpenInventory()
        {
            if (!HasInventory || !IsOpened || Inventory == null) return false;
            ContainerLootUIController ui = FindFirstObjectByType<ContainerLootUIController>();
            return ui != null && ui.OpenLoot(this);
        }

        [Header("Reward Mode")]
        [SerializeField] private bool giveMoneyOnOpen = true;

        [Header("Animation")]
        [SerializeField] private Transform lid;
        [SerializeField] private Vector3 openRotationOffset = new Vector3(-100f, 0f, 0f);
        [SerializeField, Min(0.01f)] private float openDuration = 0.45f;

        private bool opened;
        private Vector3 closedRotation;
        public event Action OpenCompleted;


        public bool IsOpened => opened;

        private void Awake()
        {
            if (lid != null) closedRotation = lid.localEulerAngles;
        }


        public bool TryOpen()
        {
            if (opened) return false;

            opened = true;

            if (lid == null)
            {
                GiveLoot();
                OpenCompleted?.Invoke();
                return true;
            }

            lid.DOKill();

            lid.DOLocalRotate(closedRotation + openRotationOffset, openDuration)
                .SetEase(Ease.OutCubic)
                .OnComplete(() =>
                {
                    GiveLoot();
                    OpenCompleted?.Invoke();
                });

            return true;
        }

        private void GiveLoot()
        {
            if (HasInventory) { if (Inventory == null) Inventory = lootTable.Generate(); return; }
            if (!giveMoneyOnOpen) return;

            int money = UnityEngine.Random.Range(minMoney, maxMoney + 1);
            RunLoot.AddMoney(money);
        }

        private void OnDestroy()
        {
            if (lid != null) lid.DOKill();
        }
    }
}