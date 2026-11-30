using System;
using ExFillZone.AI.Shared.Stimuli;
using ExFillZone.Gameplay.Combat;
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
        [SerializeField] 
        private ProjectileWeapon weapon;

        [SerializeField]
        private Transform muzzle;

        [SerializeField]
        private GunshotEmitter gunshotEmitter;

        private PlayerInputReader inputReader;
        private PlayerAimController aimController;
        private PlayerAmmo ammo;
        private WeaponFireController fireController;
        private Func<bool> fireAction;

        [Header("Camera Feedback")]
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField, Min(0f)] private float shakeForce = 0.15f;

        private void Awake()
        {
            inputReader = GetComponent<PlayerInputReader>();

            aimController = GetComponent<PlayerAimController>();

            ammo = GetComponent<PlayerAmmo>();

            if (weapon == null)
            {
                weapon = GetComponentInChildren<ProjectileWeapon>();
            }

            if (weapon != null) fireController = weapon.GetComponent<WeaponFireController>();
            fireAction = TryShoot;

            if (impulseSource == null)
            {
                impulseSource = GetComponentInChildren<CinemachineImpulseSource>();
            }

            if (muzzle == null && weapon != null)
            {
                muzzle = weapon.transform;
            }

            if (gunshotEmitter == null)
            {
                gunshotEmitter = GetComponentInChildren<GunshotEmitter>();
            }

            if (weapon == null || muzzle == null || gunshotEmitter == null)
            {
                Debug.LogError("PlayerShooter necesita Weapon, Muzzle y GunshotEmitter.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (!aimController.IsAiming)
            {
                fireController?.CancelTrigger();
                return;
            }

            if (fireController != null && fireController.isActiveAndEnabled)
                fireController.TickTrigger(inputReader.FirePressed, inputReader.FireHeld, fireAction);
            else if (inputReader.FirePressed)
                TryShoot();
        }

        private bool TryShoot()
        {
            bool useTestAmmo = fireController != null && fireController.isActiveAndEnabled && fireController.UnlimitedTestAmmo;
            if (!useTestAmmo && !ammo.HasAmmo) return false;

            Vector3 direction = aimController.GetShotDirection(muzzle.position);
            Vector3 origin = muzzle.position + direction * 0.05f;

            if (!weapon.Fire(origin, direction)) return false;

            if (!useTestAmmo) ammo.UseAmmo();

            gunshotEmitter?.Emit(muzzle.position);
            impulseSource?.GenerateImpulseWithForce(shakeForce);

            if (fireController != null && fireController.isActiveAndEnabled)
                aimController.ApplyRecoil(fireController.GetRecoilKick(), fireController.MaxRecoilOffset, fireController.RecoveryTime);

            return true;
        }

        private void OnDisable()
        {
            fireController?.CancelTrigger();
        }
    }
}
