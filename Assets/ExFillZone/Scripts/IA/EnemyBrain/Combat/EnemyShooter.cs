using ExFillZone.Gameplay.Combat;
using ExFillZone.Gameplay.Enemies;
using ExFillZone.Gameplay.Inventory;
using UnityEngine;

namespace ExFillZone.AI.Enemy.Combat
{
    public sealed class EnemyShooter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ProjectileWeapon weapon;
        [SerializeField] private Transform muzzle;

        [Header("Shooting")]
        [SerializeField, Min(0.1f)] private float shootRange = 12f;
        [SerializeField, Min(0.1f)] private float stopRange = 5f;
        [SerializeField, Min(0.05f)] private float shootCooldown = 0.75f;
        [SerializeField, Min(0f)] private float turnSpeed = 360f;

        [Header("Modular loadout")]
        [SerializeField] private Transform weaponSocket;
        [SerializeField, Min(0.1f)] private float reloadDuration = 2f;
        [SerializeField, Min(0f)] private float enemyAmmoDamageMultiplier = 0.25f;
        [SerializeField] private bool logAmmoChanges;

        private float nextShotTime;
        private EnemyLoadoutGenerator loadout;
        private CharacterInventory inventory;
        private ItemInstance activeItem;
        private GameObject activeModel;
        private ItemInstance reloadingItem;
        private float reloadUntil;
        private bool initializedLoadout;

        public bool IsReloading => reloadingItem != null;
        public int CurrentAmmo => activeItem?.Magazine?.RoundCount ?? 0;
        public ItemInstance ActiveItem => activeItem;

        public float ShootRange => shootRange;
        public float StopRange => stopRange;

        private void Awake()
        {
            if (weapon == null) weapon = GetComponentInChildren<ProjectileWeapon>();
            if (muzzle == null && weapon != null) muzzle = weapon.transform;
            loadout = GetComponent<EnemyLoadoutGenerator>();
            inventory = GetComponent<CharacterInventory>();
            if (weaponSocket == null) weaponSocket = transform.Find("WeaponSocket");
        }

        private void Update()
        {
            if (loadout == null) return;
            SyncLoadout();
            if (reloadingItem == null || Time.time < reloadUntil) return;

            ItemInstance item = reloadingItem;
            reloadingItem = null;
            if (ReferenceEquals(item, activeItem) && MagazineTransactions.TryReload(inventory, item))
            {
                nextShotTime = Mathf.Max(nextShotTime, Time.time);
                if (logAmmoChanges) Debug.Log($"[EnemyAmmo] {name}: reloaded {CurrentAmmo}/{item.Magazine.Definition.MagazineCapacity}", this);
            }

            SyncLoadout();
        }

        public bool HasCombatWeapon()
        {
            if (loadout == null) return weapon != null && muzzle != null;
            SyncLoadout();
            return weapon != null && muzzle != null && HasSupply(activeItem);
        }

        private bool HasSupply(ItemInstance item)
        {
            if (item?.Definition == null || item.Definition.EquippedPrefab == null || !item.Definition.UsesModularAmmo) return false;
            return item.Magazine?.NextRound != null || MagazineTransactions.CanReload(inventory, item);
        }

        private void SyncLoadout()
        {
            if (loadout == null || !loadout.IsGenerated || inventory == null) return;

            if (!initializedLoadout)
            {
                initializedLoadout = true;
                if (weapon != null && weaponSocket != null && weapon.transform.IsChildOf(weaponSocket))
                {
                    Transform original = weapon.transform;
                    while (original.parent != weaponSocket && original.parent != null) original = original.parent;
                    if (original != weaponSocket)
                    {
                        original.gameObject.SetActive(false);
                        Destroy(original.gameObject);
                    }
                }
                weapon = null;
                muzzle = null;

                if (weaponSocket == null)
                {
                    Debug.LogWarning("[EnemyAmmo] Missing WeaponSocket on " + name, this);
                    return;
                }
            }
            if (weaponSocket == null) return;

            ItemInstance primary = inventory.Equipment.GetItem(EquipmentSlotType.PrimaryWeapon);
            ItemInstance secondary = inventory.Equipment.GetItem(EquipmentSlotType.SecondaryWeapon);

            bool activeEquipped = activeItem != null &&
                (ReferenceEquals(activeItem, primary) || ReferenceEquals(activeItem, secondary));

            if (activeEquipped && (IsReloading || HasSupply(activeItem))) return;

            ItemInstance selected = HasSupply(primary) ? primary :
                HasSupply(secondary) ? secondary :
                activeEquipped ? activeItem : primary ?? secondary;

            if (ReferenceEquals(selected, activeItem)) return;

            reloadingItem = null;
            if (activeModel != null)
            {
                activeModel.SetActive(false);
                Destroy(activeModel);
            }

            activeModel = null;
            weapon = null;
            muzzle = null;
            activeItem = selected;
            if (selected?.Definition?.EquippedPrefab == null) return;

            activeModel = Instantiate(selected.Definition.EquippedPrefab, weaponSocket, false);
            activeModel.transform.localPosition = Vector3.zero;
            foreach (Collider collider in activeModel.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            weapon = activeModel.GetComponentInChildren<ProjectileWeapon>();

            foreach (Transform child in activeModel.GetComponentsInChildren<Transform>(true))
            {
                if (child.name != "Muzzle") continue;
                muzzle = child;
                break;
            }

            if (weapon == null || muzzle == null)
                Debug.LogWarning("[EnemyAmmo] Weapon or Muzzle missing: " + selected.Definition.DisplayName, this);
            else if (logAmmoChanges)
                Debug.Log($"[EnemyAmmo] {name}: equipped {selected.Definition.DisplayName} ({CurrentAmmo} rounds)", this);
        }

        public bool IsInRange(Transform target)
        {
            if (target == null) return false;

            Vector3 difference = target.position - transform.position;
            difference.y = 0f;

            return difference.sqrMagnitude <= shootRange * shootRange;
        }

        public bool IsInStopRange(Transform target)
        {
            if (target == null) return false;

            Vector3 difference = target.position - transform.position;
            difference.y = 0f;

            return difference.sqrMagnitude <= stopRange * stopRange;
        }

        public void FaceTarget(Transform target)
        {
            if (target == null) return;

            Vector3 direction = target.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        public void TryShoot(Transform target)
        {
            if (target == null) return;
            bool modular = loadout != null;
            if (modular)
            {
                if (!loadout.IsGenerated) return;
                SyncLoadout();
            }

            if (weapon == null || muzzle == null || IsReloading || Time.time < nextShotTime) return;

            ItemDefinition round = modular ? activeItem?.Magazine?.NextRound : null;
            if (modular && round == null)
            {
                if (MagazineTransactions.CanReload(inventory, activeItem))
                {
                    reloadingItem = activeItem;
                    reloadUntil = Time.time + Mathf.Max(0.1f, reloadDuration);
                    if (logAmmoChanges) Debug.Log($"[EnemyAmmo] {name}: reloading {activeItem.Definition.DisplayName}", this);
                }
                return;
            }

            Vector3 targetPosition = target.position + Vector3.up * 0.5f;
            Vector3 direction = (targetPosition - muzzle.position).normalized;

            nextShotTime = Time.time + shootCooldown;
            float? damage = round != null ? (float?)(round.AmmoDamage * enemyAmmoDamageMultiplier) : null;
            if (!weapon.Fire(muzzle.position + direction * 0.05f, direction, transform, damage, round?.AmmoPenetration ?? 0f)) return;
            if (modular) activeItem.Magazine.ConsumeRound();
        }
    }
}