using UnityEngine;

namespace ExitIsland.Blockout
{
    public class CavePuzzleInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Activate cave puzzle";
        [SerializeField] private IslandProgression progression;
        [SerializeField] private GameObject chamberGate;

        public bool IsCompleted { get; private set; }
        public string InteractionPrompt
        {
            get
            {
                if (IsCompleted)
                {
                    return "Passage opened";
                }

                if (progression != null && !progression.HasTempleClue)
                {
                    return "Find the temple clue first";
                }

                return prompt;
            }
        }

        private Renderer puzzleRenderer;
        private Material puzzleMaterial;

        private void Awake()
        {
            if (progression == null)
            {
                progression = FindFirstObjectByType<IslandProgression>();
            }

            if (chamberGate == null)
            {
                GameObject gate = GameObject.Find("CaveChamberDivider");
                if (gate != null)
                {
                    chamberGate = gate;
                }
            }

            puzzleRenderer = GetComponent<Renderer>();
            if (puzzleRenderer != null)
            {
                puzzleMaterial = puzzleRenderer.material;
            }
        }

        public void Configure(IslandProgression islandProgression, GameObject gate)
        {
            progression = islandProgression;
            chamberGate = gate;
        }

        public void Interact()
        {
            if (progression == null)
            {
                Debug.LogError("Cave puzzle cannot progress: IslandProgression is missing.");
                return;
            }

            if (!progression.HasTempleClue || IsCompleted)
            {
                return;
            }

            if (chamberGate == null)
            {
                Debug.LogError("Cave puzzle cannot open the inner passage: CaveChamberDivider is missing.");
                return;
            }

            if (!progression.TrySolveCavePuzzle())
            {
                return;
            }

            IsCompleted = true;
            chamberGate.SetActive(false);
            if (puzzleMaterial != null)
            {
                puzzleMaterial.EnableKeyword("_EMISSION");
                puzzleMaterial.SetColor("_EmissionColor", new Color(0.35f, 1f, 0.85f) * 2f);
                puzzleMaterial.color = new Color(0.45f, 1f, 0.82f);
            }
        }
    }
}
