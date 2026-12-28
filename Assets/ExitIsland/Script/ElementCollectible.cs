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

    [RequireComponent(typeof(Collider))]
    public class ElementCollectible : MonoBehaviour, IInteractable
    {
        [SerializeField] private TempleElement element;
        [SerializeField] private TempleElementManager manager;

        private bool collected;

        public TempleElement Element => element;
        public string InteractionPrompt => "Collect " + element;

        private void Awake()
        {
            ResolveManager();
        }

        public void Configure(TempleElementManager elementManager, TempleElement elementType)
        {
            manager = elementManager;
            element = elementType;
        }

        public void Interact()
        {
            if (collected)
            {
                return;
            }

            if (manager == null)
            {
                ResolveManager();
            }

            if (manager == null)
            {
                Debug.LogWarning("Cannot collect " + element + ": no TempleElementManager is assigned or present.", this);
                return;
            }

            manager.TryUnlock(element);
            if (!manager.TryCollect(element))
            {
                return;
            }

            collected = true;
            gameObject.SetActive(false);
        }

        private void ResolveManager()
        {
            if (manager == null)
            {
                manager = FindFirstObjectByType<TempleElementManager>();
            }
        }
    }
}
