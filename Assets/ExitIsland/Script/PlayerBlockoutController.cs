using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace ExitIsland.Blockout
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerBlockoutController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float sprintSpeed = 11f;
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
        [SerializeField] private Avatar playerAvatar;

        private CharacterController characterController;
        private Collider fallbackStartGround;
        private Vector3 fallbackSpawnPoint;
        private Animator animator;
        private bool canAnimate;
        private bool hasMoveSpeedParameter;
        private bool hasJumpParameter;
        private bool hasGroundedParameter;
        private bool hasFallingParameter;
        private bool gameStarted;
        private Font storyFont;
        private GUIStyle storyTitleStyle;
        private GUIStyle storyBodyStyle;
        private GUIStyle storyButtonStyle;
        private Vector2 storyScrollPosition;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private void Awake()
        {
            gameStarted = false;
            EnsurePlayerVisual();
            characterController = GetComponent<CharacterController>();
            characterController.center = new Vector3(
                0f,
                characterController.height * 0.5f,
                0f);
            animator = GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                Transform visualRoot = transform.Find("Player_RealisticVisual");
                if (visualRoot != null)
                {
                    animator = visualRoot.gameObject.AddComponent<Animator>();
                }
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;
                if (animator.avatar == null && playerAvatar != null)
                {
                    animator.avatar = playerAvatar;
                }

                if (animator.runtimeAnimatorController == null && animatorController != null)
                {
                    animator.runtimeAnimatorController = animatorController;
                }
            }

            hasMoveSpeedParameter = HasAnimatorParameter(animator, "MoveSpeed", AnimatorControllerParameterType.Float);
            hasJumpParameter = HasAnimatorParameter(animator, "Jump", AnimatorControllerParameterType.Trigger);
            hasGroundedParameter = HasAnimatorParameter(animator, "Grounded", AnimatorControllerParameterType.Bool);
            hasFallingParameter = HasAnimatorParameter(animator, "Falling", AnimatorControllerParameterType.Bool);
            canAnimate = animator != null &&
                animator.runtimeAnimatorController != null &&
                animator.avatar != null &&
                animator.avatar.isValid &&
                animator.avatar.isHuman &&
                hasMoveSpeedParameter;
            Camera playerCamera = cameraTransform != null
                ? cameraTransform.GetComponent<Camera>()
                : null;
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>(true);
            }

            if (playerCamera == null)
            {
                GameObject followCamera = new GameObject("PlayerCamera");
                followCamera.transform.SetParent(transform, false);
                playerCamera = followCamera.AddComponent<Camera>();
            }

            playerCamera.gameObject.SetActive(true);
            playerCamera.enabled = true;
            playerCamera.tag = "MainCamera";
            cameraTransform = playerCamera.transform;

            Camera fixedCamera = GameObject.Find("mainCamera")?.GetComponent<Camera>();
            if (fixedCamera != null && fixedCamera != playerCamera)
            {
                fixedCamera.enabled = false;
            }

            if (playerCamera.GetComponent<PlayerCameraController>() == null)
            {
                playerCamera.gameObject.AddComponent<PlayerCameraController>();
            }

            PlayerCameraController cameraController = playerCamera.GetComponent<PlayerCameraController>();
            cameraController.SetInputEnabled(false);
        }

        private void Start()
        {
            RemoveDuplicatePlayerCharacters();
            MovePlayerToTempleEntrance();
            PlacePlayerOnTerrain();
            if (fallbackStartGround != null)
            {
                Vector3 position = transform.position;
                position.y = fallbackSpawnPoint.y + 0.05f;
                transform.position = position;
                Physics.SyncTransforms();
            }
            AlignPlayerVisualToController();
            if (cameraTransform != null)
            {
                PlayerCameraController playerCamera = cameraTransform.GetComponent<PlayerCameraController>();
                if (playerCamera != null)
                {
                    playerCamera.SnapBehindTarget();
                }
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ValidateBlockoutInPlayMode();
        }

        private void Update()
        {
            if (!gameStarted)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            Vector2 input = ReadMovementInput(keyboard, gamepad);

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
                (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) ||
                (gamepad != null && gamepad.leftStickButton.isPressed);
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
                if (hasGroundedParameter)
                {
                    animator.SetBool("Grounded", grounded);
                }
                if (hasFallingParameter)
                {
                    animator.SetBool("Falling", verticalVelocity < -0.5f);
                }
            }
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedGravity;
            }

            bool jumpPressed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
            jumpPressed |= gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
            if (grounded && jumpPressed)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (canAnimate && hasJumpParameter)
                {
                    animator.SetTrigger("Jump");
                }
            }

            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            characterController.Move(velocity * Time.deltaTime);
            KeepPlayerAboveTerrain();
        }

        private void PlacePlayerOnTerrain()
        {
            Vector3 position = transform.position;
            RaycastHit[] groundHits = Physics.RaycastAll(
                position + Vector3.up * 16f,
                Vector3.down,
                512f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            System.Array.Sort(groundHits, (left, right) => left.distance.CompareTo(right.distance));

            foreach (RaycastHit groundHit in groundHits)
            {
                if (groundHit.transform == transform ||
                    groundHit.transform.IsChildOf(transform) ||
                    groundHit.normal.y < 0.45f ||
                    (fallbackStartGround != null &&
                     groundHit.collider != fallbackStartGround))
                {
                    continue;
                }

                position.y = groundHit.point.y + 0.05f;
                transform.position = position;
                Physics.SyncTransforms();
                return;
            }

            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                return;
            }

            TerrainData terrainData = terrain.terrainData;
            if (terrainData == null)
            {
                return;
            }

            Vector3 terrainPosition = terrain.transform.position;
            Vector3 terrainSize = terrainData.size;
            Vector3 localPosition = terrain.transform.InverseTransformPoint(position);
            if (localPosition.x < 0f || localPosition.z < 0f ||
                localPosition.x > terrainSize.x || localPosition.z > terrainSize.z)
            {
                return;
            }

            position.y = terrain.SampleHeight(position) + terrainPosition.y + 0.05f;
            transform.position = position;
            Physics.SyncTransforms();
        }

        private void KeepPlayerAboveTerrain()
        {
            if (characterController.isGrounded || verticalVelocity > 0f)
            {
                return;
            }

            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                return;
            }

            TerrainData terrainData = terrain.terrainData;
            if (terrainData == null)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector3 terrainPosition = terrain.transform.position;
            Vector3 terrainSize = terrainData.size;
            Vector3 localPosition = terrain.transform.InverseTransformPoint(position);
            if (localPosition.x < 0f || localPosition.z < 0f ||
                localPosition.x > terrainSize.x || localPosition.z > terrainSize.z)
            {
                return;
            }

            float terrainHeight = terrain.SampleHeight(position) + terrainPosition.y;
            if (position.y < terrainHeight - 2f || position.y > terrainHeight + 0.12f)
            {
                return;
            }

            position.y = terrainHeight + 0.05f;
            transform.position = position;
            verticalVelocity = groundedGravity;
            Physics.SyncTransforms();
        }

        private void AlignPlayerVisualToController()
        {
            Transform visualRoot = transform.Find("Player_RealisticVisual");
            if (visualRoot == null)
            {
                return;
            }

            Renderer[] visualRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            if (visualRenderers.Length == 0)
            {
                return;
            }

            Bounds visualBounds = visualRenderers[0].bounds;
            for (int i = 1; i < visualRenderers.Length; i++)
            {
                visualBounds.Encapsulate(visualRenderers[i].bounds);
            }

            Vector3 visibleFeetCenter = new Vector3(
                visualBounds.center.x,
                visualBounds.min.y,
                visualBounds.center.z);
            visualRoot.position += transform.position - visibleFeetCenter;
        }

        private void RemoveDuplicatePlayerCharacters()
        {
            Animator[] sceneAnimators = FindObjectsByType<Animator>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (Animator sceneAnimator in sceneAnimators)
            {
                if (sceneAnimator == null ||
                    sceneAnimator.gameObject.name != "Erika Archer" ||
                    sceneAnimator.transform == transform ||
                    sceneAnimator.transform.IsChildOf(transform))
                {
                    continue;
                }

                Destroy(sceneAnimator.gameObject);
            }
        }

        private void MovePlayerToTempleEntrance()
        {
            GameObject temple = GameObject.Find("Temple_Blockout");
            Transform templeLayout = temple != null
                ? temple.transform.Find("Temple_PW_Reconstruction")
                : null;
            if (templeLayout == null)
            {
                if (MovePlayerToNearestRouteSegment())
                {
                    Debug.Log("Temple reconstruction start was not found; Erika is starting on the nearest walkable route segment.", this);
                    return;
                }

                if (MovePlayerToPavedCauseway())
                {
                    return;
                }

                Debug.LogWarning(
                    "No temple route segment or Bayon causeway paving was found; Erika is staying at the saved scene position.",
                    this);
                return;
            }

            EnsureEntranceWalkableSurfaces(templeLayout);

            Vector3 forward = templeLayout.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = transform.forward;
            }
            else
            {
                forward.Normalize();
            }

            transform.SetPositionAndRotation(
                templeLayout.TransformPoint(new Vector3(125f, 6.3f, 34.5f)),
                Quaternion.LookRotation(forward, Vector3.up));
        }

        private bool MovePlayerToPavedCauseway()
        {
            GameObject gate = GameObject.Find("Bayon_Entrance_Gate");
            Transform causeway = gate != null
                ? gate.transform.Find("Gate_Approach_Causeway")
                : null;
            if (causeway == null)
            {
                return false;
            }

            var walkwayColliders = new List<MeshCollider>();
            var processedMeshes = new HashSet<int>();
            Transform[] descendants = causeway.GetComponentsInChildren<Transform>(true);
            foreach (Transform paving in descendants)
            {
                if (paving.name.IndexOf("Paving", System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                MeshFilter[] meshFilters = paving.GetComponentsInChildren<MeshFilter>(true);
                foreach (MeshFilter meshFilter in meshFilters)
                {
                    if (meshFilter.sharedMesh == null ||
                        !processedMeshes.Add(meshFilter.GetInstanceID()))
                    {
                        continue;
                    }

                    Renderer meshRenderer = meshFilter.GetComponent<Renderer>();
                    if (meshRenderer == null)
                    {
                        continue;
                    }

                    MeshCollider meshCollider = meshFilter.GetComponent<MeshCollider>();
                    if (meshCollider == null)
                    {
                        meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
                    }

                    if (meshCollider.sharedMesh != meshFilter.sharedMesh)
                    {
                        meshCollider.sharedMesh = null;
                        meshCollider.sharedMesh = meshFilter.sharedMesh;
                    }

                    meshCollider.isTrigger = false;
                    walkwayColliders.Add(meshCollider);
                }
            }

            if (walkwayColliders.Count == 0)
            {
                return false;
            }

            Physics.SyncTransforms();
            Vector3 savedPosition = transform.position;
            Ray ray = new Ray(savedPosition + Vector3.up * 5f, Vector3.down);
            float nearestHitDistance = float.PositiveInfinity;
            foreach (MeshCollider walkwayCollider in walkwayColliders)
            {
                if (!walkwayCollider.Raycast(ray, out RaycastHit hit, 100f) ||
                    hit.normal.y < 0.45f ||
                    hit.distance >= nearestHitDistance)
                {
                    continue;
                }

                nearestHitDistance = hit.distance;
                fallbackStartGround = walkwayCollider;
                fallbackSpawnPoint = hit.point;
            }

            if (fallbackStartGround == null)
            {
                return false;
            }

            Debug.Log(
                $"Erika was grounded on the Bayon causeway at {fallbackSpawnPoint}.",
                this);
            return true;
        }

        private bool MovePlayerToNearestRouteSegment()
        {
            GameObject routeObject = GameObject.Find("NaturalExplorationRoute");
            if (routeObject == null)
            {
                return false;
            }

            Transform route = routeObject.transform;
            Transform nearestSegment = null;
            Vector3 nearestPoint = Vector3.zero;
            float nearestDistanceSquared = float.PositiveInfinity;
            Vector3 flatPlayerPosition = new Vector3(transform.position.x, 0f, transform.position.z);

            foreach (Transform segment in route)
            {
                if (segment.name.StartsWith("Checkpoint_") || segment.GetComponent<MeshFilter>() == null)
                {
                    continue;
                }

                float halfLength = segment.lossyScale.y;
                if (halfLength <= 0.01f)
                {
                    continue;
                }

                Vector3 start = segment.position - segment.up * halfLength;
                Vector3 end = segment.position + segment.up * halfLength;
                Vector3 flatStart = new Vector3(start.x, 0f, start.z);
                Vector3 flatEnd = new Vector3(end.x, 0f, end.z);
                Vector3 flatDirection = flatEnd - flatStart;
                if (flatDirection.sqrMagnitude <= 0.001f)
                {
                    continue;
                }

                float progress = Mathf.Clamp01(
                    Vector3.Dot(flatPlayerPosition - flatStart, flatDirection) /
                    flatDirection.sqrMagnitude);
                Vector3 candidatePoint = Vector3.Lerp(start, end, progress);
                Vector3 flatOffset = new Vector3(
                    candidatePoint.x - transform.position.x,
                    0f,
                    candidatePoint.z - transform.position.z);
                float distanceSquared = flatOffset.sqrMagnitude;
                if (distanceSquared < nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearestSegment = segment;
                    nearestPoint = candidatePoint;
                }
            }

            if (nearestSegment == null)
            {
                return false;
            }

            EnsureRouteWalkableSurface(route, nearestSegment);

            Vector3 forward = nearestSegment.up;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }

            transform.SetPositionAndRotation(
                nearestPoint + Vector3.up,
                Quaternion.LookRotation(forward.normalized, Vector3.up));
            return true;
        }

        private static void EnsureRouteWalkableSurface(Transform route, Transform segment)
        {
            string surfaceName = segment.name + "_Walkable_Runtime";
            Transform surface = route.Find(surfaceName);
            if (surface == null)
            {
                GameObject surfaceObject = new GameObject(surfaceName);
                surface = surfaceObject.transform;
                surface.SetParent(route, false);
            }

            Vector3 forward = segment.up;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }

            surface.SetPositionAndRotation(
                segment.position,
                Quaternion.LookRotation(forward.normalized, Vector3.up));
            surface.localScale = Vector3.one;

            BoxCollider walkableSurface = surface.GetComponent<BoxCollider>();
            if (walkableSurface == null)
            {
                walkableSurface = surface.gameObject.AddComponent<BoxCollider>();
            }

            walkableSurface.center = new Vector3(0f, 0.25f, 0f);
            walkableSurface.size = new Vector3(1.5f, 0.4f, segment.lossyScale.y * 2f);
        }

        private static void EnsureEntranceWalkableSurfaces(Transform templeLayout)
        {
            string[] entrancePieces =
            {
                "Stairs_Platform_1A",
                "Temple_Stairs_Entrance_1A",
                "HD_Platform_1A",
                "HD_Platform_3B"
            };

            foreach (string pieceName in entrancePieces)
            {
                Transform piece = templeLayout.Find(pieceName);
                if (piece == null)
                {
                    continue;
                }

                MeshFilter[] meshFilters = piece.GetComponentsInChildren<MeshFilter>(true);
                foreach (MeshFilter meshFilter in meshFilters)
                {
                    if (meshFilter.sharedMesh == null || meshFilter.GetComponent<Collider>() != null)
                    {
                        continue;
                    }

                    MeshCollider meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
                    meshCollider.sharedMesh = meshFilter.sharedMesh;
                }
            }

            const string landingName = "EntranceStartGround_Runtime";
            Transform landing = templeLayout.Find(landingName);
            if (landing == null)
            {
                GameObject landingObject = new GameObject(landingName);
                landing = landingObject.transform;
                landing.SetParent(templeLayout, false);
            }

            landing.localPosition = new Vector3(125f, 6f, 34.5f);
            landing.localRotation = Quaternion.identity;
            landing.localScale = Vector3.one;
            BoxCollider landingCollider = landing.GetComponent<BoxCollider>();
            if (landingCollider == null)
            {
                landingCollider = landing.gameObject.AddComponent<BoxCollider>();
            }
            landingCollider.center = Vector3.zero;
            landingCollider.size = new Vector3(10f, 0.6f, 10f);
        }

        private static bool HasAnimatorParameter(
            Animator candidate,
            string parameterName,
            AnimatorControllerParameterType parameterType)
        {
            if (candidate == null || candidate.runtimeAnimatorController == null)
            {
                return false;
            }

            foreach (AnimatorControllerParameter parameter in candidate.parameters)
            {
                if (parameter.name == parameterName && parameter.type == parameterType)
                {
                    return true;
                }
            }

            return false;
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

        private static Vector2 ReadMovementInput(Keyboard keyboard, Gamepad gamepad)
        {
            Vector2 input = gamepad != null ? gamepad.leftStick.ReadValue() : Vector2.zero;
            if (gamepad != null && gamepad.dpad.ReadValue().sqrMagnitude > input.sqrMagnitude)
            {
                input = gamepad.dpad.ReadValue();
            }

            if (keyboard != null)
            {
                float horizontal =
                    (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                    (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                float vertical =
                    (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                    (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);

                Vector2 keyboardInput = new Vector2(horizontal, vertical);
                if (keyboardInput.sqrMagnitude > 0f)
                {
                    input = keyboardInput;
                }
            }

            return Vector2.ClampMagnitude(input, 1f);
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
            if (data == null)
            {
                Debug.LogError("Exit Island play validation: the active Terrain has no TerrainData asset.", terrain);
                return;
            }

            Vector3 position = transform.position;
            Vector3 terrainPosition = terrain.transform.position;
            Vector3 terrainLocalPosition = terrain.transform.InverseTransformPoint(position);
            bool withinBounds =
                terrainLocalPosition.x >= 0f &&
                terrainLocalPosition.z >= 0f &&
                terrainLocalPosition.x <= data.size.x &&
                terrainLocalPosition.z <= data.size.z;

            float terrainHeight = terrain.SampleHeight(position) + terrainPosition.y;
            RaycastHit groundHit;
            bool groundFound = Physics.Raycast(
                position + Vector3.up * 0.5f,
                Vector3.down,
                out groundHit,
                2f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) &&
                groundHit.transform != transform &&
                !groundHit.transform.IsChildOf(transform);
            int rendererCount = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
            int colliderCount = FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;

            Debug.Log(
                $"Exit Island play validation: terrainBounds={(withinBounds ? "PASS" : "OUTSIDE")}, " +
                $"ground={(groundFound ? "PASS" : "FAIL")}" +
                (groundFound ? $" ({groundHit.collider.name})" : "") + ", " +
                $"terrainHeight={terrainHeight:F1}m, playerY={position.y:F1}m, " +
                $"renderers={rendererCount}, colliders={colliderCount}");
        }

        private void OnGUI()
        {
            if (!gameStarted)
            {
                DrawStoryIntroduction();
                return;
            }

            GUI.Label(
                new Rect(12f, 12f, 560f, 100f),
                "Exit Island\nClick the Game view, then WASD / arrows: Move  |  Shift: Run (2x)  |  Space: Jump\nGamepad: Left stick / D-pad: Move  |  South button: Jump\nMouse: Orbit / Scroll: Zoom  |  Esc: Release cursor",
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    normal = new GUIStyleState { textColor = Color.white }
                });
        }

        private void DrawStoryIntroduction()
        {
            EnsureStoryStyles();
            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float margin = Mathf.Min(24f, Mathf.Min(Screen.width, Screen.height) * 0.06f);
            float panelWidth = Mathf.Min(900f, Screen.width - margin * 2f);
            float panelHeight = Mathf.Min(570f, Screen.height - margin * 2f);
            Rect panel = new Rect(
                (Screen.width - panelWidth) * 0.5f,
                (Screen.height - panelHeight) * 0.5f,
                panelWidth,
                panelHeight);

            GUI.color = new Color(0.055f, 0.075f, 0.085f, 0.97f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = new Color(0.83f, 0.66f, 0.32f, 1f);
            GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 5f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float padding = Mathf.Clamp(
                Mathf.Min(panel.width * 0.055f, panel.height * 0.08f),
                12f,
                50f);
            Rect content = new Rect(
                panel.x + padding,
                panel.y + padding,
                panel.width - padding * 2f,
                panel.height - padding * 2f);
            int bodyFontSize = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Min(panel.width / 38f, panel.height / 16f)),
                14,
                22);
            storyTitleStyle.fontSize = Mathf.Clamp(bodyFontSize + 6, 18, 30);
            storyBodyStyle.fontSize = bodyFontSize;
            storyButtonStyle.fontSize = Mathf.Clamp(bodyFontSize + 1, 15, 23);
            float titleHeight = Mathf.Min(48f, content.height * 0.22f);
            float buttonHeight = Mathf.Min(48f, content.height * 0.24f);
            float sectionGap = Mathf.Min(14f, content.height * 0.06f);

            GUI.Label(
                new Rect(content.x, content.y, content.width, titleHeight),
                "រឿងរ៉ាវមុនចាប់ផ្ដើម",
                storyTitleStyle);

            const string story =
                "អ្នកបានឆ្លងភពមកកាន់ពិភពបុរាណ! ហើយអ្នកក៏បានចូលទៅកាន់តួអង្គមួយឈ្មោះថា Ericka។\n\n" +
                "ជីវិតរបស់នាងត្រូវបានចងភ្ជាប់ដោយបណ្ដាសាដ៏គ្រោះថ្នាក់ ដែលអាចឆក់យកជីវិតនាងបាន។ ដើម្បីសង្គ្រោះនាង អ្នកត្រូវដោះបណ្ដាសាជាមុនសិន។\n\n" +
                "អ្នកត្រូវធ្វើដំណើរទៅកាន់ប្រាសាទបុរាណមួយ ដែលត្រូវបានបោះបង់ចោលអស់រយៈពេលជាយូរមកហើយ។\n\n" +
                "ប្រសិនបើអ្នកត្រៀមខ្លួនហើយ សូមចុចប៊ូតុង Next ដើម្បីចាប់ផ្ដើមហ្គេម។";
            float bodyY = content.y + titleHeight + sectionGap;
            float bodyHeight = Mathf.Max(
                0f,
                content.height - titleHeight - buttonHeight - sectionGap * 2f);
            Rect bodyRect = new Rect(content.x, bodyY, content.width, bodyHeight);
            float storyHeight = storyBodyStyle.CalcHeight(new GUIContent(story), bodyRect.width - 18f);
            Rect storyContent = new Rect(
                0f,
                0f,
                Mathf.Max(0f, bodyRect.width - 18f),
                Mathf.Max(bodyRect.height, storyHeight));
            storyScrollPosition = GUI.BeginScrollView(
                bodyRect,
                storyScrollPosition,
                storyContent,
                false,
                storyHeight > bodyRect.height);
            GUI.Label(
                new Rect(0f, 0f, storyContent.width, storyHeight),
                story,
                storyBodyStyle);
            GUI.EndScrollView();

            float buttonWidth = Mathf.Min(260f, content.width);
            Rect buttonRect = new Rect(
                content.x + (content.width - buttonWidth) * 0.5f,
                content.y + content.height - buttonHeight,
                buttonWidth,
                buttonHeight);
            if (GUI.Button(buttonRect, "Next  |  ចាប់ផ្ដើមហ្គេម", storyButtonStyle))
            {
                BeginGame();
            }
        }

        private void EnsureStoryStyles()
        {
            if (storyBodyStyle != null)
            {
                return;
            }

            storyFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Khmer OS", "Khmer UI", "Khmer OS System" },
                24);
            if (storyFont == null)
            {
                storyFont = GUI.skin.font;
                Debug.LogWarning("A Khmer-capable font was not found; the story screen is using Unity's default font.", this);
            }

            storyTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = storyFont,
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.92f, 0.77f, 0.48f, 1f) }
            };
            storyBodyStyle = new GUIStyle(GUI.skin.label)
            {
                font = storyFont,
                fontSize = 20,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(0.94f, 0.94f, 0.91f, 1f) }
            };
            storyButtonStyle = new GUIStyle(GUI.skin.button)
            {
                font = storyFont,
                fontSize = 21,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
                hover = { textColor = new Color(1f, 0.88f, 0.58f, 1f) }
            };
        }

        private void BeginGame()
        {
            gameStarted = true;
            PlayerCameraController playerCamera = cameraTransform != null
                ? cameraTransform.GetComponent<PlayerCameraController>()
                : null;
            if (playerCamera != null)
            {
                playerCamera.SetInputEnabled(true);
            }
        }

        private void EnsurePlayerVisual()
        {
            Transform visualRoot = transform.Find("Player_RealisticVisual");
            if (visualRoot != null)
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.identity;

                Transform characterModel = visualRoot.Find("Erika Archer");
                if (characterModel != null)
                {
                    characterModel.localPosition = Vector3.zero;
                    characterModel.localRotation = Quaternion.identity;
                }
            }

            Renderer[] existingRenderers = GetComponentsInChildren<Renderer>(true);
            if (existingRenderers.Length > 0)
            {
                foreach (Renderer existingRenderer in existingRenderers)
                {
                    existingRenderer.enabled = true;
                    existingRenderer.forceRenderingOff = false;

                    Transform visualNode = existingRenderer.transform;
                    while (visualNode != null && visualNode != transform)
                    {
                        visualNode.gameObject.SetActive(true);
                        visualNode = visualNode.parent;
                    }
                }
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
