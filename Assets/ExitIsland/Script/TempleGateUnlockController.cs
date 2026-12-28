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
        private bool[] initiallyEnabledColliders;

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
            initiallyEnabledColliders = new bool[gateColliders.Length];
            for (int i = 0; i < gateColliders.Length; i++)
            {
                initiallyEnabledColliders[i] = gateColliders[i] != null && gateColliders[i].enabled;
            }
        }

        private void Start()
        {
            if (elementManager == null)
            {
                Debug.LogWarning("TempleGateUnlockController needs a TempleElementManager reference.", this);
            }
        }

        public void Configure(TempleElementManager manager, Transform gateway)
        {
            elementManager = manager;
            if (gateway != null)
            {
                gate = gateway;
            }
        }

        public bool TryOpenGateway()
        {
            if (elementManager == null || !elementManager.HasCollectedAll || opened || opening)
            {
                return false;
            }

            BeginOpening();
            return true;
        }

        public void ResetGateway()
        {
            opening = false;
            opened = false;
            openingProgress = 0f;
            if (gate != null)
            {
                gate.localPosition = closedLocalPosition;
            }

            for (int i = 0; i < gateColliders.Length; i++)
            {
                if (gateColliders[i] != null)
                {
                    gateColliders[i].enabled = initiallyEnabledColliders[i];
                }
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
