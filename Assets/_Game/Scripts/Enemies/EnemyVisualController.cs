using UnityEngine;

namespace MaiGame
{
    public sealed class EnemyVisualController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyMotor enemyMotor;
        [SerializeField] private EnemyHealth enemyHealth;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Renderer[] bodyRenderers;

        [Header("Animation")]
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobFrequency = 7f;
        [SerializeField] private float limbSwingAngle = 28f;
        [SerializeField] private float recoverLeanAngle = 18f;
        [SerializeField] private float hitFlashDuration = 0.12f;
        [SerializeField] private float lerpSpeed = 14f;

        private MaterialPropertyBlock propertyBlock;
        private Vector3 baseLocalPosition;
        private Vector3 baseLocalScale;
        private float moveSpeed01;
        private float hitFlashTimer;
        private Vector3 lastWorldPosition;
        private bool hasLastWorldPosition;

        private void Awake()
        {
            if (enemyMotor == null)
            {
                enemyMotor = GetComponentInParent<EnemyMotor>();
            }

            if (enemyHealth == null)
            {
                enemyHealth = GetComponentInParent<EnemyHealth>();
            }

            if (visualRoot == null)
            {
                visualRoot = transform;
            }

            propertyBlock = new MaterialPropertyBlock();
            baseLocalPosition = visualRoot.localPosition;
            baseLocalScale = visualRoot.localScale;
        }

        private void LateUpdate()
        {
            if (enemyHealth == null || enemyMotor == null || visualRoot == null)
            {
                return;
            }

            UpdateMotionState();
            AnimateBody();
            UpdateMaterials();
        }

        public void NotifyHit()
        {
            hitFlashTimer = hitFlashDuration;
        }

        private void UpdateMotionState()
        {
            var currentPosition = enemyMotor.transform.position;
            if (!hasLastWorldPosition)
            {
                lastWorldPosition = currentPosition;
                hasLastWorldPosition = true;
                moveSpeed01 = 0f;
                return;
            }

            var planarDelta = currentPosition - lastWorldPosition;
            planarDelta.y = 0f;

            var speed = planarDelta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            moveSpeed01 = Mathf.Clamp01(enemyMotor.MoveSpeed > 0.01f ? speed / enemyMotor.MoveSpeed : 0f);
            lastWorldPosition = currentPosition;
        }

        private void AnimateBody()
        {
            var bobPhase = Time.time * (bobFrequency + moveSpeed01 * 2f);
            var bobOffset = Mathf.Abs(Mathf.Sin(bobPhase)) * bobAmplitude * moveSpeed01;
            var lean = enemyMotor.IsRecovering ? recoverLeanAngle : 0f;
            var squash = enemyMotor.IsRecovering ? 0.92f : 1f;

            var targetPosition = baseLocalPosition + new Vector3(0f, bobOffset, 0f);
            var targetRotation = Quaternion.Euler(0f, 0f, lean);
            var targetScale = new Vector3(baseLocalScale.x, baseLocalScale.y * squash, baseLocalScale.z);

            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, targetPosition, lerpSpeed * Time.deltaTime);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRotation, lerpSpeed * Time.deltaTime);
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, lerpSpeed * Time.deltaTime);

            var limbSwing = Mathf.Sin(bobPhase) * limbSwingAngle * moveSpeed01;
            if (leftArm != null)
            {
                leftArm.localRotation = Quaternion.Euler(limbSwing, 0f, -12f);
            }

            if (rightArm != null)
            {
                rightArm.localRotation = Quaternion.Euler(-limbSwing, 0f, 12f);
            }

            if (leftLeg != null)
            {
                leftLeg.localRotation = Quaternion.Euler(-limbSwing, 0f, 0f);
            }

            if (rightLeg != null)
            {
                rightLeg.localRotation = Quaternion.Euler(limbSwing, 0f, 0f);
            }

            if (torso != null)
            {
                torso.localRotation = Quaternion.Euler(Mathf.Abs(limbSwing) * 0.2f, 0f, 0f);
            }

            if (head != null)
            {
                head.localRotation = Quaternion.Euler(-Mathf.Abs(limbSwing) * 0.15f, 0f, 0f);
            }
        }

        private void UpdateMaterials()
        {
            if (bodyRenderers == null || bodyRenderers.Length == 0)
            {
                return;
            }

            hitFlashTimer = Mathf.Max(0f, hitFlashTimer - Time.deltaTime);
            var flash01 = hitFlashDuration > 0.001f ? hitFlashTimer / hitFlashDuration : 0f;
            var health01 = enemyHealth.MaxHealth > 0.01f ? enemyHealth.CurrentHealth / enemyHealth.MaxHealth : 0f;
            var tint = Color.Lerp(new Color(0.92f, 0.22f, 0.18f), new Color(1f, 0.82f, 0.45f), flash01);
            var emissive = Color.Lerp(Color.black, new Color(0.65f, 0.11f, 0.08f) * (0.45f + (1f - health01)), health01 < 0.45f ? 1f - (health01 / 0.45f) : 0f);

            for (var i = 0; i < bodyRenderers.Length; i++)
            {
                var currentRenderer = bodyRenderers[i];
                if (currentRenderer == null)
                {
                    continue;
                }

                currentRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", tint);
                propertyBlock.SetColor("_Color", tint);
                propertyBlock.SetColor("_EmissionColor", emissive);
                currentRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}

