using UnityEngine;
using UnityEngine.InputSystem;

namespace ExitIsland.Blockout
{
    public class PlayerCameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float lookSensitivity = 0.12f;
        [SerializeField] private float followDistance = 4.5f;
        [SerializeField] private float minimumDistance = 2.2f;
        [SerializeField] private float maximumDistance = 7f;
        [SerializeField] private float zoomSpeed = 1.8f;
        [SerializeField] private float focusHeight = 1.45f;
        [SerializeField] private float followSmoothTime = 0.08f;
        [SerializeField] private float minimumPitch = -25f;
        [SerializeField] private float maximumPitch = 65f;
        [SerializeField] private float collisionRadius = 0.2f;
        [SerializeField] private float distanceSmoothTime = 0.08f;
        [SerializeField] private LayerMask collisionLayers = ~0;

        private float yaw;
        private float pitch = 15f;
        private float currentDistance;
        private float distanceVelocity;
        private Vector3 currentFocusPoint;
        private Vector3 focusVelocity;
        private bool hasFocusPoint;
        private bool inputEnabled = true;

        private void Awake()
        {
            inputEnabled = true;
            if (target == null)
            {
                PlayerBlockoutController player = GetComponentInParent<PlayerBlockoutController>();
                if (player != null)
                {
                    target = player.transform;
                }
                else if (transform.parent != null)
                {
                    target = transform.parent;
                }
            }

            if (target != null)
            {
                yaw = target.eulerAngles.y;
                currentFocusPoint = target.position + Vector3.up * focusHeight;
                hasFocusPoint = true;
            }

            currentDistance = followDistance;
        }

        public void SnapBehindTarget()
        {
            if (target == null)
            {
                return;
            }

            yaw = target.eulerAngles.y;
            pitch = 15f;
            currentFocusPoint = target.position + Vector3.up * focusHeight;
            focusVelocity = Vector3.zero;
            currentDistance = followDistance;
            distanceVelocity = 0f;
            hasFocusPoint = true;
        }

        private void OnEnable()
        {
            if (inputEnabled)
            {
                LockCursor();
            }
            else
            {
                UnlockCursor();
            }
        }

        private void OnDisable()
        {
            UnlockCursor();
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (enabled && isActiveAndEnabled)
            {
                LockCursor();
            }
            else
            {
                UnlockCursor();
            }
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Keyboard keyboard = inputEnabled ? Keyboard.current : null;
            Mouse mouse = inputEnabled ? Mouse.current : null;

            if (inputEnabled)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                {
                    UnlockCursor();
                }
                else if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                         Cursor.lockState != CursorLockMode.Locked)
                {
                    LockCursor();
                }

                if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 lookDelta = mouse.delta.ReadValue();
                    yaw += lookDelta.x * lookSensitivity;
                    pitch = Mathf.Clamp(
                        pitch - lookDelta.y * lookSensitivity,
                        minimumPitch,
                        maximumPitch);
                }

                if (mouse != null)
                {
                    float wheel = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(wheel) > 0.01f)
                        followDistance = Mathf.Clamp(followDistance - wheel * zoomSpeed * 0.01f,
                            minimumDistance, maximumDistance);
                }
            }

            Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredFocusPoint = target.position + Vector3.up * focusHeight;
            if (!hasFocusPoint)
            {
                currentFocusPoint = desiredFocusPoint;
                hasFocusPoint = true;
            }
            else
            {
                currentFocusPoint = Vector3.SmoothDamp(
                    currentFocusPoint,
                    desiredFocusPoint,
                    ref focusVelocity,
                    followSmoothTime);
            }

            Vector3 focusPoint = currentFocusPoint;
            Vector3 desiredPosition = focusPoint - orbitRotation * Vector3.forward * followDistance;
            Vector3 cameraOffset = desiredPosition - focusPoint;
            float targetDistance = followDistance;

            if (Physics.SphereCast(
                    focusPoint,
                    collisionRadius,
                    cameraOffset.normalized,
                    out RaycastHit hit,
                    followDistance,
                    collisionLayers,
                    QueryTriggerInteraction.Ignore) &&
                hit.transform != target &&
                !hit.transform.IsChildOf(target))
            {
                targetDistance = Mathf.Max(0.35f, hit.distance - collisionRadius);
            }

            currentDistance = Mathf.SmoothDamp(
                currentDistance,
                targetDistance,
                ref distanceVelocity,
                distanceSmoothTime);

            transform.SetPositionAndRotation(
                focusPoint - orbitRotation * Vector3.forward * currentDistance,
                orbitRotation);
        }

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
