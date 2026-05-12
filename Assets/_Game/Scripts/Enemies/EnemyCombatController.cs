using UnityEngine;

namespace MaiGame
{
    public sealed class EnemyCombatController : MonoBehaviour
    {
        [SerializeField] private EnemyMotor enemyMotor;
        [SerializeField] private PlayerHealth targetHealth;
        [SerializeField] private float attackRange = 1.8f;
        [SerializeField] private float attackCooldown = 1f;
        [SerializeField] private float attackDamage = 12f;

        private float cooldownRemaining;

        public float AttackRange => attackRange;
        public bool IsAttackReady => cooldownRemaining <= 0f;

        private void Awake()
        {
            if (enemyMotor == null)
            {
                enemyMotor = GetComponent<EnemyMotor>();
            }

            if (targetHealth == null && enemyMotor != null && enemyMotor.Target != null)
            {
                targetHealth = enemyMotor.Target.GetComponent<PlayerHealth>();
            }
        }

        private void Update()
        {
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining -= Time.deltaTime;
            }
        }

        public void ResetState()
        {
            cooldownRemaining = 0f;
        }

        public bool TryAttackTarget()
        {
            if (enemyMotor == null || !IsAttackReady)
            {
                return false;
            }

            var target = enemyMotor.Target;
            if (target == null)
            {
                return false;
            }

            var distance = Vector3.Distance(transform.position, target.position);
            if (distance > attackRange)
            {
                return false;
            }

            if (targetHealth == null)
            {
                targetHealth = target.GetComponent<PlayerHealth>();
            }

            cooldownRemaining = attackCooldown;
            if (targetHealth != null)
            {
                targetHealth.ApplyDamage(attackDamage);
            }

            GameAudioController.Instance?.PlayEnemyAttack(transform.position);

            return true;
        }
    }
}

