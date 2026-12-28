using UnityEngine;

namespace ExitIsland.Blockout
{
    [RequireComponent(typeof(SphereCollider))]
    public class AncientHeartInteractable : MonoBehaviour, IProximityInteractable
    {
        [SerializeField, Min(0.5f)] private float interactionDistance = 3f;
        [SerializeField] private TempleElementManager elementManager;
        [SerializeField] private TempleGateUnlockController gateway;
        [SerializeField] private LostInAngkorGameManager gameManager;
        [SerializeField] private SphereCollider detectionTrigger;

        public float InteractionDistance => interactionDistance;

        public string InteractionPrompt
        {
            get
            {
                if (gameManager == null || !gameManager.CanPlayerInteract)
                {
                    return string.Empty;
                }

                return elementManager != null && elementManager.HasCollectedAll
                    ? "Press E to activate the Ancient Heart"
                    : "Collect all four gems to awaken the Ancient Heart";
            }
        }

        private void Awake()
        {
            CacheTrigger();
        }

        private void OnValidate()
        {
            interactionDistance = Mathf.Max(0.5f, interactionDistance);
            CacheTrigger();
        }

        public void Configure(
            TempleElementManager manager,
            TempleGateUnlockController gatewayController,
            LostInAngkorGameManager gameplayManager,
            float range)
        {
            elementManager = manager;
            gateway = gatewayController;
            gameManager = gameplayManager;
            interactionDistance = Mathf.Max(0.5f, range);
            CacheTrigger();
        }

        public bool CanInteractFrom(Vector3 position)
        {
            if (!isActiveAndEnabled || gameManager == null || !gameManager.CanPlayerInteract)
            {
                return false;
            }

            return (position - transform.position).sqrMagnitude <= interactionDistance * interactionDistance;
        }

        public void Interact()
        {
            if (gameManager != null && elementManager != null &&
                elementManager.HasCollectedAll && gateway != null)
            {
                gameManager.TryActivateGateway(gateway);
            }
        }

        private void CacheTrigger()
        {
            if (detectionTrigger == null)
            {
                detectionTrigger = GetComponent<SphereCollider>();
            }

            if (detectionTrigger != null)
            {
                detectionTrigger.isTrigger = true;
                detectionTrigger.radius = interactionDistance;
            }
        }
    }
}
