using UnityEngine;
using UnityEngine.InputSystem;

namespace ExitIsland.Blockout
{
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float interactionDistance = 3f;
        [SerializeField] private LayerMask interactionLayers = ~0;

        private Camera playerCamera;
        private LostInAngkorGameManager gameManager;
        private IInteractable currentInteractable;
        private bool warnedAboutCamera;
        private bool gameplayEnabled = true;

        private void Awake()
        {
            CachePlayerCamera();
            gameManager = FindFirstObjectByType<LostInAngkorGameManager>();
        }

        public void ConfigureGameManager(LostInAngkorGameManager manager)
        {
            gameManager = manager;
        }

        public void SetGameplayEnabled(bool enabled)
        {
            gameplayEnabled = enabled;
            if (!enabled)
            {
                currentInteractable = null;
            }
        }

        private void Update()
        {
            if (!CanProcessInteraction())
            {
                currentInteractable = null;
                return;
            }

            RefreshCurrentInteractable();
        }

        public void HandleInteractPressed()
        {
            if (!CanProcessInteraction())
            {
                return;
            }

            RefreshCurrentInteractable();
            if (currentInteractable == null)
            {
                return;
            }

            IInteractable interactable = currentInteractable;
            currentInteractable = null;
            interactable.Interact();
        }

        private bool CanProcessInteraction()
        {
            return gameplayEnabled && (gameManager == null || gameManager.CanPlayerInteract);
        }

        private void RefreshCurrentInteractable()
        {
            if (playerCamera == null)
            {
                CachePlayerCamera();
            }

            currentInteractable = FindNearbyInteractable(out _);
            if (currentInteractable == null && playerCamera != null)
            {
                Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                currentInteractable = FindInteractable(ray, out _);
            }
        }

        private void OnGUI()
        {
            if (!gameplayEnabled)
            {
                return;
            }

            string prompt;
            if (gameManager != null && !gameManager.CanPlayerInteract)
            {
                if (gameManager.State != LostInAngkorGameManager.SessionState.WaitingForStart)
                {
                    return;
                }

                prompt = "Start the adventure to interact";
            }
            else if (currentInteractable == null)
            {
                prompt = "No target nearby. Move closer, then press E.";
            }
            else
            {
                prompt = currentInteractable is IProximityInteractable
                    ? currentInteractable.InteractionPrompt
                    : "[E / X] " + currentInteractable.InteractionPrompt;
            }

            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                fontSize = Mathf.Clamp(Screen.width / 24, 12, 18),
                alignment = TextAnchor.MiddleCenter,
                normal = new GUIStyleState { textColor = Color.white }
            };

            float width = Mathf.Max(1f, Mathf.Min(420f, Screen.width - 16f));
            const float height = 52f;
            Rect labelRect = new Rect(
                (Screen.width - width) * 0.5f,
                Screen.height - height - 12f,
                width,
                height);
            GUI.Box(labelRect, prompt, style);
        }

        private IInteractable FindNearbyInteractable(out Collider targetCollider)
        {
            targetCollider = null;
            const float searchRadius = 12f;
            Vector3 searchOrigin = transform.position + Vector3.up * 0.9f;
            Collider[] nearbyColliders = Physics.OverlapSphere(
                searchOrigin,
                searchRadius,
                interactionLayers,
                QueryTriggerInteraction.Collide);

            IInteractable nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (Collider nearbyCollider in nearbyColliders)
            {
                if (nearbyCollider == null || IsPlayerCollider(nearbyCollider.transform))
                {
                    continue;
                }

                IInteractable interactable = GetInteractable(nearbyCollider);
                if (!(interactable is IProximityInteractable proximity) ||
                    !proximity.CanInteractFrom(transform.position))
                {
                    continue;
                }

                float distance = (nearbyCollider.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = interactable;
                    targetCollider = nearbyCollider;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        private IInteractable FindInteractable(Ray ray, out Collider targetCollider)
        {
            targetCollider = null;
            RaycastHit[] hits = Physics.RaycastAll(
                ray,
                interactionDistance,
                interactionLayers,
                QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

            foreach (RaycastHit hit in hits)
            {
                if (IsPlayerCollider(hit.transform))
                {
                    continue;
                }

                IInteractable interactable = GetInteractable(hit.collider);
                if (interactable != null)
                {
                    if (interactable is Behaviour behaviour && !behaviour.isActiveAndEnabled)
                    {
                        continue;
                    }

                    targetCollider = hit.collider;
                    return interactable;
                }

                return null;
            }

            return null;
        }

        private static IInteractable GetInteractable(Collider targetCollider)
        {
            DiamondCollectible diamond = targetCollider.GetComponentInParent<DiamondCollectible>();
            if (diamond == null)
            {
                GemDiscoveryInteractable gem =
                    targetCollider.GetComponentInParent<GemDiscoveryInteractable>();
                if (gem != null)
                {
                    diamond = gem.GetComponentInChildren<DiamondCollectible>(true);
                }
            }

            return diamond != null
                ? (IInteractable)diamond
                : targetCollider.GetComponentInParent<IInteractable>();
        }

        private bool IsPlayerCollider(Transform hitTransform)
        {
            return hitTransform == transform || hitTransform.IsChildOf(transform);
        }

        private void CachePlayerCamera()
        {
            playerCamera = GetComponentInChildren<Camera>(true);
            if (playerCamera == null && !warnedAboutCamera)
            {
                warnedAboutCamera = true;
                Debug.LogWarning("PlayerInteraction needs an active Camera under the player.", this);
            }
        }
    }
}
