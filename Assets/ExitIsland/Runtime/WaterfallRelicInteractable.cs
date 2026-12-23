using UnityEngine;

namespace ExitIsland.Blockout
{
    public class WaterfallRelicInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private IslandProgression progression;

        private Material relicMaterial;

        public string InteractionPrompt
        {
            get
            {
                if (progression == null || !progression.CavePuzzleSolved)
                {
                    return "The relic is dormant";
                }

                return progression.RelicRecovered ? "Relic recovered" : "Recover the waterfall relic";
            }
        }

        private void Awake()
        {
            if (progression == null)
            {
                progression = FindFirstObjectByType<IslandProgression>();
            }

            Renderer relicRenderer = GetComponent<Renderer>();
            if (relicRenderer != null)
            {
                relicMaterial = relicRenderer.material;
            }
        }

        public void Configure(IslandProgression islandProgression)
        {
            progression = islandProgression;
        }

        public void Interact()
        {
            if (progression == null)
            {
                Debug.LogError("Waterfall relic cannot progress: IslandProgression is missing.");
                return;
            }

            if (!progression.TryRecoverRelic())
            {
                return;
            }

            if (relicMaterial != null)
            {
                relicMaterial.EnableKeyword("_EMISSION");
                relicMaterial.SetColor("_EmissionColor", new Color(0.35f, 1f, 0.85f) * 2f);
            }
        }
    }
}
