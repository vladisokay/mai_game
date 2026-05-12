using UnityEngine;

namespace MaiGame
{
    public sealed class PlayerViewmodelAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FpsPlayerMotor playerMotor;
        [SerializeField] private PlayerCombatController playerCombatController;
        [SerializeField] private Transform viewmodelRoot;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;

        [Header("Pose")]
        [SerializeField] private Vector3 baseLocalPosition = new Vector3(0f, -0.32f, 0.52f);
        [SerializeField] private Vector3 baseLocalEuler = new Vector3(2f, 0f, 0f);
        [SerializeField] private Vector3 sprintOffset = new Vector3(0f, -0.03f, 0.02f);
        [SerializeField] private Vector3 slideOffset = new Vector3(0f, -0.08f, 0.05f);
        [SerializeField] private Vector3 slideEulerOffset = new Vector3(12f, 0f, -6f);

        [Header("Animation")]
        [SerializeField] private float swayPositionAmount = 0.012f;
        [SerializeField] private float swayRotationAmount = 3f;
        [SerializeField] private float moveBobAmplitude = 0.018f;
        [SerializeField] private float moveBobFrequency = 10f;
        [SerializeField] private float lerpSpeed = 14f;
        [SerializeField] private float fireKickStrength = 0.085f;
        [SerializeField] private float impactKickStrength = 0.13f;
        [SerializeField] private float kickRecoverSpeed = 9f;

        private Vector3 kickOffset;
        private Vector3 viewmodelVelocity;
        private Quaternion viewmodelAngularVelocity;

        private void Update()
        {
            if (playerMotor == null || viewmodelRoot == null)
            {
                return;
            }

            AnimateRoot();
            AnimateHands();
            RecoverKick();
        }

        public void PlayPrimaryFire()
        {
            kickOffset += new Vector3(0.012f, -0.006f, -fireKickStrength);
        }

        public void PlayImpact()
        {
            kickOffset += new Vector3(0f, -0.02f, -impactKickStrength);
        }

        private void AnimateRoot()
        {
            var speed01 = playerMotor.CurrentPlanarSpeed / 13.5f;
            var speedClamped = Mathf.Clamp01(speed01);
            var isSprinting = speedClamped > 0.72f && !playerMotor.IsSliding;
            var isSliding = playerMotor.IsSliding;

            var bobPhase = Time.time * (moveBobFrequency + (speedClamped * 2f));
            var bob = new Vector3(
                Mathf.Sin(bobPhase * 0.5f) * moveBobAmplitude * 0.45f * speedClamped,
                Mathf.Abs(Mathf.Sin(bobPhase)) * moveBobAmplitude * speedClamped,
                0f);

            var mouseX = Input.GetAxisRaw("Mouse X");
            var mouseY = Input.GetAxisRaw("Mouse Y");
            var swayPosition = new Vector3(-mouseX, -mouseY, 0f) * swayPositionAmount;
            var swayEuler = new Vector3(mouseY, -mouseX * 0.55f, -mouseX) * swayRotationAmount;

            var targetPosition = baseLocalPosition + bob + swayPosition + kickOffset;
            var targetEuler = baseLocalEuler + swayEuler;

            if (isSprinting)
            {
                targetPosition += sprintOffset;
            }

            if (isSliding)
            {
                targetPosition += slideOffset;
                targetEuler += slideEulerOffset;
            }

            viewmodelRoot.localPosition = Vector3.Lerp(viewmodelRoot.localPosition, targetPosition, lerpSpeed * Time.deltaTime);
            viewmodelRoot.localRotation = Quaternion.Slerp(
                viewmodelRoot.localRotation,
                Quaternion.Euler(targetEuler),
                lerpSpeed * Time.deltaTime);
        }

        private void AnimateHands()
        {
            var speedClamped = Mathf.Clamp01(playerMotor.CurrentPlanarSpeed / 13.5f);
            var bobPhase = Time.time * (moveBobFrequency + (speedClamped * 2f));
            var slideBlend = playerMotor.IsSliding ? 1f : 0f;

            if (leftHand != null)
            {
                leftHand.localRotation = Quaternion.Euler(
                    -8f + (Mathf.Sin(bobPhase) * 4f) - (slideBlend * 14f),
                    12f,
                    -18f - (slideBlend * 10f));
            }

            if (rightHand != null)
            {
                rightHand.localRotation = Quaternion.Euler(
                    -10f + (Mathf.Sin(bobPhase + 0.6f) * 3f) - (slideBlend * 8f),
                    -14f,
                    22f + (slideBlend * 8f));
            }
        }

        private void RecoverKick()
        {
            kickOffset = Vector3.Lerp(kickOffset, Vector3.zero, kickRecoverSpeed * Time.deltaTime);
        }
    }
}

