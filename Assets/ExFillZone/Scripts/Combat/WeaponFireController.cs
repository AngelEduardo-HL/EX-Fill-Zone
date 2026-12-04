using System;
using UnityEngine;

namespace ExFillZone.Gameplay.Combat
{
    public enum WeaponFireMode
    {
        Single,
        Burst,
        Automatic
    }

    // Optional reusable firing policy. ProjectileWeapon still handles projectile creation.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ProjectileWeapon))]
    public sealed class WeaponFireController : MonoBehaviour
    {
        [Header("Fire Mode")]
        [SerializeField] private WeaponFireMode fireMode = WeaponFireMode.Automatic;
        [SerializeField, Min(0.1f)] private float shotsPerSecond = 6f;
        [SerializeField, Min(1)] private int shotsPerBurst = 3;
        [SerializeField, Min(0f)] private float timeBetweenBursts = 0.4f;
        [SerializeField] private bool repeatBurstWhileHeld;

        [Header("Screen Recoil (reference pixels at 1080p)")]
        [SerializeField] private float horizontalRecoil = 5f;
        [SerializeField] private float verticalRecoil = 14f;
        [SerializeField] private bool randomizeHorizontal = true;
        [SerializeField, Min(0f)] private float maxRecoilOffset = 150f;
        [SerializeField, Min(0.01f)] private float recoveryTime = 0.5f;

        [Header("Prototype Only")]
        [Tooltip("Temporarily bypass PlayerAmmo so the firing modes can be tested. Remove when magazines are connected.")]
        [SerializeField] private bool unlimitedTestAmmo = true;

        private float nextShotTime;
        private int burstRemaining;
        private WeaponFireMode previousMode;

        public WeaponFireMode FireMode => fireMode;
        public float MaxRecoilOffset => Mathf.Max(0f, maxRecoilOffset);
        public float RecoveryTime => Mathf.Max(0.01f, recoveryTime);
        public bool UnlimitedTestAmmo => unlimitedTestAmmo;

        public Vector2 GetRecoilKick()
        {
            float x = randomizeHorizontal
                ? UnityEngine.Random.Range(-Mathf.Abs(horizontalRecoil), Mathf.Abs(horizontalRecoil))
                : horizontalRecoil;

            return new Vector2(x, verticalRecoil);
        }

        public void TickTrigger(bool pressed, bool held, Func<bool> tryFire)
        {
            if (tryFire == null || !isActiveAndEnabled) return;

            if (previousMode != fireMode)
            {
                burstRemaining = 0;
                previousMode = fireMode;
            }

            float now = Time.time;
            if (now < nextShotTime) return;

            float interval = 1f / Mathf.Max(0.1f, shotsPerSecond);

            if (fireMode == WeaponFireMode.Burst)
            {
                if (burstRemaining <= 0)
                {
                    if (!pressed && !(repeatBurstWhileHeld && held)) return;
                    burstRemaining = Mathf.Max(1, shotsPerBurst);
                }

                if (!tryFire())
                {
                    burstRemaining = 0;
                    nextShotTime = now + Mathf.Max(interval, timeBetweenBursts);
                    return;
                }

                burstRemaining--;
                nextShotTime = now + (burstRemaining > 0 ? interval : Mathf.Max(interval, timeBetweenBursts));
                return;
            }

            bool wantsShot = fireMode == WeaponFireMode.Single ? pressed : held;
            if (!wantsShot) return;

            // At most one projectile per tick: no backlog of shots after a frame hitch.
            tryFire();
            nextShotTime = now + interval;
        }

        public void CancelTrigger()
        {
            burstRemaining = 0;
        }

        private void OnDisable()
        {
            CancelTrigger();
        }
    }
}
