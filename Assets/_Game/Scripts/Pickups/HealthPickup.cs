using UnityEngine;

namespace MaiGame
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class HealthPickup : MonoBehaviour
    {
        [SerializeField] private float healAmount = 35f;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float bobAmplitude = 0.18f;
        [SerializeField] private float bobFrequency = 2.4f;
        [SerializeField] private float spinSpeed = 90f;

        private Vector3 baseLocalPosition;

        private void Awake()
        {
            if (visualRoot == null)
            {
                visualRoot = transform;
            }

            baseLocalPosition = visualRoot.localPosition;

            var trigger = GetComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.7f;
        }

        private void Update()
        {
            if (visualRoot == null)
            {
                return;
            }

            var bob = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            visualRoot.localPosition = baseLocalPosition + new Vector3(0f, bob, 0f);
            visualRoot.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
        }

        public void Configure(float newHealAmount)
        {
            healAmount = newHealAmount;
        }

        private void OnTriggerEnter(Collider other)
        {
            var playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || playerHealth.IsDead)
            {
                return;
            }

            if (!playerHealth.TryHeal(healAmount))
            {
                return;
            }

            Destroy(gameObject);
        }
    }
}

