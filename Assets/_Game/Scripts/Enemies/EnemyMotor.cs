using UnityEngine;

namespace MaiGame
{
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class EnemyMotor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform target;
        [SerializeField] private EnemyCombatController combatController;
        [SerializeField] private EnemyHealth health;

        [Header("Chase")]
        [SerializeField] private float moveSpeed = 5.5f;
        [SerializeField] private float turnSpeed = 540f;
        [SerializeField] private float stopDistance = 1.35f;

        [Header("Knockback")]
        [SerializeField] private float knockbackDecay = 26f;
        [SerializeField] private float recoveryDelay = 0.22f;
        [SerializeField] private float wallCollisionSpeedThreshold = 7f;
        [SerializeField] private float wallCollisionDamageMultiplier = 1.15f;
        [SerializeField] private LayerMask wallMask;
        [SerializeField] private float collisionSkin = 0.04f;

        private readonly Collider[] overlapHits = new Collider[12];
        private CapsuleCollider capsuleCollider;
        private Vector3 knockbackVelocity;
        private float recoveryTimer;
        private bool isRecovering;

        public Transform Target => target;
        public bool IsRecovering => isRecovering;
        public float MoveSpeed => moveSpeed;

        private void Awake()
        {
            capsuleCollider = GetComponent<CapsuleCollider>();

            if (combatController == null)
            {
                combatController = GetComponent<EnemyCombatController>();
            }

            if (health == null)
            {
                health = GetComponent<EnemyHealth>();
            }

            if (target == null)
            {
                var player = GameObject.Find("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }
        }

        private void Update()
        {
            if (health != null && health.IsDead)
            {
                return;
            }

            ResolveEnvironmentOverlap();

            if (isRecovering)
            {
                UpdateRecovery();
                return;
            }

            if (target == null)
            {
                return;
            }

            if (combatController != null && combatController.TryAttackTarget())
            {
                return;
            }

            ChaseTarget();
        }

        public void ApplyKnockback(CombatHitData hitData)
        {
            var direction = hitData.Direction;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = -transform.forward;
            }

            direction.Normalize();
            knockbackVelocity = direction * hitData.Knockback;
            recoveryTimer = recoveryDelay;
            isRecovering = true;
        }

        public void ResetState(Transform newTarget, Vector3 worldPosition)
        {
            target = newTarget;
            transform.position = worldPosition;
            knockbackVelocity = Vector3.zero;
            recoveryTimer = 0f;
            isRecovering = false;
        }

        private void UpdateRecovery()
        {
            var displacement = knockbackVelocity * Time.deltaTime;
            if (displacement.sqrMagnitude > 0f)
            {
                if (TryMove(displacement, true))
                {
                    knockbackVelocity = Vector3.zero;
                }
            }

            knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDecay * Time.deltaTime);
            recoveryTimer -= Time.deltaTime;

            if (recoveryTimer <= 0f && knockbackVelocity.sqrMagnitude <= 0.01f)
            {
                isRecovering = false;
                knockbackVelocity = Vector3.zero;
            }
        }

        private void ChaseTarget()
        {
            var toTarget = target.position - transform.position;
            toTarget.y = 0f;
            var distance = toTarget.magnitude;
            if (distance <= stopDistance)
            {
                FaceDirection(toTarget);
                return;
            }

            var moveDirection = toTarget / Mathf.Max(distance, 0.001f);
            TryMove(moveDirection * moveSpeed * Time.deltaTime, false);
            FaceDirection(moveDirection);
        }

