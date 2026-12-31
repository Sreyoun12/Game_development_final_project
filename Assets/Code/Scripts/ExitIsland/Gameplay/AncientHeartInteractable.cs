using UnityEngine;

namespace ExitIsland.Blockout
{
    [RequireComponent(typeof(SphereCollider))]
    public class AncientHeartInteractable : MonoBehaviour, IProximityInteractable
    {
        [SerializeField, Min(0.5f)] private float interactionDistance = 3f;
        [SerializeField] private TempleElementManager elementManager;
        [SerializeField] private LostInAngkorGameManager gameManager;
        [SerializeField] private VictoryAltar victoryAltar;
        [SerializeField] private SphereCollider detectionTrigger;
        private bool activationRequested;

        public float InteractionDistance => interactionDistance;

        public string InteractionPrompt
        {
            get
            {
                if (gameManager == null || !gameManager.CanPlayerInteract)
                {
                    return string.Empty;
                }

                if (elementManager == null || !elementManager.HasCollectedAll)
                {
                    return "Collect all three diamonds to awaken the Ancient Heart.";
                }

                return activationRequested || (victoryAltar != null && victoryAltar.IsActivated)
                    ? string.Empty
                    : "Press E to place the three diamonds.";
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
            LostInAngkorGameManager gameplayManager,
            VictoryAltar altar,
            float range)
        {
            elementManager = manager;
            gameManager = gameplayManager;
            victoryAltar = altar;
            activationRequested = false;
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
            if (activationRequested || gameManager == null || elementManager == null ||
                !gameManager.CanPlayerInteract || !elementManager.HasCollectedAll)
            {
                return;
            }

            if (victoryAltar == null)
            {
                Debug.LogError("AncientHeartInteractable needs a VictoryAltar reference.", this);
                return;
            }

            activationRequested = victoryAltar.TryPlaceDiamonds();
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
