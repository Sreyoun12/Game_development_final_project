using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
        [SerializeField] private LostInAngkorGameManager gameManager;

        [Header("Footstep audio")]
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField, Min(0.05f)] private float walkStepInterval = 0.46f;
        [SerializeField, Min(0.05f)] private float runStepInterval = 0.32f;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.65f;

        private CharacterController characterController;
        private PlayerInteraction playerInteraction;
        private AudioSource footstepAudioSource;
        private float nextFootstepTime;
        private int lastFootstepIndex = -1;
        private Collider fallbackStartGround;
        private Vector3 fallbackSpawnPoint;
        private Animator animator;
        private bool canAnimate;
        private bool hasMoveSpeedParameter;
        private bool hasJumpParameter;
        private bool hasGroundedParameter;
        private bool hasFallingParameter;
        private bool hasLandedParameter;
        private bool gameStarted;
        private bool movementEnabled;
        private bool wasGrounded = true;
        private Vector3 gameStartPosition;
        private Quaternion gameStartRotation;
        private Font storyFont;
        private GUIStyle storyTitleStyle;
        private GUIStyle storySubtitleStyle;
        private GUIStyle storyWelcomeStyle;
        private GUIStyle storyBodyStyle;
        private GUIStyle storyWarningStyle;
        private GUIStyle storyUrgencyStyle;
        private GUIStyle storyFooterStyle;
        private GUIStyle storyButtonStyle;
        private Texture2D storyButtonBackground;
        private Vector2 storyScrollPosition;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;

        private void Awake()
        {
            gameStarted = false;
            movementEnabled = false;
            EnsurePlayerVisual();
            characterController = GetComponent<CharacterController>();
            footstepAudioSource = GetComponent<AudioSource>();
            if (footstepAudioSource == null)
            {
                footstepAudioSource = gameObject.AddComponent<AudioSource>();
            }
            footstepAudioSource.playOnAwake = false;
            footstepAudioSource.spatialBlend = 0f;

            playerInteraction = GetComponent<PlayerInteraction>();
            characterController.radius = Mathf.Min(characterController.radius, 0.35f);
            characterController.skinWidth = Mathf.Min(
                characterController.skinWidth,
                Mathf.Max(0.01f, characterController.radius * 0.1f));
            characterController.stepOffset = Mathf.Min(
                characterController.height * 0.5f,
                Mathf.Max(characterController.stepOffset, 0.55f));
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
            hasLandedParameter = HasAnimatorParameter(animator, "Landed", AnimatorControllerParameterType.Trigger);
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
            if (playerInteraction == null)
            {
                playerInteraction = gameObject.AddComponent<PlayerInteraction>();
            }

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
            EnsureBayonEntranceGateColliders();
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
            gameStartPosition = transform.position;
            gameStartRotation = transform.rotation;
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<LostInAngkorGameManager>();
            }
            ValidateBlockoutInPlayMode();
        }

        private static void EnsureBayonEntranceGateColliders()
        {
            GameObject gate = GameObject.Find("Bayon_Entrance_Gate");
            if (gate == null)
            {
                return;
            }

            MeshCollider combinedCollider = gate.GetComponent<MeshCollider>();
            if (combinedCollider == null || combinedCollider.sharedMesh == null ||
                !combinedCollider.sharedMesh.name.Contains("Bayon_Entrance_Gate_Collision"))
            {
                return;
            }

            MeshFilter[] meshFilters = gate.GetComponentsInChildren<MeshFilter>(true);
            int colliderCount = 0;
            foreach (MeshFilter meshFilter in meshFilters)
            {
                if (meshFilter == null || meshFilter.transform == gate.transform ||
                    meshFilter.sharedMesh == null || meshFilter.GetComponent<Renderer>() == null)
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
                meshCollider.enabled = true;
                colliderCount++;
            }

            if (colliderCount == 0)
            {
                return;
            }

            combinedCollider.enabled = false;
            Physics.SyncTransforms();
            Debug.Log(
                $"Replaced the Bayon entrance's combined blocker with {colliderCount} mesh colliders so its doorway follows the visible geometry.",
                gate);
        }

        private void OnDestroy()
        {
            if (storyButtonBackground != null)
            {
                Destroy(storyButtonBackground);
            }
        }

        private void Update()
        {
            if (!gameStarted || !movementEnabled)
            {
                return;
            }

            if (DiamondCollectible.ActivePrompt != null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool interactPressed = keyboard != null && keyboard.eKey.wasPressedThisFrame;
            interactPressed |= gamepad != null && gamepad.buttonWest.wasPressedThisFrame;
            if (interactPressed)
            {
                if (playerInteraction != null)
                {
                    playerInteraction.HandleInteractPressed();
                }
            }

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
                    animator.SetBool("Falling", !grounded && verticalVelocity < -0.5f);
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
            bool groundedAfterMove = characterController.isGrounded;
            if (!wasGrounded && groundedAfterMove && canAnimate && hasLandedParameter)
            {
                animator.SetTrigger("Landed");
            }
            wasGrounded = groundedAfterMove;
            PlayFootstepIfDue(groundedAfterMove, sprinting);
        }

        private void PlayFootstepIfDue(bool grounded, bool sprinting)
        {
            if (!grounded || horizontalVelocity.sqrMagnitude < 0.25f ||
                footstepClips == null || footstepClips.Length == 0)
            {
                nextFootstepTime = 0f;
                return;
            }

            if (Time.time < nextFootstepTime)
            {
                return;
            }

            int clipIndex = Random.Range(0, footstepClips.Length);
            if (footstepClips.Length > 1 && clipIndex == lastFootstepIndex)
            {
                clipIndex = (clipIndex + 1) % footstepClips.Length;
            }

            AudioClip clip = footstepClips[clipIndex];
            if (clip != null)
            {
                footstepAudioSource.PlayOneShot(clip, footstepVolume);
            }

            lastFootstepIndex = clipIndex;
            nextFootstepTime = Time.time + (sprinting ? runStepInterval : walkStepInterval);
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
            }
        }

        private void DrawStoryIntroduction()
        {
            EnsureStoryStyles();
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float margin = Mathf.Clamp(Screen.width * 0.013f, 8f, 20f);
            float contentWidth = Mathf.Max(0f, Screen.width - margin * 2f);
            int bodyFontSize = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Min(Screen.width / 45f, Screen.height / 43f)),
                12,
                20);
            storyTitleStyle.fontSize = Mathf.Clamp(bodyFontSize + 8, 20, 30);
            storySubtitleStyle.fontSize = Mathf.Clamp(bodyFontSize + 2, 15, 23);
            storyWelcomeStyle.fontSize = Mathf.Clamp(bodyFontSize + 2, 15, 23);
            storyBodyStyle.fontSize = bodyFontSize;
            storyWarningStyle.fontSize = bodyFontSize;
            storyUrgencyStyle.fontSize = Mathf.Clamp(bodyFontSize + 8, 19, 28);
            storyFooterStyle.fontSize = Mathf.Clamp(bodyFontSize + 1, 14, 22);
            storyButtonStyle.fontSize = Mathf.Clamp(bodyFontSize + 2, 15, 23);

            float y = 8f;
            float titleHeight = storyTitleStyle.CalcHeight(
                new GUIContent("EXIT ISLAND"),
                contentWidth);
            GUI.Label(new Rect(margin, y, contentWidth, titleHeight), "EXIT ISLAND", storyTitleStyle);
            y += titleHeight + 4f;

            const string subtitle = "THE FORGOTTEN KINGDOM";
            float subtitleHeight = storySubtitleStyle.CalcHeight(new GUIContent(subtitle), contentWidth);
            GUI.Label(new Rect(margin, y, contentWidth, subtitleHeight), subtitle, storySubtitleStyle);
            y += subtitleHeight + 20f;

            Color gold = new Color(0.72f, 0.56f, 0.25f, 1f);
            GUI.color = gold;
            GUI.DrawTexture(new Rect(margin, y, contentWidth, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            y += 32f;

            const string welcome = "Welcome to the Forgotten Kingdom, You Are the Chosen One.";
            float welcomeHeight = storyWelcomeStyle.CalcHeight(new GUIContent(welcome), contentWidth);
            GUI.Label(new Rect(margin, y, contentWidth, welcomeHeight), welcome, storyWelcomeStyle);
            y += welcomeHeight + 14f;

            const string opening =
                "You have entered the Forgotten Kingdom, a mysterious empire hidden from the outside world.";
            const string escape = "There is only one way to escape.";
            const string gems =
                "Three sacred diamonds are hidden across the island. Explore, solve their riddles, and collect them all.";
            const string sanctuary =
                "Once you have collected all three, find the final altar and place the diamonds to awaken the Ancient Heart.";
            const string gateway = "Only then will the gateway to your world open.";
            const string warning = "But beware...";
            const string timeRunningOut = "Your time is running out.";
            const string timeLimit = "YOU HAVE ONLY 15 MINUTES.";
            const string consequence = "If you fail, you will remain trapped in this Island of Forgot Kingdom forever.";

            float footerRuleY = Screen.height - 126f;
            float bodyHeight = Mathf.Max(0f, footerRuleY - y - 10f);
            Rect bodyRect = new Rect(margin, y, contentWidth, bodyHeight);
            float bodyWidth = Mathf.Max(0f, contentWidth - 12f);
            float contentY = 0f;
            AddStoryParagraphHeight(opening, storyBodyStyle, bodyWidth, ref contentY, 8f);
            AddStoryParagraphHeight(escape, storyBodyStyle, bodyWidth, ref contentY, 14f);
            AddStoryParagraphHeight(gems, storyBodyStyle, bodyWidth, ref contentY, 14f);
            AddStoryParagraphHeight(sanctuary, storyBodyStyle, bodyWidth, ref contentY, 14f);
            AddStoryParagraphHeight(gateway, storyBodyStyle, bodyWidth, ref contentY, 14f);
            AddStoryParagraphHeight(warning, storyBodyStyle, bodyWidth, ref contentY, 8f);
            AddStoryParagraphHeight(timeRunningOut, storyWarningStyle, bodyWidth, ref contentY, 10f);
            AddStoryParagraphHeight(timeLimit, storyUrgencyStyle, bodyWidth, ref contentY, 10f);
            AddStoryParagraphHeight(consequence, storyBodyStyle, bodyWidth, ref contentY, 0f);
            float contentHeight = Mathf.Max(bodyHeight, contentY);
            storyScrollPosition = GUI.BeginScrollView(
                bodyRect,
                storyScrollPosition,
                new Rect(0f, 0f, bodyWidth, contentHeight),
                false,
                contentHeight > bodyHeight);
            contentY = 0f;
            Rect scrollContentRect = new Rect(0f, 0f, bodyWidth, contentHeight);
            DrawStoryParagraph(opening, storyBodyStyle, scrollContentRect, bodyWidth, ref contentY, 8f);
            DrawStoryParagraph(escape, storyBodyStyle, scrollContentRect, bodyWidth, ref contentY, 14f);
            DrawStoryParagraph(gems, storyBodyStyle, scrollContentRect, bodyWidth, ref contentY, 14f);
            DrawStoryParagraph(sanctuary, storyBodyStyle, scrollContentRect, bodyWidth, ref contentY, 14f);
            DrawStoryParagraph(gateway, storyBodyStyle, scrollContentRect, bodyWidth, ref contentY, 14f);
            DrawStoryParagraph(warning, storyBodyStyle, scrollContentRect, bodyWidth, ref contentY, 8f);
            DrawStoryParagraph(timeRunningOut, storyWarningStyle, scrollContentRect, bodyWidth, ref contentY, 10f);
            DrawStoryParagraph(timeLimit, storyUrgencyStyle, scrollContentRect, bodyWidth, ref contentY, 10f);
            DrawStoryParagraph(consequence, storyBodyStyle, scrollContentRect, bodyWidth, ref contentY, 0f);
            GUI.EndScrollView();

            GUI.color = gold;
            GUI.DrawTexture(new Rect(margin, footerRuleY, contentWidth, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            const string footer = "Your adventure begins now.";
            float footerHeight = storyFooterStyle.CalcHeight(new GUIContent(footer), contentWidth);
            GUI.Label(
                new Rect(margin, footerRuleY + 18f, contentWidth, footerHeight),
                footer,
                storyFooterStyle);

            Rect buttonRect = new Rect(
                margin,
                Screen.height - 66f,
                contentWidth,
                52f);
            if (GUI.Button(buttonRect, "BEGIN ADVENTURE", storyButtonStyle))
            {
                gameManager?.PlayButtonClick();
                BeginGame();
            }
        }

        private static void DrawStoryParagraph(
            string text,
            GUIStyle style,
            Rect viewport,
            float width,
            ref float y,
            float spacing)
        {
            float height = style.CalcHeight(new GUIContent(text), width);
            GUI.Label(new Rect(viewport.x, viewport.y + y, width, height), text, style);
            y += height + spacing;
        }

        private static void AddStoryParagraphHeight(
            string text,
            GUIStyle style,
            float width,
            ref float height,
            float spacing)
        {
            height += style.CalcHeight(new GUIContent(text), width) + spacing;
        }

        private void EnsureStoryStyles()
        {
            if (storyBodyStyle != null)
            {
                return;
            }

            storyFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Arial", "Segoe UI" },
                24);
            if (storyFont == null)
            {
                storyFont = GUI.skin.font;
                Debug.LogWarning("A system font was not found; the story screen is using Unity's default font.", this);
            }

            storyTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = storyFont,
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.92f, 0.77f, 0.48f, 1f) }
            };
            storySubtitleStyle = new GUIStyle(storyTitleStyle)
            {
                fontSize = 20,
                fontStyle = FontStyle.Normal,
                normal = { textColor = new Color(0.92f, 0.72f, 0.32f, 1f) }
            };
            storyBodyStyle = new GUIStyle(GUI.skin.label)
            {
                font = storyFont,
                fontSize = 20,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(0.94f, 0.94f, 0.91f, 1f) }
            };
            storyWelcomeStyle = new GUIStyle(storyBodyStyle)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            storyWarningStyle = new GUIStyle(storyBodyStyle)
            {
                fontStyle = FontStyle.Bold
            };
            storyUrgencyStyle = new GUIStyle(storyWelcomeStyle)
            {
                fontSize = 26,
                normal = { textColor = new Color(0.9f, 0.29f, 0.24f, 1f) }
            };
            storyFooterStyle = new GUIStyle(storyWelcomeStyle)
            {
                fontSize = 20,
                fontStyle = FontStyle.BoldAndItalic,
                normal = { textColor = new Color(0.92f, 0.72f, 0.32f, 1f) }
            };
            storyButtonBackground = new Texture2D(1, 1);
            storyButtonBackground.SetPixel(0, 0, new Color(0.61f, 0.46f, 0.2f, 1f));
            storyButtonBackground.Apply();
            storyButtonStyle = new GUIStyle(GUI.skin.button)
            {
                font = storyFont,
                fontSize = 21,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = storyButtonBackground, textColor = Color.white },
                hover = { background = storyButtonBackground, textColor = Color.white },
                active = { background = storyButtonBackground, textColor = Color.white },
            };
        }

        private void BeginGame()
        {
            gameStarted = true;
            movementEnabled = true;
            PlayerCameraController playerCamera = cameraTransform != null
                ? cameraTransform.GetComponent<PlayerCameraController>()
                : null;
            if (playerCamera != null)
            {
                playerCamera.SetInputEnabled(true);
            }

            if (gameManager != null)
            {
                gameManager.BeginAdventure();
            }
        }

        public void ConfigureGameManager(LostInAngkorGameManager manager)
        {
            gameManager = manager;
            if (playerInteraction == null)
            {
                playerInteraction = GetComponent<PlayerInteraction>();
            }
        }

        public void SetGameplayEnabled(bool enabled)
        {
            movementEnabled = enabled;
            if (!enabled)
            {
                horizontalVelocity = Vector3.zero;
                verticalVelocity = 0f;
            }

            PlayerCameraController playerCamera = cameraTransform != null
                ? cameraTransform.GetComponent<PlayerCameraController>()
                : null;
            if (playerCamera != null)
            {
                playerCamera.SetInputEnabled(enabled);
            }
        }

        public void ShowIntroduction()
        {
            gameStarted = false;
            SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void RestartGameplay()
        {
            Time.timeScale = 1f;
            gameStarted = true;
            movementEnabled = true;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            characterController.enabled = false;
            transform.SetPositionAndRotation(gameStartPosition, gameStartRotation);
            characterController.enabled = true;
            Physics.SyncTransforms();
            wasGrounded = true;

            PlayerCameraController playerCamera = cameraTransform != null
                ? cameraTransform.GetComponent<PlayerCameraController>()
                : null;
            if (playerCamera != null)
            {
                playerCamera.SnapBehindTarget();
                playerCamera.SetInputEnabled(true);
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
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