using System;
using UnityEngine;

namespace ExitIsland.Blockout
{
    public class TempleElementManager : MonoBehaviour
    {
        [SerializeField] private bool fireCollected;
        [SerializeField] private bool waterCollected;
        [SerializeField] private bool windCollected;
        [SerializeField] private bool earthCollected;

        private bool allElementsEventRaised;

        public event Action<TempleElement> ElementCollected;
        public event Action AllElementsCollected;

        public bool FireCollected => fireCollected;
        public bool WaterCollected => waterCollected;
        public bool WindCollected => windCollected;
        public bool EarthCollected => earthCollected;
        public bool HasCollectedAll => fireCollected && waterCollected && windCollected && earthCollected;

        public bool IsCollected(TempleElement element)
        {
            return element switch
            {
                TempleElement.Fire => fireCollected,
                TempleElement.Water => waterCollected,
                TempleElement.Wind => windCollected,
                TempleElement.Earth => earthCollected,
                _ => false
            };
        }

        public bool TryCollect(TempleElement element)
        {
            if (IsCollected(element))
            {
                return false;
            }

            switch (element)
            {
                case TempleElement.Fire:
                    fireCollected = true;
                    break;
                case TempleElement.Water:
                    waterCollected = true;
                    break;
                case TempleElement.Wind:
                    windCollected = true;
                    break;
                case TempleElement.Earth:
                    earthCollected = true;
                    break;
                default:
                    Debug.LogWarning("Unknown temple element: " + element, this);
                    return false;
            }

            ElementCollected?.Invoke(element);
            if (HasCollectedAll && !allElementsEventRaised)
            {
                allElementsEventRaised = true;
                AllElementsCollected?.Invoke();
            }

            return true;
        }

        private void OnGUI()
        {
            const float width = 220f;
            const float height = 132f;
            Rect panel = new Rect(16f, 16f, width, height);
            GUI.Box(panel, "Temple Elements");

            GUIStyle itemStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                normal = new GUIStyleState { textColor = Color.white }
            };

            DrawElement(itemStyle, panel, 0, "Fire", fireCollected);
            DrawElement(itemStyle, panel, 1, "Water", waterCollected);
            DrawElement(itemStyle, panel, 2, "Wind", windCollected);
            DrawElement(itemStyle, panel, 3, "Earth", earthCollected);
        }

        private static void DrawElement(GUIStyle style, Rect panel, int row, string label, bool collected)
        {
            string mark = collected ? "[X] " : "[ ] ";
            GUI.Label(
                new Rect(panel.x + 16f, panel.y + 30f + row * 23f, panel.width - 32f, 24f),
                mark + label,
                style);
        }
    }
}
