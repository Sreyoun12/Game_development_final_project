using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout
{
    public class VictoryAltar : MonoBehaviour, IProximityInteractable
    {
        [Header("Diamond Requirement")]
        [SerializeField] private int requiredDiamonds = 3;
        [SerializeField] private float interactionDistance = 4f;

        [Header("Optional Placed Diamond Models (leave empty to auto-create 3 glowing diamonds)")]
        [SerializeField] private GameObject[] placedDiamondObjects;
        [SerializeField] private float orbitRadius = 1.6f;
        [SerializeField] private float orbitHeight = 1.4f;
        [SerializeField] private float orbitSpeed = 45f;

        [Header("Altar Light")]
        [SerializeField] private Light altarLight;
        [SerializeField] private float beaconShowDistance = 3f;
        [SerializeField] private Color readyLightColor = new Color(0.25f, 0.78f, 1f, 1f);
        [SerializeField] private Color victoryLightColor = new Color(1f, 0.72f, 0.2f, 1f);
        [SerializeField] private float readyLightIntensity = 6f;
        [SerializeField] private float victoryLightIntensity = 10f;
        [SerializeField] private float lightRange = 14f;

        [Header("Victory Screen Text")]
        [SerializeField] private string victoryTitle = "VICTORY!";
        [SerializeField] private string victorySubtitle = "YOU ESCAPED THE KINGDOM OF ANGKOR";
        [TextArea(2, 4)]
        [SerializeField] private string victoryMessage = "You placed all 3 sacred diamonds into the Ancient Heart.\nThe gateway to your world is now open!";

        private PlayerBlockoutController playerController;
        private Transform playerTransform;
        private readonly List<Transform> orbitingDiamonds = new List<Transform>();
        private Transform orbitRoot;
        private bool diamondsPlaced;
        private bool victoryShown;
        private bool isPlayerNear;
        private string tempMessage = "";
        private float tempMessageTimer;

        private GUIStyle panelStyle;
        private GUIStyle promptStyle;
        private GUIStyle titleStyle;
        private GUIStyle subtitleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle buttonStyle;
        private Texture2D overlayBg;
        private Texture2D panelBg;
        private Texture2D buttonBg;
        private Texture2D buttonHoverBg;

        public float InteractionDistance => interactionDistance;
        public string InteractionPrompt
        {
            get
            {
                if (victoryShown) return string.Empty;
                int collected = CountCollectedDiamonds();
                if (collected < requiredDiamonds)
                {
                    return $"Collect all diamonds first ({collected}/{requiredDiamonds})";
                }
                return $"Press E to place all {requiredDiamonds} Diamonds!";
            }
        }

        private void Awake()
        {
            SetupAltarLight();
            PreparePlacedDiamonds();
        }

        private void Start()
        {
            FindPlayer();
            UpdateAltarLight(true);
        }

        private void OnDestroy()
        {
            if (overlayBg != null) Destroy(overlayBg);
            if (panelBg != null) Destroy(panelBg);
            if (buttonBg != null) Destroy(buttonBg);
            if (buttonHoverBg != null) Destroy(buttonHoverBg);
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                FindPlayer();
            }

            if (tempMessageTimer > 0f)
            {
                tempMessageTimer -= Time.unscaledDeltaTime;
                if (tempMessageTimer <= 0f)
                {
                    tempMessage = "";
                }
            }

            UpdateAltarLight(false);

            if (diamondsPlaced && orbitRoot != null)
            {
                orbitRoot.Rotate(Vector3.up, orbitSpeed * Time.unscaledDeltaTime, Space.Self);
            }

            if (victoryShown)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            isPlayerNear = playerTransform != null &&
                           DiamondCollectible.ActivePrompt == null &&
                           CanInteractFrom(playerTransform.position);

            if (!isPlayerNear)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool interactPressed = keyboard != null && keyboard.eKey.wasPressedThisFrame;
            interactPressed |= gamepad != null && gamepad.buttonWest.wasPressedThisFrame;

            if (interactPressed)
            {
                Interact();
            }
        }

        private void FindPlayer()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerBlockoutController>();
            }

            if (playerController != null)
            {
                playerTransform = playerController.transform;
            }
        }

        private int CountCollectedDiamonds()
        {
            int count = 0;
            DiamondCollectible[] allDiamonds = FindObjectsByType<DiamondCollectible>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (DiamondCollectible diamond in allDiamonds)
            {
                if (diamond != null && diamond.IsCollected)
                {
                    count++;
                }
            }

            return count;
        }

        public bool CanInteractFrom(Vector3 position)
        {
            if (victoryShown)
            {
                return false;
            }

            Vector3 delta = position - transform.position;
            float flatDistance = new Vector2(delta.x, delta.z).magnitude;
            return flatDistance <= interactionDistance && Mathf.Abs(delta.y) <= 3.5f;
        }

        public void Interact()
        {
            if (victoryShown)
            {
                return;
            }

            int collected = CountCollectedDiamonds();
            if (collected < requiredDiamonds)
            {
                int remaining = requiredDiamonds - collected;
                tempMessage = $"You need {remaining} more diamond{(remaining == 1 ? "" : "s")}! ({collected}/{requiredDiamonds})";
                tempMessageTimer = 3f;
                return;
            }

            PlaceDiamondsAndShowVictory();
        }

        private void PlaceDiamondsAndShowVictory()
        {
            diamondsPlaced = true;
            victoryShown = true;
            isPlayerNear = false;
            tempMessage = "";

            if (placedDiamondObjects != null && placedDiamondObjects.Length > 0)
            {
                foreach (GameObject diamondObj in placedDiamondObjects)
                {
                    if (diamondObj != null)
                    {
                        diamondObj.SetActive(true);
                    }
                }
            }
            else if (orbitRoot != null)
            {
                orbitRoot.gameObject.SetActive(true);
            }

            UpdateAltarLight(true);

            FindPlayer();
            if (playerController != null)
            {
                playerController.SetGameplayEnabled(false);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
        }

        private void SetupAltarLight()
        {
            if (altarLight == null)
            {
                Transform existing = transform.Find("AltarBeaconLight");
                if (existing != null)
                {
                    altarLight = existing.GetComponent<Light>();
                }
            }

            if (altarLight == null)
            {
                GameObject lightObj = new GameObject("AltarBeaconLight");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = new Vector3(0f, orbitHeight, 0f);
                altarLight = lightObj.AddComponent<Light>();
            }

            altarLight.type = LightType.Point;
            altarLight.range = lightRange;
            altarLight.color = readyLightColor;
            altarLight.intensity = 0f;
            altarLight.enabled = false;
        }

        private void UpdateAltarLight(bool instant)
        {
            if (altarLight == null)
            {
                return;
            }

            float targetIntensity = 0f;
            Color targetColor = readyLightColor;

            if (victoryShown)
            {
                float pulse = 0.9f + 0.25f * Mathf.Sin(Time.unscaledTime * 3.5f);
                targetIntensity = victoryLightIntensity * pulse;
                targetColor = victoryLightColor;
            }
            else if (playerTransform != null && CountCollectedDiamonds() >= requiredDiamonds)
            {
                float distance = Vector3.Distance(transform.position, playerTransform.position);
                if (distance >= beaconShowDistance)
                {
                    float pulse = 0.85f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f);
                    targetIntensity = readyLightIntensity * pulse;
                }
            }

            altarLight.color = targetColor;
            altarLight.range = lightRange;

            if (instant)
            {
                altarLight.intensity = targetIntensity;
            }
            else
            {
                altarLight.intensity = Mathf.MoveTowards(
                    altarLight.intensity,
                    targetIntensity,
                    Time.unscaledDeltaTime * 12f);
            }

            altarLight.enabled = altarLight.intensity > 0.05f;
        }

        private void PreparePlacedDiamonds()
        {
            if (placedDiamondObjects != null && placedDiamondObjects.Length > 0)
            {
                foreach (GameObject diamondObj in placedDiamondObjects)
                {
                    if (diamondObj != null)
                    {
                        diamondObj.SetActive(false);
                    }
                }
                return;
            }

            GameObject rootObj = new GameObject("PlacedDiamonds_Orbit");
            rootObj.transform.SetParent(transform, false);
            rootObj.transform.localPosition = new Vector3(0f, orbitHeight, 0f);
            orbitRoot = rootObj.transform;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            for (int i = 0; i < requiredDiamonds; i++)
            {
                GameObject gemObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                gemObj.name = $"PlacedDiamond_{i + 1}";
                gemObj.transform.SetParent(orbitRoot, false);

                float angle = (360f / requiredDiamonds) * i * Mathf.Deg2Rad;
                gemObj.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * orbitRadius,
                    0f,
                    Mathf.Sin(angle) * orbitRadius);
                gemObj.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                gemObj.transform.localScale = new Vector3(0.45f, 0.7f, 0.45f);

                Collider col = gemObj.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                Renderer r = gemObj.GetComponent<Renderer>();
                if (r != null && shader != null)
                {
                    Material mat = new Material(shader);
                    Color orangeGlow = new Color(1f, 0.52f, 0.14f, 1f);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", orangeGlow);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", orangeGlow);
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", orangeGlow * 2.5f);
                    }
                    r.material = mat;
                }

                orbitingDiamonds.Add(gemObj.transform);
            }

            orbitRoot.gameObject.SetActive(false);
        }

        private void RestartGame()
        {
            Time.timeScale = 1f;
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.buildIndex);
        }

        private void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void EnsureStyles()
        {
            if (panelStyle != null) return;

            overlayBg = MakeTex(new Color(0.03f, 0.03f, 0.04f, 0.78f));
            panelBg = MakeTex(new Color(0.09f, 0.07f, 0.05f, 0.96f));
            buttonBg = MakeTex(new Color(0.62f, 0.43f, 0.16f, 1f));
            buttonHoverBg = MakeTex(new Color(0.82f, 0.58f, 0.22f, 1f));

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = panelBg },
                padding = new RectOffset(24, 24, 24, 24)
            };

            promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.85f, 0.45f, 1f) }
            };

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 46,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.82f, 0.35f, 1f) }
            };

            subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.95f, 0.72f, 0.30f, 1f) }
            };

            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = buttonBg, textColor = Color.white },
                hover = { background = buttonHoverBg, textColor = Color.white },
                active = { background = buttonHoverBg, textColor = Color.white }
            };
        }

        private static Texture2D MakeTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        private void OnGUI()
        {
            EnsureStyles();
            GUI.depth = -1000;
            GUI.enabled = true;

            if (!victoryShown)
            {
                string message = !string.IsNullOrEmpty(tempMessage)
                    ? tempMessage
                    : (isPlayerNear ? InteractionPrompt : string.Empty);

                if (!string.IsNullOrEmpty(message))
                {
                    float w = 480f;
                    float h = 48f;
                    Rect hintRect = new Rect((Screen.width - w) * 0.5f, Screen.height - 115f, w, h);
                    GUI.Box(hintRect, GUIContent.none, panelStyle);
                    GUI.Label(hintRect, message, promptStyle);
                }

                return;
            }

            // Full-screen dim backdrop
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), overlayBg);

            float width = Mathf.Min(580f, Screen.width - 40f);
            float height = 360f;
            Rect box = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(box, GUIContent.none, panelStyle);

            float y = box.y + 30f;
            GUI.Label(new Rect(box.x + 20f, y, width - 40f, 60f), victoryTitle, titleStyle);
            y += 66f;

            GUI.Label(new Rect(box.x + 20f, y, width - 40f, 32f), victorySubtitle, subtitleStyle);
            y += 44f;

            GUI.Label(new Rect(box.x + 30f, y, width - 60f, 70f), victoryMessage, bodyStyle);
            y += 80f;

            GUI.Label(
                new Rect(box.x + 20f, y, width - 40f, 28f),
                $"Sacred Diamonds Placed: {requiredDiamonds} / {requiredDiamonds}",
                promptStyle);
            y += 48f;

            float gap = 16f;
            float btnWidth = (width - 60f - gap) * 0.5f;
            if (GUI.Button(new Rect(box.x + 30f, y, btnWidth, 48f), "PLAY AGAIN", buttonStyle))
            {
                RestartGame();
            }

            if (GUI.Button(new Rect(box.x + 30f + btnWidth + gap, y, btnWidth, 48f), "QUIT", buttonStyle))
            {
                QuitGame();
            }
        }
    }
}