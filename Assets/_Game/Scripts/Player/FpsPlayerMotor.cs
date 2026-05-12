using UnityEngine;

namespace MaiGame
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerSpeedTracker))]
    public sealed class FpsPlayerMotor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private PlayerSpeedTracker speedTracker;
        [SerializeField] private GameUiController gameUiController;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 8f;
        [SerializeField] private float sprintSpeed = 13.5f;
        [SerializeField] private float acceleration = 32f;
        [SerializeField] private float deceleration = 28f;
        [SerializeField] private float airAcceleration = 10f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = 30f;
        [SerializeField] private float groundedVerticalVelocity = -2f;

        [Header("Slide")]
        [SerializeField] private KeyCode slideKey = KeyCode.C;
        [SerializeField] private float slideEntrySpeed = 9f;
        [SerializeField] private float slideBoostSpeed = 15.5f;
        [SerializeField] private float slideDuration = 0.85f;
        [SerializeField] private float slideSteering = 11f;
        [SerializeField] private float slideFriction = 9f;
        [SerializeField] private float slideExitSpeed = 5.5f;
        [SerializeField] private float standingControllerHeight = 1.8f;
        [SerializeField] private float slidingControllerHeight = 1.05f;
        [SerializeField] private float standingCameraHeight = 0.78f;
        [SerializeField] private float slidingCameraHeight = 0.3f;
        [SerializeField] private float stanceLerpSpeed = 14f;

        private CharacterController characterController;
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private Vector3 slideDirection;
        private float slideTimer;
        private bool isSliding;

        public Vector3 PlanarVelocity => planarVelocity;
        public float CurrentPlanarSpeed => new Vector3(planarVelocity.x, 0f, planarVelocity.z).magnitude;
        public Transform CameraPivot => cameraPivot;
        public bool IsSliding => isSliding;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();

            if (speedTracker == null)
            {
                speedTracker = GetComponent<PlayerSpeedTracker>();
            }

            if (gameUiController == null)
            {
                gameUiController = FindFirstObjectByType<GameUiController>();
            }
        }

        private void Update()
        {
            if (gameUiController != null && gameUiController.BlocksGameplayInput)
            {
                speedTracker.Report(CurrentPlanarSpeed, sprintSpeed);
                return;
            }

            var grounded = characterController.isGrounded;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedVerticalVelocity;
            }

            var moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
            var isSprinting = Input.GetButton("Fire3") || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            var moveDirection = ((transform.right * moveInput.x) + (transform.forward * moveInput.y)).normalized;

            if (CanEnterSlide(grounded))
            {
                EnterSlide();
            }

            if (isSliding)
            {
                UpdateSlide(moveDirection, grounded);
            }
            else
            {
                UpdateRegularMovement(moveInput, moveDirection, grounded, isSprinting);
            }

            if (grounded && Input.GetButtonDown("Jump"))
            {
                StopSlide();
                verticalVelocity = Mathf.Sqrt(jumpHeight * 2f * gravity);
                GameAudioController.Instance?.PlayJump();
            }

            verticalVelocity -= gravity * Time.deltaTime;

            var motion = planarVelocity;
            motion.y = verticalVelocity;

            var collisionFlags = characterController.Move(motion * Time.deltaTime);
            if ((collisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }

            UpdateStance();
            speedTracker.Report(CurrentPlanarSpeed, sprintSpeed);
        }

        public void ResetState(Vector3 worldPosition, Quaternion worldRotation)
        {
            characterController.enabled = false;
            transform.SetPositionAndRotation(worldPosition, worldRotation);
            characterController.enabled = true;

            planarVelocity = Vector3.zero;
            verticalVelocity = groundedVerticalVelocity;
            slideDirection = Vector3.zero;
            slideTimer = 0f;
            isSliding = false;

            UpdateStanceImmediate();
            speedTracker.Report(0f, sprintSpeed);
        }

        private void UpdateRegularMovement(Vector2 moveInput, Vector3 moveDirection, bool grounded, bool isSprinting)
        {
            var targetSpeed = isSprinting && moveInput.y > 0.1f ? sprintSpeed : walkSpeed;
            var targetPlanarVelocity = moveDirection * targetSpeed;

            var currentAcceleration = grounded
                ? (moveInput.sqrMagnitude > 0.001f ? acceleration : deceleration)
                : airAcceleration;

            planarVelocity = Vector3.MoveTowards(planarVelocity, targetPlanarVelocity, currentAcceleration * Time.deltaTime);
        }

        private void UpdateSlide(Vector3 moveDirection, bool grounded)
        {
            slideTimer -= Time.deltaTime;

            if (!grounded)
            {
                StopSlide();
                return;
            }

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                slideDirection = Vector3.RotateTowards(
                    slideDirection,
                    moveDirection,
                    slideSteering * Mathf.Deg2Rad * Time.deltaTime,
                    0f);
                slideDirection.y = 0f;
                slideDirection.Normalize();
            }

            var speed = Mathf.Max(0f, planarVelocity.magnitude - slideFriction * Time.deltaTime);
            planarVelocity = slideDirection * speed;

            if (slideTimer <= 0f || speed <= slideExitSpeed)
            {
                StopSlide();
            }
        }

        private bool CanEnterSlide(bool grounded)
        {
            return grounded
                && !isSliding
                && Input.GetKeyDown(slideKey)
                && CurrentPlanarSpeed >= slideEntrySpeed;
        }

        private void EnterSlide()
        {
            isSliding = true;
            slideTimer = slideDuration;

            slideDirection = planarVelocity.sqrMagnitude > 0.001f
                ? planarVelocity.normalized
                : transform.forward;

            var boostedSpeed = Mathf.Max(CurrentPlanarSpeed, slideBoostSpeed);
            planarVelocity = slideDirection * boostedSpeed;
        }

        private void StopSlide()
        {
            isSliding = false;
        }

        private void UpdateStance()
        {
            var targetHeight = isSliding ? slidingControllerHeight : standingControllerHeight;
            var nextHeight = Mathf.Lerp(characterController.height, targetHeight, stanceLerpSpeed * Time.deltaTime);
            characterController.height = nextHeight;
            characterController.center = new Vector3(0f, nextHeight * 0.5f, 0f);

            if (cameraPivot != null)
            {
                var targetCameraHeight = isSliding ? slidingCameraHeight : standingCameraHeight;
                var localPosition = cameraPivot.localPosition;
                localPosition.y = Mathf.Lerp(localPosition.y, targetCameraHeight, stanceLerpSpeed * Time.deltaTime);
                cameraPivot.localPosition = localPosition;
            }
        }

        private void UpdateStanceImmediate()
        {
            var targetHeight = isSliding ? slidingControllerHeight : standingControllerHeight;
            characterController.height = targetHeight;
            characterController.center = new Vector3(0f, targetHeight * 0.5f, 0f);

            if (cameraPivot != null)
            {
                var localPosition = cameraPivot.localPosition;
                localPosition.y = isSliding ? slidingCameraHeight : standingCameraHeight;
                cameraPivot.localPosition = localPosition;
            }
        }
    }
}

