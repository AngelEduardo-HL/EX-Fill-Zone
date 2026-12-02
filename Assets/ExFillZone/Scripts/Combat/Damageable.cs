using UnityEngine;

namespace ExFillZone.Gameplay.Combat
{
    public abstract class Damageable : MonoBehaviour
    {
        public abstract void TakeDamage(float damage);

        // Non-projectile damage and targets without an armor inventory retain their existing behavior.
        public virtual void TakeProjectileDamage(float damage, float protectionBypass)
        {
            TakeDamage(damage);
        }
    }
}