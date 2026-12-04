using System;
using System.Collections.Generic;
using ExFillZone.AI.Shared.Stimuli;
using ExFillZone.Gameplay.Combat;
using ExFillZone.Gameplay.Inventory;
using Unity.Cinemachine;
using UnityEngine;

namespace ExFillZone.Gameplay.Player
{
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerAimController))]
    [RequireComponent(typeof(PlayerAmmo))]
    public sealed class PlayerShooter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ProjectileWeapon weapon;
        [SerializeField] private Transform muzzle;
        [SerializeField] private GunshotEmitter gunshotEmitter;
        [SerializeField] private Transform weaponSocket;

        [Header("Camera Feedback")]
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField, Min(0f)] private float shakeForce = 0.15f;

        private PlayerInputReader inputReader;
        private PlayerAimController aimController;
        private PlayerAmmo ammo;
        private WeaponFireController fireController;
        private Func<bool> fireAction;
        private CharacterInventory inventory;
        private ItemInstance activeItem;
        private ItemInstance cachedPrimary;
        private ItemInstance cachedSecondary;
        private readonly Dictionary<ItemInstance, GameObject> equippedModels = new Dictionary<ItemInstance, GameObject>();
        private readonly List<ItemInstance> removedItems = new List<ItemInstance>(2);
        private bool inventoryManaged;
        private GameObject activeModel;
        private PlayerMedicalController medical;
        private bool suppressFireUntilRelease;
        public bool MedicalBusy => medical != null && medical.BlocksCombat;
        public bool MedicalWheelOpen => medical != null && medical.IsWheelOpen;

        private void Awake()
        {
            inputReader = GetComponent<PlayerInputReader>();
            aimController = GetComponent<PlayerAimController>();
            ammo = GetComponent<PlayerAmmo>();
            fireAction = TryShoot;
            if (weaponSocket == null) weaponSocket = transform.Find("WeaponSocket");

            if (weapon == null) weapon = GetComponentInChildren<ProjectileWeapon>();
            if (weapon != null)
            {
                fireController = weapon.GetComponent<WeaponFireController>();
                if (muzzle == null) muzzle = FindMuzzle(weapon.gameObject);
                if (gunshotEmitter == null) gunshotEmitter = weapon.GetComponentInChildren<GunshotEmitter>();
                if (impulseSource == null) impulseSource = weapon.GetComponentInChildren<CinemachineImpulseSource>();
                activeModel = weapon.gameObject;
            }
        }

        private void Start()
        {
            if (!inventoryManaged && GetComponent<CharacterInventory>() is CharacterInventory character)
                BindInventory(character);
        }

        // The inventory test lives on a different scene object, so it explicitly binds its inventory here.
        public void BindInventory(CharacterInventory character)
        {
            if (character == null || (inventoryManaged && inventory == character)) return;
            if (weaponSocket == null)
            {
                Debug.LogError("[PlayerShooter] Missing WeaponSocket.", this);
                return;
            }

            if (!inventoryManaged && activeModel != null)
            {
                activeModel.SetActive(false);
                Destroy(activeModel);
            }

            ClearWeapon();
            foreach (GameObject model in equippedModels.Values)
                if (model != null) Destroy(model);

            equippedModels.Clear();
            inventory = character;
            inventoryManaged = true;
            ammo.BindInventory(character);
            medical = GetComponent<PlayerMedicalController>();
            if (medical == null) medical = gameObject.AddComponent<PlayerMedicalController>();
            medical.Bind(character, GetComponent<PlayerHealth>(), weaponSocket);
            activeItem = null;
            cachedPrimary = null;
            cachedSecondary = null;
            SyncInventoryWeapon();
        }

        private void Update()
        {
            if (inventoryManaged && inventory != null)
            {
                if (!InventoryMenuController.IsOpen)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) inventory.SelectWeapon(1);
                    if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) inventory.SelectWeapon(2);
                }

                SyncInventoryWeapon();
                if (medical != null)
                {
                    bool blocks = medical.Tick();
                    if (activeModel != null && activeModel.activeSelf == medical.IsEquipped) activeModel.SetActive(!medical.IsEquipped);
                    if (blocks)
                    {
                        suppressFireUntilRelease = true;
                        if (fireController != null) fireController.CancelTrigger();
                        return;
                    }
                }
                if (suppressFireUntilRelease)
                {
                    if (!Input.GetMouseButton(0)) suppressFireUntilRelease = false;
                    if (fireController != null) fireController.CancelTrigger();
                    return;
                }
                if (!InventoryMenuController.IsOpen && Input.GetKeyDown(KeyCode.R) && activeItem?.Definition?.UsesModularAmmo == true)
                {
                    if (fireController != null) fireController.CancelTrigger();
                    MagazineTransactions.TryReload(inventory, activeItem);
                    return;
                }
            }

            if (!aimController.IsAiming || weapon == null || muzzle == null)
            {
                if (fireController != null) fireController.CancelTrigger();
                return;
            }

            if (fireController != null && fireController.isActiveAndEnabled)
                fireController.TickTrigger(inputReader.FirePressed, inputReader.FireHeld, fireAction);
            else if (inputReader.FirePressed)
                TryShoot();
        }

        private void SyncInventoryWeapon()
        {
            ItemInstance primary = inventory.Equipment.GetItem(EquipmentSlotType.PrimaryWeapon);
            ItemInstance secondary = inventory.Equipment.GetItem(EquipmentSlotType.SecondaryWeapon);

            if (!ReferenceEquals(primary, cachedPrimary) || !ReferenceEquals(secondary, cachedSecondary))
            {
                cachedPrimary = primary;
                cachedSecondary = secondary;
                removedItems.Clear();
                foreach (var pair in equippedModels)
                    if (!ReferenceEquals(pair.Key, primary) && !ReferenceEquals(pair.Key, secondary))
                        removedItems.Add(pair.Key);

                foreach (ItemInstance removed in removedItems)
                {
                    GameObject model = equippedModels[removed];
                    if (model != null)
                    {
                        model.SetActive(false);
                        Destroy(model);
                    }
                    equippedModels.Remove(removed);
                }
            }

            ItemInstance selected = inventory.SelectedWeaponSlot == 1 ? primary : secondary;
            if (ReferenceEquals(selected, activeItem)) return;

            if (activeModel != null) activeModel.SetActive(false);
            ClearWeapon();
            activeItem = selected;
            if (selected?.Definition == null) return;

            GameObject prefab = selected.Definition.EquippedPrefab;
            if (prefab == null)
            {
                Debug.LogWarning("[PlayerShooter] Missing equipped prefab: " + selected.Definition.DisplayName, this);
                return;
            }

            if (!equippedModels.TryGetValue(selected, out GameObject modelInstance) || modelInstance == null)
            {
                modelInstance = Instantiate(prefab, weaponSocket, false);
                modelInstance.transform.localPosition = Vector3.zero;
                // Preserve the model's authored rotation and scale, including the tested Vector9.
                foreach (Collider collider in modelInstance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                equippedModels[selected] = modelInstance;
            }

            activeModel = modelInstance;
            activeModel.SetActive(true);
            weapon = activeModel.GetComponentInChildren<ProjectileWeapon>();
            muzzle = FindMuzzle(activeModel);
            fireController = weapon != null ? weapon.GetComponent<WeaponFireController>() : null;
            gunshotEmitter = activeModel.GetComponentInChildren<GunshotEmitter>();
            impulseSource = activeModel.GetComponentInChildren<CinemachineImpulseSource>();

            if (weapon == null || muzzle == null)
                Debug.LogWarning("[PlayerShooter] Weapon or Muzzle missing: " + selected.Definition.DisplayName, this);
        }

        private static Transform FindMuzzle(GameObject root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == "Muzzle") return child;
            return null;
        }

        private void ClearWeapon()
        {
            if (fireController != null) fireController.CancelTrigger();
            weapon = null;
            muzzle = null;
            gunshotEmitter = null;
            impulseSource = null;
            fireController = null;
            activeModel = null;
            if (aimController != null) aimController.ClearRecoil();
        }

        private bool TryShoot()
        {
            if (weapon == null || muzzle == null || !weapon.isActiveAndEnabled) return false;
            bool modular = activeItem?.Definition?.UsesModularAmmo == true;
            ItemDefinition round = modular ? activeItem.Magazine?.NextRound : null;
            bool useTestAmmo = !modular && fireController != null && fireController.isActiveAndEnabled && fireController.UnlimitedTestAmmo;
            if (modular ? round == null : !useTestAmmo && !ammo.HasAmmo) return false;

            Vector3 direction = aimController.GetShotDirection(muzzle.position);
            Vector3 origin = muzzle.position + direction * 0.05f;
            if (!weapon.Fire(origin, direction, transform, round != null ? (float?)round.AmmoDamage : null, round?.AmmoPenetration ?? 0f)) return false;

            if (modular) activeItem.Magazine.ConsumeRound();
            else if (!useTestAmmo) ammo.UseAmmo();
            if (gunshotEmitter != null) gunshotEmitter.Emit(muzzle.position);
            if (impulseSource != null) impulseSource.GenerateImpulseWithForce(shakeForce);
            if (fireController != null && fireController.isActiveAndEnabled)
                aimController.ApplyRecoil(fireController.GetRecoilKick(), fireController.MaxRecoilOffset, fireController.RecoveryTime);

            return true;
        }

        private void OnDisable()
        {
            medical?.Cancel();
            if (activeModel != null) activeModel.SetActive(true);
            if (fireController != null) fireController.CancelTrigger();
        }
    }
}
