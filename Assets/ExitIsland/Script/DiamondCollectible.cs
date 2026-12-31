using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ExitIsland.Blockout
{
    public class DiamondCollectible : MonoBehaviour, IProximityInteractable
    {
        public static DiamondCollectible ActivePrompt { get; private set; }

        [System.Serializable]
        private struct RiddleQuestion
        {
            public string title;
            [TextArea(2, 3)] public string questionText;
            public string[] options;
            public int correctIndex; // 0 = ក, 1 = ខ, 2 = គ
        }

        [Header("Optional Existing Gem Reference")]
        [SerializeField] private GemDiscoveryInteractable gem;
        [SerializeField] private LostInAngkorGameManager gameManager;

        [Header("Interaction")]
        [SerializeField] private float interactionDistance = 3f;
        [SerializeField] private string promptText = "Press E to answer and collect Diamond";

        [Header("Question Images (drag your 3 riddle images here)")]
        [SerializeField] private Texture2D question1Image;
        [SerializeField] private Texture2D question2Image;
        [SerializeField] private Texture2D question3Image;

        [Header("Sequential Questions (auto-advances as you collect diamonds)")]
        [SerializeField] private RiddleQuestion[] questions = new RiddleQuestion[]
        {
            // Question 1: Correct = គ (index 2)
            new RiddleQuestion
            {
                title = "Question 1 / 3  ·  សំណួរទី ១",
                questionText = "ស្រួយក្នុងទឹក ស្រួយក្រៅទឹក ពេលណាក៏ស្រួយ តែឃើញភ្លើងរលាយ",
                options = new[] { "ក. ធូប", "ខ. អុស", "គ. ទឹកកក" },
                correctIndex = 2
            },
            // Question 2: Correct = គ (index 2)
            new RiddleQuestion
            {
                title = "Question 2 / 3  ·  សំណួរទី ២",
                questionText = "មានមាត់ តែមិនស៊ី មានភ្នែក តែមិនឃើញ",
                options = new[] { "ក. ឆ្នាំងបាយ", "ខ. កែវ", "គ. ម្ជុល" },
                correctIndex = 2
            },
            // Question 3: Correct = ខ (index 1)
            new RiddleQuestion
            {
                title = "Question 3 / 3  ·  សំណួរទី ៣",
                questionText = "ថ្ងៃក៏ភ្លឺ យប់ក៏ភ្លឺ ជាអ្វី?",
                options = new[] { "ក. ធាង និងផ្លែល្ហុង", "ខ. ភ្លឺស្រែ", "គ. ភ្នែក" },
                correctIndex = 1
            }
        };

        [SerializeField] private string wrongAnswerMessage = "Wrong answer. Try again!";

        [Header("Far Distance Light (shows at >= 3m)")]
        [SerializeField] private float lightShowDistance = 3f;
        [SerializeField] private Light beaconLight;
        [SerializeField] private Color lightColor = new Color(1f, 0.52f, 0.14f, 1f);
        [SerializeField] private float lightIntensity = 6f;
        [SerializeField] private float lightRange = 12f;
        [SerializeField] private bool pulseLight = true;
        [SerializeField] private bool boostMaterialEmission = true;
        [SerializeField] private float emissionIntensity = 2.5f;

        private PlayerBlockoutController playerController;
        private Transform playerTransform;
        private Renderer[] diamondRenderers;
        private readonly List<Material> runtimeMaterials = new List<Material>();
        private bool isCollected;
        private bool isQuestionOpen;
        private bool nearPromptVisible;
        private int activeQuestionIndex;
        private string feedbackMessage = "";

        private Font uiFont;
        private GUIStyle panelStyle;
        private GUIStyle titleStyle;
        private GUIStyle questionStyle;
        private GUIStyle buttonStyle;
        private GUIStyle smallButtonStyle;
        private GUIStyle feedbackStyle;
        private GUIStyle hintStyle;
        private Texture2D panelBg;
        private Texture2D buttonBg;
        private Texture2D buttonHoverBg;

        public bool IsCollected => isCollected;
        public bool IsQuestionOpen => isQuestionOpen;
        public float InteractionDistance => ResolveGem()
            ? Mathf.Max(gem.InteractionDistance, interactionDistance)
            : interactionDistance;
        public string InteractionPrompt => isCollected ? string.Empty : promptText;

        private void Awake()
        {
            ResolveGem();
            ResolveGameManager();
            EnsureDefaultQuestions();
            diamondRenderers = GetComponentsInChildren<Renderer>(true);
            SetupBeaconLight();
            CacheRuntimeMaterials();
        }

        private void Start()
        {
            FindPlayer();
            UpdateBeaconLight(true);
        }

        private void OnDestroy()
        {
            if (ActivePrompt == this)
            {
                ActivePrompt = null;
            }

            if (panelBg != null) Destroy(panelBg);
            if (buttonBg != null) Destroy(buttonBg);
            if (buttonHoverBg != null) Destroy(buttonHoverBg);
        }

        private void Update()
        {
            if (isCollected)
            {
                return;
            }

            if (playerTransform == null)
            {
                FindPlayer();
            }

            UpdateBeaconLight(false);

            nearPromptVisible = !isQuestionOpen &&
                                playerTransform != null &&
                                CanInteractFrom(playerTransform.position);

            if (isQuestionOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                HandleQuestionKeyboardInput();
            }
        }

        private void EnsureDefaultQuestions()
        {
            if (questions != null && questions.Length >= 3)
            {
                return;
            }

            questions = new RiddleQuestion[]
            {
                new RiddleQuestion
                {
                    title = "Question 1 / 3  ·  សំណួរទី ១",
                    questionText = "ស្រួយក្នុងទឹក ស្រួយក្រៅទឹក ពេលណាក៏ស្រួយ តែឃើញភ្លើងរលាយ",
                    options = new[] { "ក. ធូប", "ខ. អុស", "គ. ទឹកកក" },
                    correctIndex = 2
                },
                new RiddleQuestion
                {
                    title = "Question 2 / 3  ·  សំណួរទី ២",
                    questionText = "មានមាត់ តែមិនស៊ី មានភ្នែក តែមិនឃើញ",
                    options = new[] { "ក. ឆ្នាំងបាយ", "ខ. កែវ", "គ. ម្ជុល" },
                    correctIndex = 2
                },
                new RiddleQuestion
                {
                    title = "Question 3 / 3  ·  សំណួរទី ៣",
                    questionText = "ថ្ងៃក៏ភ្លឺ យប់ក៏ភ្លឺ ជាអ្វី?",
                    options = new[] { "ក. ធាង និងផ្លែល្ហុង", "ខ. ភ្លឺស្រែ", "គ. ភ្នែក" },
                    correctIndex = 1
                }
            };
        }

        private int GetNextQuestionIndex()
        {
            int collectedCount = 0;
            DiamondCollectible[] allDiamonds = FindObjectsByType<DiamondCollectible>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (DiamondCollectible diamond in allDiamonds)
            {
                if (diamond != null && diamond.isCollected)
                {
                    collectedCount++;
                }
            }

            return Mathf.Clamp(collectedCount, 0, questions.Length - 1);
        }

        private Texture2D GetQuestionImage(int index)
        {
            Texture2D img = GetLocalQuestionImage(index);
            if (img != null)
            {
                return img;
            }

            // If this diamond's image slot is empty, borrow from another diamond in the scene
            DiamondCollectible[] allDiamonds = FindObjectsByType<DiamondCollectible>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (DiamondCollectible diamond in allDiamonds)
            {
                if (diamond == null) continue;
                img = diamond.GetLocalQuestionImage(index);
                if (img != null)
                {
                    return img;
                }
            }

            return null;
        }

        private Texture2D GetLocalQuestionImage(int index)
        {
            if (index == 0) return question1Image;
            if (index == 1) return question2Image;
            if (index == 2) return question3Image;
            return null;
        }

        private bool ResolveGem()
        {
            if (gem == null)
            {
                gem = GetComponentInParent<GemDiscoveryInteractable>();
            }

            return gem != null;
        }

        private void ResolveGameManager()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<LostInAngkorGameManager>();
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

        private void SetupBeaconLight()
        {
            if (beaconLight == null)
            {
                Transform existing = transform.Find("DiamondBeaconLight");
                if (existing != null)
                {
                    beaconLight = existing.GetComponent<Light>();
                }
            }

            if (beaconLight == null)
            {
                GameObject lightObj = new GameObject("DiamondBeaconLight");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                beaconLight = lightObj.AddComponent<Light>();
            }

            beaconLight.type = LightType.Point;
            beaconLight.color = lightColor;
            beaconLight.range = lightRange;
            beaconLight.intensity = 0f;
            beaconLight.enabled = false;
        }

        private void CacheRuntimeMaterials()
        {
            if (!boostMaterialEmission || diamondRenderers == null)
            {
                return;
            }

            runtimeMaterials.Clear();
            foreach (Renderer r in diamondRenderers)
            {
                if (r == null) continue;
                foreach (Material mat in r.materials)
                {
                    if (mat != null && mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        runtimeMaterials.Add(mat);
                    }
                }
            }
        }

        private void UpdateBeaconLight(bool instant)
        {
            if (beaconLight == null)
            {
                return;
            }

            bool showLight = false;
            if (!isCollected && playerTransform != null)
            {
                float distance = Vector3.Distance(transform.position, playerTransform.position);
                showLight = distance >= lightShowDistance;
            }

            float pulse = pulseLight ? (0.85f + 0.35f * Mathf.Sin(Time.time * 3f)) : 1f;
            float targetIntensity = showLight ? lightIntensity * pulse : 0f;

            if (instant)
            {
                beaconLight.intensity = targetIntensity;
            }
            else
            {
                beaconLight.intensity = Mathf.MoveTowards(beaconLight.intensity, targetIntensity, Time.deltaTime * 12f);
            }

            beaconLight.color = lightColor;
            beaconLight.range = lightRange;
            beaconLight.enabled = beaconLight.intensity > 0.05f;

            if (boostMaterialEmission && runtimeMaterials.Count > 0)
            {
                float targetEmission = showLight ? emissionIntensity * pulse : 0.2f;
                Color c = lightColor * targetEmission;
                for (int i = 0; i < runtimeMaterials.Count; i++)
                {
                    runtimeMaterials[i].SetColor("_EmissionColor", c);
                }
            }
        }

        public bool CanInteractFrom(Vector3 position)
        {
            if (isCollected)
            {
                return false;
            }

            if (ResolveGem() && gem.CanInteractFrom(position))
            {
                return true;
            }

            Vector3 delta = position - transform.position;
            float flatDistance = new Vector2(delta.x, delta.z).magnitude;
            return flatDistance <= InteractionDistance && Mathf.Abs(delta.y) <= 2.5f;
        }

        public void Interact()
        {
            if (isCollected || isQuestionOpen)
            {
                return;
            }

            OpenQuestion();
        }

        private void OpenQuestion()
        {
            FindPlayer();
            EnsureDefaultQuestions();
            activeQuestionIndex = GetNextQuestionIndex();
            isQuestionOpen = true;
            ActivePrompt = this;
            feedbackMessage = "";

            if (playerController != null)
            {
                playerController.SetGameplayEnabled(false);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void CloseQuestion(bool resumeWithLockedCursor)
        {
            isQuestionOpen = false;
            if (ActivePrompt == this)
            {
                ActivePrompt = null;
            }

            if (playerController != null &&
                (gameManager == null || gameManager.IsGameplayActive))
            {
                playerController.SetGameplayEnabled(true);
            }

            if (resumeWithLockedCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void HandleQuestionKeyboardInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseQuestion(true);
                return;
            }

            RiddleQuestion q = questions[Mathf.Clamp(activeQuestionIndex, 0, questions.Length - 1)];
            int optionCount = q.options != null ? q.options.Length : 0;

            if (keyboard.digit1Key.wasPressedThisFrame && optionCount > 0) SubmitAnswer(0);
            else if (keyboard.digit2Key.wasPressedThisFrame && optionCount > 1) SubmitAnswer(1);
            else if (keyboard.digit3Key.wasPressedThisFrame && optionCount > 2) SubmitAnswer(2);
        }

        private void SubmitAnswer(int index)
        {
            RiddleQuestion q = questions[Mathf.Clamp(activeQuestionIndex, 0, questions.Length - 1)];
            if (index == q.correctIndex)
            {
                CollectDiamond();
            }
            else
            {
                feedbackMessage = wrongAnswerMessage;

                GameCountdownTimer timer = GameCountdownTimer.GetOrCreate();
                float penalty = timer.WrongAnswerPenaltySeconds;
                timer.ApplyWrongAnswerPenalty();
                feedbackMessage += "  (-" + Mathf.CeilToInt(penalty) + "s)";

                ResolveGameManager();
                if (gameManager != null)
                {
                    gameManager.ApplyWrongAnswerPenalty();
                    if (gameManager.State == LostInAngkorGameManager.SessionState.GameOver)
                    {
                        CloseQuestion(false);
                    }
                }

                if (timer.IsGameOver)
                {
                    CloseQuestion(false);
                }
            }
        }

        private void CollectDiamond()
        {
            ResolveGem();
            ResolveGameManager();

            isCollected = true;
            nearPromptVisible = false;

            bool collectedByManager = false;
            if (gem != null && gameManager != null)
            {
                collectedByManager = gameManager.CollectDiamondAfterCorrectAnswer(gem);
            }

            if (gem != null && !collectedByManager)
            {
                Debug.LogWarning(
                    $"DiamondCollectible '{name}': gameManager={(gameManager != null)}, gem='{gem.name}' returned false from CollectDiamondAfterCorrectAnswer. Falling back to gem.Interact().",
                    this);
                gem.Interact();
            }

            CloseQuestion(true);
            DiamondCounter.GetOrCreate().Collect();

            if (beaconLight != null)
            {
                beaconLight.enabled = false;
            }

            if (diamondRenderers != null)
            {
                foreach (Renderer r in diamondRenderers)
                {
                    if (r != null) r.enabled = false;
                }
            }

            foreach (Collider col in GetComponentsInChildren<Collider>(true))
            {
                col.enabled = false;
            }

            gameObject.SetActive(false);
        }

        private void EnsureStyles()
        {
            if (panelStyle != null) return;

            uiFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Khmer OS Battambang", "Khmer OS", "Leelawadee UI", "Noto Sans Khmer", "Nirmala UI", "Segoe UI", "Arial" },
                20);
            if (uiFont == null)
            {
                uiFont = GUI.skin.font;
            }

            panelBg = MakeTex(new Color(0.08f, 0.07f, 0.06f, 0.95f));
            buttonBg = MakeTex(new Color(0.24f, 0.19f, 0.12f, 0.98f));
            buttonHoverBg = MakeTex(new Color(0.68f, 0.46f, 0.16f, 1f));

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = panelBg },
                padding = new RectOffset(16, 16, 16, 16)
            };

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(1f, 0.80f, 0.36f, 1f) }
            };

            questionStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 20,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                font = uiFont,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = buttonBg, textColor = Color.white },
                hover = { background = buttonHoverBg, textColor = Color.white },
                active = { background = buttonHoverBg, textColor = Color.white }
            };

            smallButtonStyle = new GUIStyle(buttonStyle)
            {
                fontSize = 14
            };

            feedbackStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.38f, 0.32f, 1f) }
            };

            hintStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.85f, 0.45f, 1f) }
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
            if (isCollected) return;

            EnsureStyles();
            GUI.depth = -1000;
            GUI.enabled = true;

            if (nearPromptVisible && ActivePrompt == null)
            {
                float w = 440f;
                float h = 44f;
                Rect hintRect = new Rect((Screen.width - w) * 0.5f, Screen.height - 110f, w, h);
                GUI.Box(hintRect, GUIContent.none, panelStyle);
                GUI.Label(hintRect, promptText, hintStyle);
            }

            if (!isQuestionOpen) return;

            EnsureDefaultQuestions();
            int qIndex = Mathf.Clamp(activeQuestionIndex, 0, questions.Length - 1);
            RiddleQuestion q = questions[qIndex];
            Texture2D qImage = GetQuestionImage(qIndex);

            float width = Mathf.Min(760f, Screen.width - 40f);
            float contentWidth = width - 36f;
            float imageHeight = qImage != null
                ? Mathf.Min(contentWidth * (9f / 16f), Mathf.Max(160f, Screen.height - 230f))
                : 120f;
            float height = imageHeight + 158f;

            Rect box = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(box, GUIContent.none, panelStyle);

            float y = box.y + 14f;

            // Header: Question number + Close button
            GUI.Label(
                new Rect(box.x + 18f, y, contentWidth - 130f, 32f),
                $"Question {qIndex + 1} / {questions.Length}",
                titleStyle);
            if (GUI.Button(new Rect(box.x + width - 134f, y, 116f, 30f), "Close (Esc)", smallButtonStyle))
            {
                CloseQuestion(true);
                return;
            }
            y += 40f;

            // Riddle image (or fallback text if images are not dragged in yet)
            Rect imageRect = new Rect(box.x + 18f, y, contentWidth, imageHeight);
            if (qImage != null)
            {
                GUI.DrawTexture(imageRect, qImage, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.Label(imageRect, q.questionText, questionStyle);
            }
            y += imageHeight + 12f;

            // Answer buttons in one row: 1. ក  |  2. ខ  |  3. គ
            string[] buttonLabels = { "1.  ក", "2.  ខ", "3.  គ" };
            int count = q.options != null && q.options.Length > 0 ? q.options.Length : 3;
            float gap = 12f;
            float btnWidth = (contentWidth - gap * (count - 1)) / count;

            for (int i = 0; i < count; i++)
            {
                string label = i < buttonLabels.Length ? buttonLabels[i] : (i + 1).ToString();
                if (qImage == null && q.options != null && i < q.options.Length)
                {
                    label = $"{i + 1}. {q.options[i]}";
                }

                Rect btnRect = new Rect(box.x + 18f + i * (btnWidth + gap), y, btnWidth, 46f);
                if (GUI.Button(btnRect, label, buttonStyle))
                {
                    SubmitAnswer(i);
                }
            }
            y += 54f;

            // Feedback message on wrong answer
            if (!string.IsNullOrEmpty(feedbackMessage))
            {
                GUI.Label(new Rect(box.x + 18f, y, contentWidth, 28f), feedbackMessage, feedbackStyle);
            }
        }
    }
}