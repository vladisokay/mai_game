using UnityEngine;

namespace MaiGame
{
    public sealed class EnemyHealth : MonoBehaviour, IHitReceiver, IHealthProvider
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private EnemyMotor enemyMotor;
        [SerializeField] private EnemyAssetVisualBinder assetVisualBinder;

        private float currentHealth;
        private bool isDead;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => isDead;

        private void Awake()
        {
            currentHealth = maxHealth;

            if (enemyMotor == null)
            {
                enemyMotor = GetComponent<EnemyMotor>();
            }

            if (assetVisualBinder == null)
            {
                assetVisualBinder = GetComponentInChildren<EnemyAssetVisualBinder>(true);
            }
        }

        public void ResetState()
        {
            currentHealth = maxHealth;
            isDead = false;
            gameObject.SetActive(true);
        }

        public void ReceiveHit(CombatHitData hitData)
        {
            if (isDead)
            {
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - hitData.Damage);
            assetVisualBinder?.NotifyHit();
            GameAudioController.Instance?.PlayEnemyHit(transform.position, maxHealth > 0.01f ? hitData.Damage / maxHealth : 0f);

            if (enemyMotor != null)
            {
                enemyMotor.ApplyKnockback(hitData);
            }

            if (currentHealth <= 0f)
            {
                isDead = true;
                GameAudioController.Instance?.PlayEnemyDeath(transform.position);
                gameObject.SetActive(false);
            }
        }
    }
}

