using UnityEngine;
using UnityEngine.InputSystem;

namespace ExitIsland.Blockout
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerBlockoutController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float sprintSpeed = 8.5f;
        [SerializeField] private float acceleration = 14f;
        [SerializeField] private float deceleration = 18f;
        [SerializeField] private float rotationSpeed = 720f;

        [Header("Jump and gravity")]
        [SerializeField] private float jumpHeight = 1.5f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float groundedGravity = -2f;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private RuntimeAnimatorController animatorController;

        private CharacterController characterController;
        private Animator animator;
        private bool canAnimate;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private bool wasGrounded;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController == null && animatorController != null)
            {
                animator.runtimeAnimatorController = animatorController;
            }
            canAnimate = animator != null && animator.runtimeAnimatorController != null && animator.avatar != null;
            Camera playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                if (cameraTransform == null)
                {
                    cameraTransform = playerCamera.transform;
                }

                if (playerCamera.GetComponent<PlayerCameraController>() == null)
                {
                    playerCamera.gameObject.AddComponent<PlayerCameraController>();
                }
            }
            else if (cameraTransform != null &&
                     cameraTransform.GetComponent<PlayerCameraController>() == null)
            {
                cameraTransform.gameObject.AddComponent<PlayerCameraController>();
            }

            ValidateBlockoutInPlayMode();
        }

        private void Start()
        {
            EnsurePlayerVisual();
            wasGrounded = characterController.isGrounded;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Vector2 input = ReadMovementInput(keyboard);

            Vector3 cameraForward = cameraTransform != null ? cameraTransform.forward : transform.forward;
            cameraForward.y = 0f;
            cameraForward.Normalize();

            Vector3 cameraRight = cameraTransform != null ? cameraTransform.right : transform.right;
            cameraRight.y = 0f;
            cameraRight.Normalize();

            Vector3 moveDirection = cameraForward * input.y + cameraRight * input.x;
            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }

            bool sprinting = keyboard != null &&
                (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            float speed = sprinting ? sprintSpeed : walkSpeed;
            Vector3 targetVelocity = moveDirection * speed;
            float response = input.sqrMagnitude > 0f ? acceleration : deceleration;
            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                targetVelocity,
                response * Time.deltaTime);

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime);
            }

            bool grounded = characterController.isGrounded;
            if (canAnimate)
            {
                animator.SetFloat(
                    "MoveSpeed",
                    GetLocomotionBlendValue(horizontalVelocity.magnitude),
                    0.08f,
                    Time.deltaTime);
                animator.SetBool("Grounded", grounded);
                animator.SetBool("Falling", verticalVelocity < -0.5f);
            }
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedGravity;
            }

            if (grounded && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (canAnimate)
                {
                    animator.SetBool("Grounded", false);
                    animator.SetTrigger("Jump");
                }
            }

            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            characterController.Move(velocity * Time.deltaTime);
            bool groundedAfterMove = characterController.isGrounded;
            if (canAnimate)
            {
                if (!wasGrounded && groundedAfterMove)
                    animator.SetTrigger("Landed");
                animator.SetBool("Grounded", groundedAfterMove);
            }
            wasGrounded = groundedAfterMove;
        }

        private float GetLocomotionBlendValue(float currentSpeed)
        {
            float safeWalkSpeed = Mathf.Max(0.01f, walkSpeed);
            float safeSprintSpeed = Mathf.Max(safeWalkSpeed + 0.01f, sprintSpeed);

            if (currentSpeed <= safeWalkSpeed)
            {
                return 0.5f * (currentSpeed / safeWalkSpeed);
            }

            float sprintProgress = Mathf.InverseLerp(safeWalkSpeed, safeSprintSpeed, currentSpeed);
            return Mathf.Lerp(0.5f, 1f, sprintProgress);
        }

        private static Vector2 ReadMovementInput(Keyboard keyboard)
        {
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float horizontal =
                (keyboard.dKey.isPressed ? 1f : 0f) -
                (keyboard.aKey.isPressed ? 1f : 0f);
            float vertical =
                (keyboard.wKey.isPressed ? 1f : 0f) -
                (keyboard.sKey.isPressed ? 1f : 0f);

            return Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        }

        private void ValidateBlockoutInPlayMode()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                Debug.LogError("Exit Island play validation: no active Terrain.");
                return;
            }

            TerrainData data = terrain.terrainData;
            Vector3 position = transform.position;
            Vector3 terrainPosition = terrain.transform.position;
            bool withinBounds =
                position.x >= terrainPosition.x &&
                position.z >= terrainPosition.z &&
                position.x <= terrainPosition.x + data.size.x &&
                position.z <= terrainPosition.z + data.size.z;

            float terrainHeight = terrain.SampleHeight(position) + terrainPosition.y;
            Collider[] nearbyColliders = Physics.OverlapSphere(position, 2f);
            int rendererCount = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
            int colliderCount = FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;

            Debug.Log(
                $"Exit Island play validation: bounds={(withinBounds ? "PASS" : "FAIL")}, " +
                $"terrainHeight={terrainHeight:F1}m, playerY={position.y:F1}m, " +
                $"nearbyColliders={nearbyColliders.Length}, renderers={rendererCount}, colliders={colliderCount}");
        }

        private void OnGUI()
        {
            GUI.Label(
                new Rect(12f, 12f, 520f, 100f),
                "Exit Island\nClick the Game view, then WASD: Move  |  Shift: Run  |  Space: Jump\nMouse: Orbit / Scroll: Zoom  |  Esc: Release cursor\nKeyboard: " + (Keyboard.current == null ? "not detected" : "ready"),
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    normal = new GUIStyleState { textColor = Color.white }
                });
        }

        private void EnsurePlayerVisual()
        {
            if (transform.Find("PlayerVisual") != null)
            {
                return;
            }

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "PlayerVisual";
            body.transform.SetParent(transform);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);

            Collider bodyCollider = body.GetComponent<Collider>();
            if (bodyCollider != null)
            {
                Destroy(bodyCollider);
            }
        }
    }
}
