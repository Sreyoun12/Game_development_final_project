using System;
using UnityEngine;

namespace ExitIsland.Blockout
{
    public class TempleElementManager : MonoBehaviour
    {
        [SerializeField] private bool fireUnlocked;
        [SerializeField] private bool waterUnlocked;
        [SerializeField] private bool windUnlocked;
        [SerializeField] private bool earthUnlocked;
        [SerializeField] private bool fireCollected;
        [SerializeField] private bool waterCollected;
        [SerializeField] private bool windCollected;
        [SerializeField] private bool earthCollected;

        private bool allElementsEventRaised;

        public event Action<TempleElement> ElementUnlocked;
        public event Action<TempleElement> ElementCollected;
        public event Action AllElementsCollected;

        public int CollectedCount =>
            (fireCollected ? 1 : 0) +
            (waterCollected ? 1 : 0) +
            (windCollected ? 1 : 0) +
            (earthCollected ? 1 : 0);

        public bool FireCollected => fireCollected;
        public bool WaterCollected => waterCollected;
        public bool WindCollected => windCollected;
        public bool EarthCollected => earthCollected;
        public bool HasCollectedAll => fireCollected && waterCollected && windCollected && earthCollected;

        private void Awake()
        {
            ResetProgress();
        }

        public bool IsUnlocked(TempleElement element)
        {
            return element switch
            {
                TempleElement.Fire => fireUnlocked,
                TempleElement.Water => waterUnlocked,
                TempleElement.Wind => windUnlocked,
                TempleElement.Earth => earthUnlocked,
                _ => false
            };
        }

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

        public bool TryUnlock(TempleElement element)
        {
            if (IsUnlocked(element) || IsCollected(element))
            {
                return false;
            }

            switch (element)
            {
                case TempleElement.Fire:
                    fireUnlocked = true;
                    break;
                case TempleElement.Water:
                    waterUnlocked = true;
                    break;
                case TempleElement.Wind:
                    windUnlocked = true;
                    break;
                case TempleElement.Earth:
                    earthUnlocked = true;
                    break;
                default:
                    Debug.LogWarning("Unknown temple element: " + element, this);
                    return false;
            }

            ElementUnlocked?.Invoke(element);
            return true;
        }

        public bool TryCollect(TempleElement element)
        {
            if (!IsUnlocked(element) || IsCollected(element))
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

        public void ResetProgress()
        {
            fireUnlocked = false;
            waterUnlocked = false;
            windUnlocked = false;
            earthUnlocked = false;
            fireCollected = false;
            waterCollected = false;
            windCollected = false;
            earthCollected = false;
            allElementsEventRaised = false;
        }
    }
}