        private bool TryMove(Vector3 displacement, bool applyWallImpactDamage)
        {
            if (displacement.sqrMagnitude <= 0.000001f)
            {
                return false;
            }

            var direction = displacement.normalized;
            var distance = displacement.magnitude;
            if (!CastCapsule(direction, distance, out var hit))
            {
                transform.position += displacement;
                return false;
            }

            var moveDistance = Mathf.Max(0f, hit.distance - collisionSkin);
            transform.position += direction * moveDistance;

            if (applyWallImpactDamage && knockbackVelocity.magnitude >= wallCollisionSpeedThreshold && health != null && !health.IsDead)
            {
                var wallDamage = knockbackVelocity.magnitude * wallCollisionDamageMultiplier;
                health.ReceiveHit(new CombatHitData(
                    gameObject,
                    transform.position,
                    hit.point,
                    -direction,
                    wallDamage,
                    0f,
                    false));
            }

            var remainingDistance = Mathf.Max(0f, distance - moveDistance);
            if (!applyWallImpactDamage && remainingDistance > 0.001f)
            {
                var slideDirection = Vector3.ProjectOnPlane(direction, hit.normal).normalized;
                if (slideDirection.sqrMagnitude > 0.001f && !CastCapsule(slideDirection, remainingDistance, out _))
                {
                    transform.position += slideDirection * remainingDistance;
                }
            }

            return true;
        }

        private bool CastCapsule(Vector3 direction, float distance, out RaycastHit hit)
        {
            EnsureCapsuleCollider();

            var worldCenter = transform.TransformPoint(capsuleCollider.center);
            var radius = Mathf.Max(0.05f, capsuleCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z));
            var scaledHeight = Mathf.Max(capsuleCollider.height * transform.lossyScale.y, radius * 2f);
            var halfHeight = Mathf.Max(radius, scaledHeight * 0.5f);
            var axis = transform.up;
            var pointOffset = Mathf.Max(0f, halfHeight - radius);
            var point1 = worldCenter + axis * pointOffset;
            var point2 = worldCenter - axis * pointOffset;

            return Physics.CapsuleCast(
                point1,
                point2,
                radius,
                direction,
                out hit,
                distance + collisionSkin,
                wallMask,
                QueryTriggerInteraction.Ignore);
        }

        private void ResolveEnvironmentOverlap()
        {
            EnsureCapsuleCollider();

            var overlapCount = Physics.OverlapCapsuleNonAlloc(
                GetCapsulePoint1(),
                GetCapsulePoint2(),
                GetCapsuleRadius(),
                overlapHits,
                wallMask,
                QueryTriggerInteraction.Ignore);

            if (overlapCount <= 0)
            {
                return;
            }

            var position = transform.position;
            for (var i = 0; i < overlapCount; i++)
            {
                var hitCollider = overlapHits[i];
                if (hitCollider == null || hitCollider.transform == transform)
                {
                    continue;
                }

                if (!Physics.ComputePenetration(
                    capsuleCollider,
                    position,
                    transform.rotation,
                    hitCollider,
                    hitCollider.transform.position,
                    hitCollider.transform.rotation,
                    out var direction,
                    out var distance))
                {
                    continue;
                }

                position += direction * (distance + collisionSkin);
            }

            transform.position = position;

            for (var i = 0; i < overlapHits.Length; i++)
            {
                overlapHits[i] = null;
            }
        }

        private Vector3 GetCapsulePoint1()
        {
            var worldCenter = transform.TransformPoint(capsuleCollider.center);
            var axis = transform.up;
            var pointOffset = GetCapsulePointOffset();
            return worldCenter + axis * pointOffset;
        }

        private Vector3 GetCapsulePoint2()
        {
            var worldCenter = transform.TransformPoint(capsuleCollider.center);
            var axis = transform.up;
            var pointOffset = GetCapsulePointOffset();
            return worldCenter - axis * pointOffset;
        }

        private float GetCapsuleRadius()
        {
            return Mathf.Max(0.05f, capsuleCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z));
        }

        private float GetCapsulePointOffset()
        {
            var radius = GetCapsuleRadius();
            var scaledHeight = Mathf.Max(capsuleCollider.height * transform.lossyScale.y, radius * 2f);
            var halfHeight = Mathf.Max(radius, scaledHeight * 0.5f);
            return Mathf.Max(0f, halfHeight - radius);
        }

        private void EnsureCapsuleCollider()
        {
            if (capsuleCollider == null)
            {
                capsuleCollider = GetComponent<CapsuleCollider>();
            }
        }

        private void FaceDirection(Vector3 direction)
        {
            if (direction.sqrMagnitude <= 0.001f)
            {
                return;
            }

            var targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }
}

