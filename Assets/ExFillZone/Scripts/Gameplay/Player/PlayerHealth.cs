using ExFillZone.Gameplay.Combat;
using ExFillZone.Gameplay.Inventory;
using ExFillZone.Gameplay.GameFlow;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;

namespace ExFillZone.Gameplay.Player
{
    public sealed class PlayerHealth : Damageable
    {
        [Header("Health")]
        [SerializeField, Min(1f)]
        private float maxHealth = 100f;

        [Header("Game Over")]
        [SerializeField]
        private string defeatScene = "Defeat";

        private CharacterInventory inventory;
        private float currentHealth;
        private bool isDead;
        private sealed class Regeneration
        {
            public float Remaining;
            public float Seconds;
        }
        private readonly List<Regeneration> regeneration = new List<Regeneration>();
        public bool IsDead => isDead;
        public bool IsFull => currentHealth >= maxHealth - 0.001f;
        public bool IsRegenerating => regeneration.Count > 0;

        public void Heal(float amount)
        {
            if (isDead || amount <= 0f) return;
            float next = Mathf.Min(maxHealth, currentHealth + amount);
            if (next == currentHealth) return;
            currentHealth = next;
            HealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void ApplyMedicalHealing(float amount, float seconds)
        {
            if (isDead || amount <= 0f) return;
            if (seconds <= 0f) { Heal(amount); return; }
            regeneration.Add(new Regeneration { Remaining = amount, Seconds = seconds });
        }

        private void Update()
        {
            if (isDead) return;
            for (int i = regeneration.Count - 1; i >= 0; i--)
            {
                Regeneration effect = regeneration[i];
                float step = Mathf.Min(Time.deltaTime, effect.Seconds);
                float amount = effect.Seconds > 0f ? effect.Remaining * step / effect.Seconds : effect.Remaining;
                effect.Remaining -= amount;
                effect.Seconds -= step;
                Heal(amount);
                if (effect.Seconds <= 0.0001f) regeneration.RemoveAt(i);
            }
        }

        public float CurrentHealth =>
            currentHealth;

        public float MaxHealth =>
            maxHealth;



        private void Awake()
        {
            currentHealth = maxHealth;
            inventory = GetComponent<CharacterInventory>();
        }

        public event Action<float, float> HealthChanged;

        public float NormalizedHealth =>
            maxHealth > 0f
                ? currentHealth / maxHealth
                : 0f;

        public void BindInventory(CharacterInventory character)
        {
            if (character != null) inventory = character;
        }

        public override void TakeProjectileDamage(float damage, float protectionBypass)
        {
            if (isDead || PlaytestLeaderboard.HasCaptured || damage <= 0f) return;
            float resolved = inventory != null ? inventory.Equipment.ResolveProjectileDamage(damage, protectionBypass) : damage;
            TakeDamage(resolved);
        }

        public override void TakeDamage(float damage)
        {
            if (isDead || PlaytestLeaderboard.HasCaptured || damage <= 0f)
            {
                return;
            }

            currentHealth -= damage;

            currentHealth = Mathf.Max(
                currentHealth,
                0f
            );
            HealthChanged?.Invoke(
                currentHealth,
                maxHealth
);

            Debug.Log(
                $"Vida: {currentHealth}/{maxHealth}"
            );

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;

            SceneManager.LoadScene(
                defeatScene
            );
        }
    }
}