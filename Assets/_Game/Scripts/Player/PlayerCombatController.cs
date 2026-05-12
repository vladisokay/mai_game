using UnityEngine;

namespace MaiGame
{
    public sealed class PlayerCombatController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform combatOrigin;
        [SerializeField] private PlayerSpeedTracker speedTracker;
        [SerializeField] private PlayerViewmodelAnimator viewmodelAnimator;
        [SerializeField] private GameUiController gameUiController;

        [Header("Hitscan")]
        [SerializeField] private float hitscanRange = 90f;
        [SerializeField] private float hitscanBaseDamage = 18f;
        [SerializeField] private float hitscanBaseKnockback = 8f;
        [SerializeField] private LayerMask hitscanMask = ~0;

        [Header("Impact")]
        [SerializeField] private float impactRange = 3.1f;
        [SerializeField] private float impactRadius = 1.15f;
        [SerializeField] private float impactBaseDamage = 28f;
        [SerializeField] private float impactBaseKnockback = 16f;
        [SerializeField] private LayerMask impactMask = ~0;

        [Header("Speed Scaling")]
        [SerializeField] private float speedReference = 13.5f;
        [SerializeField] private float bonusDamageAtReferenceSpeed = 16f;
        [SerializeField] private float bonusKnockbackAtReferenceSpeed = 18f;

        private readonly Collider[] impactHits = new Collider[12];

        private void Awake()
        {
            if (speedTracker == null)
            {
                speedTracker = GetComponent<PlayerSpeedTracker>();
            }

            if (viewmodelAnimator == null)
            {
                viewmodelAnimator = GetComponentInChildren<PlayerViewmodelAnimator>();
            }

            if (gameUiController == null)
            {
                gameUiController = FindFirstObjectByType<GameUiController>();
            }
        }

        private void Update()
        {
            if (combatOrigin == null)
            {
                return;
            }

            if (gameUiController != null && gameUiController.BlocksGameplayInput)
            {
                return;
            }

            if (Input.GetButtonDown("Fire1"))
            {
                FirePrimary();
            }

            if (Input.GetButtonDown("Fire2"))
            {
                FireImpact();
            }
        }

        private void FirePrimary()
        {
            viewmodelAnimator?.PlayPrimaryFire();
            GameAudioController.Instance?.PlayPrimaryFire(speedTracker != null ? Mathf.Clamp01(speedTracker.NormalizedSpeed) : 0f);

            var origin = combatOrigin.position;
            var direction = combatOrigin.forward;

            if (!Physics.Raycast(origin, direction, out var hit, hitscanRange, hitscanMask, QueryTriggerInteraction.Ignore))
            {
                return;
            }

            var hitReceiver = hit.collider.GetComponentInParent<IHitReceiver>();
            if (hitReceiver == null)
            {
                return;
            }

            var hitData = CreateHitData(
                origin,
                hit.point,
                direction,
                hitscanBaseDamage,
                hitscanBaseKnockback,
                false);

            hitReceiver.ReceiveHit(hitData);
        }

        private void FireImpact()
        {
            viewmodelAnimator?.PlayImpact();
            GameAudioController.Instance?.PlayImpact(speedTracker != null ? Mathf.Clamp01(speedTracker.NormalizedSpeed) : 0f);

            var origin = combatOrigin.position;
            var sphereCenter = origin + combatOrigin.forward * impactRange;
            var hitCount = Physics.OverlapSphereNonAlloc(
                sphereCenter,
                impactRadius,
                impactHits,
                impactMask,
                QueryTriggerInteraction.Ignore);

            if (hitCount <= 0)
            {
                return;
            }

            IHitReceiver bestReceiver = null;
            float bestScore = float.MinValue;
            Collider bestCollider = null;

            for (var i = 0; i < hitCount; i++)
            {
                var candidate = impactHits[i];
                if (candidate == null)
                {
                    continue;
                }

                var receiver = candidate.GetComponentInParent<IHitReceiver>();
                if (receiver == null)
                {
                    continue;
                }

                var toTarget = candidate.bounds.center - origin;
                var score = Vector3.Dot(combatOrigin.forward, toTarget.normalized);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestReceiver = receiver;
                    bestCollider = candidate;
                }
            }

            if (bestReceiver == null || bestCollider == null)
            {
                return;
            }

            var direction = (bestCollider.bounds.center - origin).normalized;
            var hitData = CreateHitData(
                origin,
                bestCollider.ClosestPoint(origin),
                direction,
                impactBaseDamage,
                impactBaseKnockback,
                true);

            bestReceiver.ReceiveHit(hitData);
        }

        private CombatHitData CreateHitData(
            Vector3 origin,
            Vector3 hitPoint,
            Vector3 direction,
            float baseDamage,
            float baseKnockback,
            bool isMelee)
        {
            var speedFactor = speedTracker != null && speedReference > 0.01f
                ? Mathf.Clamp01(speedTracker.CurrentPlanarSpeed / speedReference)
                : 0f;

            var damage = baseDamage + (bonusDamageAtReferenceSpeed * speedFactor);
            var knockback = baseKnockback + (bonusKnockbackAtReferenceSpeed * speedFactor);

            return new CombatHitData(
                gameObject,
                origin,
                hitPoint,
                direction.normalized,
                damage,
                knockback,
                isMelee);
        }
    }
}

