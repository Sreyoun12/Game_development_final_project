using System;
using UnityEngine;

namespace ExitIsland.Blockout
{
    public enum TempleElement
    {
        Fire,
        Water,
        Wind,
        Earth
    }

    public class TempleElementManager : MonoBehaviour
    {
        public const int RequiredDiamondCount = 3;

        [SerializeField] private bool fireUnlocked;
        [SerializeField] private bool waterUnlocked;
        [SerializeField] private bool windUnlocked;
        [SerializeField] private bool fireCollected;
        [SerializeField] private bool waterCollected;
        [SerializeField] private bool windCollected;

        private bool allElementsEventRaised;

        public event Action<TempleElement> ElementUnlocked;
        public event Action<TempleElement> ElementCollected;
        public event Action AllElementsCollected;

        public int CollectedCount =>
            (fireCollected ? 1 : 0) +
            (waterCollected ? 1 : 0) +
            (windCollected ? 1 : 0);

        public bool FireCollected => fireCollected;
        public bool WaterCollected => waterCollected;
        public bool WindCollected => windCollected;
        public bool HasCollectedAll => CollectedCount == RequiredDiamondCount;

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
                _ => false
            };
        }

        public bool IsDiamondCollected(int diamondIndex)
        {
            return diamondIndex switch
            {
                0 => fireCollected,
                1 => waterCollected,
                2 => windCollected,
                _ => false
            };
        }

        public bool TryCollectDiamond(int diamondIndex)
        {
            if (IsDiamondCollected(diamondIndex))
            {
                return false;
            }

            TempleElement element;
            switch (diamondIndex)
            {
                case 0:
                    fireCollected = true;
                    element = TempleElement.Fire;
                    break;
                case 1:
                    waterCollected = true;
                    element = TempleElement.Water;
                    break;
                case 2:
                    windCollected = true;
                    element = TempleElement.Wind;
                    break;
                default:
                    Debug.LogWarning("Unknown diamond index: " + diamondIndex, this);
                    return false;
            }

            ElementCollected?.Invoke(element);
            RaiseAllCollectedIfNeeded();
            return true;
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
                default:
                    Debug.LogWarning("Unknown temple element: " + element, this);
                    return false;
            }

            ElementUnlocked?.Invoke(element);
            return true;
        }

        public bool TryCollect(TempleElement element)
        {
            if (!IsUnlocked(element))
            {
                return false;
            }

            switch (element)
            {
                case TempleElement.Fire:
                    return TryCollectDiamond(0);
                case TempleElement.Water:
                    return TryCollectDiamond(1);
                case TempleElement.Wind:
                    return TryCollectDiamond(2);
                default:
                    Debug.LogWarning("Unknown temple element: " + element, this);
                    return false;
            }
        }

        public void ResetProgress()
        {
            fireUnlocked = false;
            waterUnlocked = false;
            windUnlocked = false;
            fireCollected = false;
            waterCollected = false;
            windCollected = false;
            allElementsEventRaised = false;
        }

        private void RaiseAllCollectedIfNeeded()
        {
            if (HasCollectedAll && !allElementsEventRaised)
            {
                allElementsEventRaised = true;
                AllElementsCollected?.Invoke();
            }
        }
    }
}
