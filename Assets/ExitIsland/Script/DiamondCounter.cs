using UnityEngine;

namespace ExitIsland.Blockout
{
    public class DiamondCounter : MonoBehaviour
    {
        [SerializeField] private int count;

        public static DiamondCounter Instance { get; private set; }

        public int Count => count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static DiamondCounter GetOrCreate()
        {
            if (Instance != null)
            {
                return Instance;
            }

            GameObject counterObject = new GameObject("DiamondCounter");
            return counterObject.AddComponent<DiamondCounter>();
        }

        public void Collect(int amount = 1)
        {
            count += Mathf.Max(1, amount);
        }

        public void ResetCount()
        {
            count = 0;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnGUI()
        {
            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 32,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                normal = new GUIStyleState { textColor = Color.cyan }
            };

            Rect labelRect = new Rect(Screen.width - 290f, 24f, 266f, 54f);
            GUI.Box(labelRect, "Diamonds: " + count, style);
        }
    }
}
