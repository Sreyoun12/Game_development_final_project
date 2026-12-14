using UnityEngine;

namespace ExitIsland.Blockout
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerBlockoutController : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float sprintSpeed = 8.5f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float jumpSpeed = 7f;
        [SerializeField] private float mouseSensitivity = 2f;
        [SerializeField] private float verticalLookLimit = 85f;

        private CharacterController characterController;
        private Transform playerCamera;
        private float verticalVelocity;
        private float cameraPitch;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();

            Camera camera = GetComponentInChildren<Camera>();
            if (camera != null)
            {
                playerCamera = camera.transform;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            ValidateBlockoutInPlayMode();
        }

        private void Start()
        {
            if (characterController != null)
            {
                characterController.enabled = true;
            }

            EnsureCamera();
            EnsurePlayerVisual();
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void EnsureCamera()
        {
            if (playerCamera != null)
            {
                return;
            }

            Camera camera = GetComponentInChildren<Camera>();
            if (camera != null)
            {
                playerCamera = camera.transform;
                camera.enabled = true;
                camera.tag = "MainCamera";
            }
        }

        private void EnsurePlayerVisual()
        {
            Transform visual = transform.Find("PlayerVisual");
            if (visual != null)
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

            Renderer renderer = body.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    color = new Color(0.15f, 0.25f, 0.8f)
                };
            }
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

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            UpdateCamera();

            float horizontal =
                (Input.GetKey(KeyCode.D) ? 1f : 0f) -
                (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float vertical =
                (Input.GetKey(KeyCode.W) ? 1f : 0f) -
                (Input.GetKey(KeyCode.S) ? 1f : 0f);

            Vector3 move = (transform.right * horizontal + transform.forward * vertical).normalized;
            float speed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed;

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (characterController.isGrounded && Input.GetKeyDown(KeyCode.Space))
            {
                verticalVelocity = jumpSpeed;
            }

            verticalVelocity += gravity * Time.deltaTime;
            move = move * speed + Vector3.up * verticalVelocity;
            characterController.Move(move * Time.deltaTime);
        }

        private void UpdateCamera()
        {
            if (playerCamera == null)
            {
                return;
            }

            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            transform.Rotate(Vector3.up, mouseX);
            cameraPitch = Mathf.Clamp(cameraPitch - mouseY, -verticalLookLimit, verticalLookLimit);
            playerCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        private void OnGUI()
        {
            GUI.Label(
                new Rect(12f, 12f, 420f, 90f),
                "Exit Island Blockout\nWASD: Move  |  Mouse: Look  |  Shift: Sprint  |  Space: Jump\nEsc: Release cursor",
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    normal = new GUIStyleState { textColor = Color.white }
                });
        }
    }
}
