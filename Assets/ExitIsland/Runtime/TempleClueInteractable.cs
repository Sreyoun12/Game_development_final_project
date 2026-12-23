using UnityEngine;

namespace ExitIsland.Blockout
{
    public class TempleClueInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private IslandProgression progression;
        [SerializeField] private string prompt = "Read the temple inscription";

        private Material clueMaterial;

        public string InteractionPrompt =>
            progression != null && progression.HasTempleClue ? "Inscription understood" : prompt;

        private void Awake()
        {
            if (progression == null)
            {
                progression = FindFirstObjectByType<IslandProgression>();
            }

            // The altar's original blockout renderer is hidden after the P&W pedestal
            // replacement. Use the visible pedestal renderer so the clue glow remains visible.
            Renderer clueRenderer = GetComponent<Renderer>();
            if (clueRenderer == null || !clueRenderer.enabled)
            {
                Renderer childRenderer = GetComponentInChildren<Renderer>(true);
                if (childRenderer != null) clueRenderer = childRenderer;
            }
            if (clueRenderer != null)
            {
                clueMaterial = clueRenderer.material;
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
                Debug.LogError("Temple clue cannot progress: IslandProgression is missing.");
                return;
            }

            if (progression.HasTempleClue)
            {
                return;
            }

            progression.DiscoverTempleClue();
            if (clueMaterial != null)
            {
                clueMaterial.EnableKeyword("_EMISSION");
                clueMaterial.SetColor("_EmissionColor", new Color(1f, 0.62f, 0.16f) * 1.5f);
            }
        }
    }
}
