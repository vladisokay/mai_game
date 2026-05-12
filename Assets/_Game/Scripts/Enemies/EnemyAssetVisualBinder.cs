using UnityEngine;

namespace MaiGame
{
    public sealed class EnemyAssetVisualBinder : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyMotor enemyMotor;
        [SerializeField] private EnemyHealth enemyHealth;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform modelRoot;
        [SerializeField] private Renderer[] modelRenderers;

        [Header("Animation")]
        [SerializeField] private float moveDamping = 10f;
        [SerializeField] private float turnLerpSpeed = 14f;
        [SerializeField] private float scaleMultiplier = 1f;
        [SerializeField] private Vector3 modelLocalOffset;
        [SerializeField] private float hitFlashDuration = 0.12f;
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.45f, 0.45f, 1f);
        [SerializeField] private Color recoveryTintColor = new Color(0.24f, 1f, 0.92f, 1f);
        [SerializeField] private float recoveryEmissionBoost = 0.28f;

        private Vector3 lastWorldPosition;
        private bool hasLastPosition;
        private float moveBlend;
        private float hitFlashTimer;
        private MaterialPropertyBlock propertyBlock;

        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsRecoveringHash = Animator.StringToHash("IsRecovering");
        private static readonly int BaseColorHash = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorHash = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorHash = Shader.PropertyToID("_EmissionColor");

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

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (modelRoot == null && animator != null)
            {
                modelRoot = animator.transform;
            }

            if ((modelRenderers == null || modelRenderers.Length == 0) && modelRoot != null)
            {
                modelRenderers = modelRoot.GetComponentsInChildren<Renderer>(true);
            }

            propertyBlock = new MaterialPropertyBlock();

            if (modelRoot != null)
            {
                modelRoot.localScale = Vector3.one * scaleMultiplier;
                modelRoot.localPosition = modelLocalOffset;
            }
        }

        private void Start()
        {
            if (animator == null)
            {
                return;
            }

            animator.applyRootMotion = false;
            animator.SetLayerWeight(0, 1f);
            animator.Rebind();
            animator.Update(0f);
            animator.Play("Idle", 0, 0f);
        }

        private void LateUpdate()
        {
            if (enemyMotor == null || enemyHealth == null || modelRoot == null)
            {
                return;
            }

            AlignModel();
            UpdateAnimator();
            UpdateMaterialEffects();
        }

        public void NotifyHit()
        {
            hitFlashTimer = hitFlashDuration;
        }

        private void AlignModel()
        {
            modelRoot.rotation = Quaternion.Slerp(
                modelRoot.rotation,
                enemyMotor.transform.rotation,
                turnLerpSpeed * Time.deltaTime);
        }

        private void UpdateAnimator()
        {
            if (animator == null)
            {
                return;
            }

            var currentPosition = enemyMotor.transform.position;
            if (!hasLastPosition)
            {
                lastWorldPosition = currentPosition;
                hasLastPosition = true;
                return;
            }

            var planarDelta = currentPosition - lastWorldPosition;
            planarDelta.y = 0f;

            var currentSpeed = planarDelta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            var targetBlend = enemyMotor.MoveSpeed > 0.01f ? Mathf.Clamp01(currentSpeed / enemyMotor.MoveSpeed) : 0f;
            moveBlend = Mathf.MoveTowards(moveBlend, targetBlend, moveDamping * Time.deltaTime);

            animator.SetFloat(MoveSpeedHash, moveBlend);
            animator.SetBool(IsRecoveringHash, enemyMotor.IsRecovering);

            lastWorldPosition = currentPosition;
        }

        private void UpdateMaterialEffects()
        {
            if (modelRenderers == null || modelRenderers.Length == 0)
            {
                return;
            }

            if (hitFlashTimer > 0f)
            {
                hitFlashTimer = Mathf.Max(0f, hitFlashTimer - Time.deltaTime);
            }

            var hitBlend = hitFlashDuration > 0.001f ? Mathf.Clamp01(hitFlashTimer / hitFlashDuration) : 0f;
            var recoveryBlend = enemyMotor != null && enemyMotor.IsRecovering ? 1f : 0f;
            var tintColor = Color.Lerp(Color.white, hitFlashColor, hitBlend);
            tintColor = Color.Lerp(tintColor, recoveryTintColor, recoveryBlend * 0.65f);

            for (var i = 0; i < modelRenderers.Length; i++)
            {
                var renderer = modelRenderers[i];
                if (renderer == null || renderer.sharedMaterial == null)
                {
                    continue;
                }

                renderer.GetPropertyBlock(propertyBlock);
                if (renderer.sharedMaterial.HasProperty(BaseColorHash))
                {
                    propertyBlock.SetColor(BaseColorHash, tintColor);
                }

                if (renderer.sharedMaterial.HasProperty(ColorHash))
                {
                    propertyBlock.SetColor(ColorHash, tintColor);
                }

                if (renderer.sharedMaterial.HasProperty(EmissionColorHash))
                {
                    var baseEmission = renderer.sharedMaterial.GetColor(EmissionColorHash);
                    var emission = baseEmission + (recoveryTintColor * (recoveryBlend * recoveryEmissionBoost)) + (hitFlashColor * (hitBlend * 0.2f));
                    propertyBlock.SetColor(EmissionColorHash, emission);
                }

                renderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}

