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
        private Vector3 promptWorldPosition;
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
            if (!gameplayEnabled || (gameManager != null && !gameManager.CanPlayerInteract))
            {
                currentInteractable = null;
                return;
            }

            if (playerCamera == null)
            {
                CachePlayerCamera();
                if (playerCamera == null)
                {
                    currentInteractable = null;
                    return;
                }
            }

            currentInteractable = FindNearbyInteractable(out Collider targetCollider);
            if (currentInteractable == null)
            {
                Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                currentInteractable = FindInteractable(ray, out targetCollider);
            }

            if (targetCollider != null)
            {
                Bounds bounds = targetCollider.bounds;
                promptWorldPosition = new Vector3(bounds.center.x, bounds.max.y + 0.2f, bounds.center.z);
            }
            if (currentInteractable is GemDiscoveryInteractable gem)
            {
                promptWorldPosition = gem.GetPromptPosition();
            }

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool interactPressed = keyboard != null && keyboard.eKey.wasPressedThisFrame;
            interactPressed |= gamepad != null && gamepad.buttonWest.wasPressedThisFrame;
            if (currentInteractable != null && interactPressed)
            {
                IInteractable interactable = currentInteractable;
                currentInteractable = null;
                interactable.Interact();
            }
        }

        private void OnGUI()
        {
            if (currentInteractable == null || playerCamera == null)
            {
                return;
            }

            Vector3 screenPosition = playerCamera.WorldToScreenPoint(promptWorldPosition);
            if (screenPosition.z <= 0f)
            {
                return;
            }

            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter,
                normal = new GUIStyleState { textColor = Color.white }
            };

            const float width = 280f;
            const float height = 32f;
            Rect labelRect = new Rect(
                screenPosition.x - width * 0.5f,
                Screen.height - screenPosition.y - height,
                width,
                height);
            string prompt = currentInteractable is IProximityInteractable
                ? currentInteractable.InteractionPrompt
                : "[E / X] " + currentInteractable.InteractionPrompt;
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

                IInteractable interactable = nearbyCollider.GetComponentInParent<IInteractable>();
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

                IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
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
