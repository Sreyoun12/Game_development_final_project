using UnityEngine;
using UnityEngine.InputSystem;

namespace ExitIsland.Blockout
{
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private float interactionDistance = 3f;

        private Camera playerCamera;
        private IInteractable currentInteractable;

        private void Awake()
        {
            playerCamera = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            if (playerCamera == null)
            {
                return;
            }

            currentInteractable = null;
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
            {
                currentInteractable = hit.collider.GetComponent<IInteractable>();
            }

            Keyboard keyboard = Keyboard.current;
            if (currentInteractable != null && keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                currentInteractable.Interact();
            }
        }

        private void OnGUI()
        {
            if (currentInteractable == null)
            {
                return;
            }

            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                normal = new GUIStyleState { textColor = Color.white }
            };

            float width = 300f;
            float height = 30f;
            GUI.Label(
                new Rect((Screen.width - width) * 0.5f, Screen.height * 0.72f, width, height),
                "[E] " + currentInteractable.InteractionPrompt,
                style);
        }
    }
}
