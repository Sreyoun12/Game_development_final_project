using UnityEngine;

namespace ExitIsland.Blockout
{
    public class TempleGateUnlockController : MonoBehaviour
    {
        [SerializeField] private TempleElementManager elementManager;
        [SerializeField] private Transform gate;
        [SerializeField, Min(0f)] private float openingDistance = 4f;
        [SerializeField, Min(0.01f)] private float openingDuration = 1.25f;
        [SerializeField] private Collider[] gateColliders;

        private Vector3 closedLocalPosition;
        private float openingProgress;
        private bool opening;
        private bool opened;

        private void Awake()
        {
            if (gate == null)
            {
                gate = transform;
            }

            if (elementManager == null)
            {
                elementManager = FindFirstObjectByType<TempleElementManager>();
            }

            if (gateColliders == null || gateColliders.Length == 0)
            {
                gateColliders = gate.GetComponentsInChildren<Collider>(true);
            }

            closedLocalPosition = gate.localPosition;
        }

        private void OnEnable()
        {
            if (elementManager != null)
            {
                elementManager.AllElementsCollected += BeginOpening;
            }
        }

        private void Start()
        {
            if (elementManager == null)
            {
                Debug.LogWarning("TempleGateUnlockController needs a TempleElementManager reference.", this);
                return;
            }

            if (elementManager.HasCollectedAll)
            {
                BeginOpening();
            }
        }

        private void OnDisable()
        {
            if (elementManager != null)
            {
                elementManager.AllElementsCollected -= BeginOpening;
            }
        }

        private void Update()
        {
            if (!opening)
            {
                return;
            }

            openingProgress += Time.deltaTime / openingDuration;
            float easedProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(openingProgress));
            gate.localPosition = closedLocalPosition + Vector3.up * (openingDistance * easedProgress);

            if (openingProgress >= 1f)
            {
                opening = false;
                opened = true;
                foreach (Collider gateCollider in gateColliders)
                {
                    if (gateCollider != null)
                    {
                        gateCollider.enabled = false;
                    }
                }
            }
        }

        private void BeginOpening()
        {
            if (opened || opening || gate == null)
            {
                return;
            }

            openingProgress = 0f;
            opening = true;
        }
    }
}
