using System.Collections;
using UnityEngine;

namespace ExitIsland.Blockout
{
    [RequireComponent(typeof(SphereCollider))]
    public class GemDiscoveryInteractable : MonoBehaviour, IProximityInteractable
    {
        [SerializeField] private TempleElement element;
        [SerializeField, Min(0.5f)] private float interactionDistance = 3.25f;
        [SerializeField] private TempleElementManager elementManager;
        [SerializeField] private LostInAngkorGameManager gameManager;
        [SerializeField] private SphereCollider detectionTrigger;

        private bool collected;
        private Vector3 originalScale;

        public TempleElement Element => element;
        public float InteractionDistance => interactionDistance;
        public bool IsCollected => collected;
        public bool IsUnlocked => elementManager != null && elementManager.IsUnlocked(element);

        public string InteractionPrompt
        {
            get
            {
                if (collected || (elementManager != null && elementManager.IsCollected(element)))
                {
                    return string.Empty;
                }

                return IsUnlocked ? "Press E to Collect Gem" : "Press E to Examine Gem";
            }
        }

        private void Awake()
        {
            originalScale = transform.localScale;
            ResolveManagers();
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
            TempleElement gemElement,
            float range)
        {
            elementManager = manager;
            gameManager = gameplayManager;
            element = gemElement;
            interactionDistance = Mathf.Max(0.5f, range);
            CacheTrigger();
        }

        private void ResolveManagers()
        {
            if (elementManager == null)
            {
                elementManager = FindFirstObjectByType<TempleElementManager>();
            }

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<LostInAngkorGameManager>();
            }
        }

        public bool CanInteractFrom(Vector3 position)
        {
            ResolveManagers();
            if (!isActiveAndEnabled || collected || gameManager == null ||
                !gameManager.CanPlayerInteract || elementManager == null ||
                elementManager.IsCollected(element))
            {
                return false;
            }

            Vector3 playerInteractionPoint = position + Vector3.up;
            Vector3 gemCenter = detectionTrigger != null
                ? detectionTrigger.transform.TransformPoint(detectionTrigger.center)
                : transform.position;
            float worldRange = interactionDistance + 0.35f;
            return (playerInteractionPoint - gemCenter).sqrMagnitude <= worldRange * worldRange;
        }

        public void Interact()
        {
            ResolveManagers();
            if (gameManager == null || elementManager == null || !gameManager.CanPlayerInteract)
            {
                return;
            }

            if (elementManager.IsUnlocked(element))
            {
                gameManager.CollectGem(this);
            }
            else
            {
                gameManager.OpenQuiz(this);
            }
        }

        public void MarkCollected()
        {
            if (collected)
            {
                return;
            }

            collected = true;
            originalScale = transform.localScale;
            StartCoroutine(PlayCollectionAnimation());
        }

        public void ResetGem()
        {
            StopAllCoroutines();
            collected = false;
            gameObject.SetActive(true);
            transform.localScale = originalScale;
            CacheTrigger();
        }

        public Vector3 GetPromptPosition()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return transform.position + Vector3.up;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return new Vector3(bounds.center.x, bounds.max.y + 0.2f, bounds.center.z);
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
                Vector3 scale = detectionTrigger.transform.lossyScale;
                float largestScale = Mathf.Max(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z));
                detectionTrigger.radius = interactionDistance / Mathf.Max(largestScale, 0.0001f);
            }
        }

        private IEnumerator PlayCollectionAnimation()
        {
            const float duration = 0.45f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float scale = 1f - Mathf.Clamp01(elapsed / duration);
                transform.localScale = originalScale * scale;
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
