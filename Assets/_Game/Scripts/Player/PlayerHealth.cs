using UnityEngine;

namespace MaiGame
{
    public sealed class PlayerHealth : MonoBehaviour, IHealthProvider
    {
        [SerializeField] private float maxHealth = 100f;

        private float currentHealth;
        private bool isDead;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => isDead;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        public void ResetState()
        {
            currentHealth = maxHealth;
            isDead = false;
        }

        public void ApplyDamage(float damage)
        {
            if (isDead)
            {
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - damage);
            GameAudioController.Instance?.PlayPlayerHurt(maxHealth > 0.01f ? currentHealth / maxHealth : 0f);
            if (currentHealth <= 0f)
            {
                isDead = true;
                GameAudioController.Instance?.PlayPlayerDeath();
            }
        }

        public bool TryHeal(float healAmount)
        {
            if (isDead || healAmount <= 0f || currentHealth >= maxHealth)
            {
                return false;
            }

            currentHealth = Mathf.Min(maxHealth, currentHealth + healAmount);
            return true;
        }
    }
}

