using UnityEngine;

namespace ExitIsland.Blockout
{
    public class IslandProgression : MonoBehaviour
    {
        public bool HasTempleClue { get; private set; }
        public bool CavePuzzleSolved { get; private set; }
        public bool RelicRecovered { get; private set; }

        public string CurrentObjective
        {
            get
            {
                if (!HasTempleClue)
                {
                    return "Find the clue at the temple altar.";
                }

                if (!CavePuzzleSolved)
                {
                    return "Use the clue to activate the cave mechanism.";
                }

                if (!RelicRecovered)
                {
                    return "Follow the cave passage and recover the waterfall relic.";
                }

                return "Relic recovered. Exploration complete!";
            }
        }

        public void DiscoverTempleClue()
        {
            if (HasTempleClue)
            {
                return;
            }

            HasTempleClue = true;
            Debug.Log("Exit Island objective updated: temple clue discovered.");
        }

        public bool TrySolveCavePuzzle()
        {
            if (!HasTempleClue || CavePuzzleSolved)
            {
                return false;
            }

            CavePuzzleSolved = true;
            Debug.Log("Exit Island objective updated: cave passage opened.");
            return true;
        }

        public bool TryRecoverRelic()
        {
            if (!CavePuzzleSolved || RelicRecovered)
            {
                return false;
            }

            RelicRecovered = true;
            Debug.Log("Exit Island objective complete: waterfall relic recovered.");
            return true;
        }

        private void OnGUI()
        {
            GUI.Label(
                new Rect(12f, 105f, 520f, 30f),
                "Objective: " + CurrentObjective,
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    normal = new GUIStyleState { textColor = Color.white }
                });
        }
    }
}
