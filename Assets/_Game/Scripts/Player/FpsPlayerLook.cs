using UnityEngine;

namespace MaiGame
{
    public sealed class FpsPlayerLook : MonoBehaviour
    {
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private GameUiController gameUiController;
        [SerializeField] private float mouseSensitivity = 2.2f;
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch = 85f;

        private float pitch;

        public Transform CameraPivot => cameraPivot;

        private void Start()
        {
            if (gameUiController == null)
            {
                gameUiController = FindFirstObjectByType<GameUiController>();
            }

            LockCursor(true);
            SyncPitchFromPivot();
        }

        private void OnDisable()
        {
            if (Application.isPlaying)
            {
                LockCursor(false);
            }
        }

        private void Update()
        {
            if (cameraPivot == null)
            {
                return;
            }

            if (gameUiController != null && gameUiController.BlocksGameplayInput)
            {
                return;
            }

            var yawInput = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            var pitchInput = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;

            transform.Rotate(Vector3.up * yawInput, Space.Self);

            pitch = Mathf.Clamp(pitch - pitchInput, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public void ResetView(float yaw, float localPitch = 0f)
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            pitch = Mathf.Clamp(localPitch, minPitch, maxPitch);

            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private static void LockCursor(bool isLocked)
        {
            Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isLocked;
        }

        private void SyncPitchFromPivot()
        {
            if (cameraPivot == null)
            {
                return;
            }

            pitch = cameraPivot.localEulerAngles.x;
            if (pitch > 180f)
            {
                pitch -= 360f;
            }
        }
    }
}

