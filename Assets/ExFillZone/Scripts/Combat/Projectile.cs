using UnityEngine;

namespace ExFillZone.Gameplay.Combat
{
    public sealed class Projectile : MonoBehaviour
    {
        private Vector3 direction;
        private float damage;
        private float protectionBypass;
        private float speed;
        private float radius;
        private float destroyTime;
        private LayerMask hitMask;
        private bool hasHit;
        private Transform owner;
        private readonly RaycastHit[] hitBuffer = new RaycastHit[8];

        public void Initialize(Vector3 shootDirection, float projectileDamage, float projectileSpeed, float lifetime, float hitRadius, LayerMask mask, Transform projectileOwner = null, float projectileProtectionBypass = 0f)
        {
            owner = projectileOwner;
            direction = shootDirection.normalized;
            damage = projectileDamage;
            protectionBypass = Mathf.Clamp01(projectileProtectionBypass);
            speed = projectileSpeed;
            radius = hitRadius;
            hitMask = mask.value & ~ExFillZone.Gameplay.Inventory.WorldItem.GroundLayerMask;
            destroyTime = Time.time + lifetime;

            transform.rotation = Quaternion.LookRotation(direction);
        }

        private void Update()
        {
            if (hasHit) return;

            float distance = speed * Time.deltaTime;

            if (TryFindHit(distance, out RaycastHit hit))
            {
                Hit(hit);
                return;
            }

            transform.position += direction * distance;

            if (Time.time >= destroyTime) Destroy(gameObject);
        }

        private bool TryFindHit(float distance, out RaycastHit nearest)
        {
            nearest = default;
            if (distance <= 0f) return false;

            int count = Physics.SphereCastNonAlloc(transform.position, radius, direction, hitBuffer, distance, hitMask, QueryTriggerInteraction.Ignore);
            // NonAlloc results are not ordered. If full, use all hits to avoid missing a nearer valid collider.
            RaycastHit[] hits = hitBuffer;
            if (count == hitBuffer.Length)
            {
                hits = Physics.SphereCastAll(transform.position, radius, direction, distance, hitMask, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }

            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null) continue;
                Transform candidate = hit.collider.transform;
                if (candidate == transform || candidate.IsChildOf(transform)) continue;
                if (owner != null && (candidate == owner || candidate.IsChildOf(owner))) continue;
                if (hit.distance >= nearestDistance) continue;
                nearestDistance = hit.distance;
                nearest = hit;
            }

            return nearest.collider != null;
        }

        private void Hit(RaycastHit hit)
        {
            hasHit = true;
            transform.position = hit.point;

            Damageable damageable = hit.collider.GetComponentInParent<Damageable>();
            if (damageable != null) damageable.TakeProjectileDamage(damage, protectionBypass);

            Destroy(gameObject);
        }
    }
}