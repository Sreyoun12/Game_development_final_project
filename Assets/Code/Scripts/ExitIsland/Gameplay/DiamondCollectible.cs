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
            public int correctIndex;
        }

        [Header("Collection")]
        [SerializeField, Range(0, 2)] private int diamondIndex;
        [SerializeField] private TempleElementManager collectionManager;
        [SerializeField] private LostInAngkorGameManager gameManager;

        [Header("Interaction")]
        [SerializeField] private float interactionDistance = 3f;
        [SerializeField] private string promptText = "Press E to answer and collect Diamond";

        [Header("Question Images (drag your 3 riddle images here)")]
        [SerializeField] private Texture2D question1Image;
        [SerializeField] private Texture2D question2Image;
        [SerializeField] private Texture2D question3Image;

        [Header("Sequential Questions")]
        [SerializeField] private RiddleQuestion[] questions = new RiddleQuestion[]
        {
            new RiddleQuestion
            {
                title = "Question 1 / 3",
                questionText = "I am hard in water and hard outside it, but I melt when I see fire. What am I?",
                options = new[] { "A candle", "Firewood", "Ice" },
                correctIndex = 2
            },
            new RiddleQuestion
            {
                title = "Question 2 / 3",
                questionText = "I have an eye but cannot see. What am I?",
                options = new[] { "A button", "A storm", "A needle" },
                correctIndex = 2
            },
            new RiddleQuestion
            {
                title = "Question 3 / 3",
                questionText = "The more of me you take, the more you leave behind. What am I?",
                options = new[] { "A shadow", "Footsteps", "A footprint" },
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
        private Collider[] diamondColliders;
        private bool[] initialRendererStates;
        private bool[] initialColliderStates;
        private readonly List<Material> runtimeMaterials = new List<Material>();
        private bool isCollected;
        private bool isQuestionOpen;
        private int activeQuestionIndex;
        private string feedbackMessage = "";

        private Font uiFont;
        private GUIStyle panelStyle;
        private GUIStyle titleStyle;
        private GUIStyle questionStyle;
        private GUIStyle buttonStyle;
        private GUIStyle smallButtonStyle;
        private GUIStyle feedbackStyle;
        private Texture2D panelBg;
        private Texture2D buttonBg;
        private Texture2D buttonHoverBg;

        public bool IsCollected => isCollected;
        public bool IsQuestionOpen => isQuestionOpen;
        public int DiamondIndex => diamondIndex;
        public float InteractionDistance => interactionDistance;
        public string InteractionPrompt => isCollected ? string.Empty : promptText;

        private void Awake()
        {
            ResolveCollectionManager();
            ResolveGameManager();
            EnsureDefaultQuestions();
            diamondRenderers = GetComponentsInChildren<Renderer>(true);
            diamondColliders = GetComponentsInChildren<Collider>(true);
            initialRendererStates = new bool[diamondRenderers.Length];
            for (int i = 0; i < diamondRenderers.Length; i++)
            {
                initialRendererStates[i] = diamondRenderers[i] != null && diamondRenderers[i].enabled;
            }
            initialColliderStates = new bool[diamondColliders.Length];
            for (int i = 0; i < diamondColliders.Length; i++)
            {
                initialColliderStates[i] = diamondColliders[i] != null && diamondColliders[i].enabled;
            }
            SetupBeaconLight();
            CacheRuntimeMaterials();
            if (collectionManager == null || gameManager == null)
            {
                Debug.LogError(
                    "DiamondCollectible requires a TempleElementManager and LostInAngkorGameManager.",
                    this);
            }
        }

        private void Start()
        {
            FindPlayer();
            UpdateBeaconLight(true);
        }

        public void Configure(
            int index,
            TempleElementManager manager,
            LostInAngkorGameManager gameplayManager)
        {
            if (index < 0 || index >= TempleElementManager.RequiredDiamondCount)
            {
                Debug.LogError("Diamond index must be between 0 and 2.", this);
                return;
            }

            diamondIndex = index;
            collectionManager = manager;
            gameManager = gameplayManager;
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

            if (isQuestionOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                HandleQuestionKeyboardInput();
            }
        }

        private void EnsureDefaultQuestions()
        {
            if (questions != null && questions.Length == TempleElementManager.RequiredDiamondCount)
            {
                bool valid = true;
                foreach (RiddleQuestion question in questions)
                {
                    if (string.IsNullOrWhiteSpace(question.title) ||
                        string.IsNullOrWhiteSpace(question.questionText) ||
                        question.options == null || question.options.Length != 3 ||
                        question.correctIndex < 0 || question.correctIndex >= question.options.Length ||
                        !IsEnglishText(question.title) || !IsEnglishText(question.questionText))
                    {
                        valid = false;
                        break;
                    }

                    foreach (string option in question.options)
                    {
                        if (string.IsNullOrWhiteSpace(option) || !IsEnglishText(option))
                        {
                            valid = false;
                            break;
                        }
                    }

                    if (!valid)
                    {
                        break;
                    }
                }

                if (valid)
                {
                    if (string.IsNullOrWhiteSpace(wrongAnswerMessage) || !IsEnglishText(wrongAnswerMessage))
                    {
                        wrongAnswerMessage = "Wrong answer. Try again!";
                    }

                    return;
                }
            }

            questions = new RiddleQuestion[]
            {
                new RiddleQuestion
                {
                    title = "Question 1 / 3",
                    questionText = "I am hard in water and hard outside it, but I melt when I see fire. What am I?",
                    options = new[] { "A candle", "Firewood", "Ice" },
                    correctIndex = 2
                },
                new RiddleQuestion
                {
                    title = "Question 2 / 3",
                    questionText = "I have an eye but cannot see. What am I?",
                    options = new[] { "A button", "A storm", "A needle" },
                    correctIndex = 2
                },
                new RiddleQuestion
                {
                    title = "Question 3 / 3",
                    questionText = "The more of me you take, the more you leave behind. What am I?",
                    options = new[] { "A shadow", "Footsteps", "A footprint" },
                    correctIndex = 1
                }
            };
            wrongAnswerMessage = "Wrong answer. Try again!";
        }

        private int GetNextQuestionIndex()
        {
            return Mathf.Clamp(
                collectionManager != null ? collectionManager.CollectedCount : 0,
                0,
                questions.Length - 1);
        }

        private Texture2D GetQuestionImage(int index)
        {
            return GetLocalQuestionImage(index);
        }

        private Texture2D GetLocalQuestionImage(int index)
        {
            if (index == 0) return question1Image;
            if (index == 1) return question2Image;
            if (index == 2) return question3Image;
            return null;
        }

        private void ResolveGameManager()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<LostInAngkorGameManager>();
            }
        }

        private void ResolveCollectionManager()
        {
            if (collectionManager == null)
            {
                collectionManager = FindFirstObjectByType<TempleElementManager>();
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
            ResolveCollectionManager();
            ResolveGameManager();
            if (isCollected || collectionManager == null || gameManager == null ||
                !gameManager.CanPlayerInteract || collectionManager.IsDiamondCollected(diamondIndex))
            {
                return false;
            }

            Vector3 delta = position - transform.position;
            float flatDistance = new Vector2(delta.x, delta.z).magnitude;
            return flatDistance <= InteractionDistance && Mathf.Abs(delta.y) <= 2.5f;
        }

        public void Interact()
        {
            if (isCollected || isQuestionOpen || gameManager == null ||
                collectionManager == null || !gameManager.CanPlayerInteract ||
                collectionManager.IsDiamondCollected(diamondIndex))
            {
                return;
            }

            OpenQuestion();
        }

        private void OpenQuestion()
        {
            FindPlayer();
            ResolveCollectionManager();
            ResolveGameManager();
            if (collectionManager == null || gameManager == null || !gameManager.CanPlayerInteract)
            {
                return;
            }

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
            if (gameManager == null || collectionManager == null || !gameManager.IsGameplayActive)
            {
                CloseQuestion(false);
                return;
            }

            RiddleQuestion q = questions[Mathf.Clamp(activeQuestionIndex, 0, questions.Length - 1)];
            if (index == q.correctIndex)
            {
                CollectDiamond();
            }
            else
            {
                feedbackMessage = wrongAnswerMessage;
                float penalty = gameManager.WrongAnswerPenaltySeconds;
                gameManager.ApplyWrongAnswerPenalty();
                feedbackMessage += "  (-" + Mathf.CeilToInt(penalty) + "s)";

                if (gameManager.State == LostInAngkorGameManager.SessionState.GameOver)
                {
                    CloseQuestion(false);
                }
            }
        }

        private void CollectDiamond()
        {
            ResolveCollectionManager();
            ResolveGameManager();
            if (isCollected || collectionManager == null || gameManager == null ||
                !gameManager.IsGameplayActive ||
                !collectionManager.TryCollectDiamond(diamondIndex))
            {
                feedbackMessage = "This diamond has already been collected.";
                CloseQuestion(false);
                return;
            }

            isCollected = true;
            CloseQuestion(true);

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

            foreach (Collider col in diamondColliders)
            {
                if (col != null)
                {
                    col.enabled = false;
                }
            }

            gameObject.SetActive(false);
        }

        public void ResetCollectible()
        {
            if (ActivePrompt == this)
            {
                ActivePrompt = null;
            }

            isCollected = false;
            isQuestionOpen = false;
            feedbackMessage = string.Empty;
            gameObject.SetActive(true);

            for (int i = 0; diamondRenderers != null && i < diamondRenderers.Length; i++)
            {
                if (diamondRenderers != null && initialRendererStates != null &&
                    i < initialRendererStates.Length && diamondRenderers[i] != null)
                {
                    diamondRenderers[i].enabled = initialRendererStates[i];
                }
            }

            for (int i = 0; diamondColliders != null && i < diamondColliders.Length; i++)
            {
                if (initialColliderStates != null && i < initialColliderStates.Length &&
                    diamondColliders[i] != null)
                {
                    diamondColliders[i].enabled = initialColliderStates[i];
                }
            }

            if (beaconLight != null)
            {
                beaconLight.enabled = true;
                UpdateBeaconLight(true);
            }
        }

        private static bool IsEnglishText(string text)
        {
            foreach (char character in text)
            {
                if (character > 127)
                {
                    return false;
                }
            }

            return true;
        }

        private void EnsureStyles()
        {
            if (panelStyle != null) return;

            uiFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Segoe UI", "Arial" },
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
                wordWrap = true,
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

            if (!isQuestionOpen) return;

            int qIndex = Mathf.Clamp(activeQuestionIndex, 0, questions.Length - 1);
            RiddleQuestion q = questions[qIndex];
            Texture2D qImage = GetQuestionImage(qIndex);

            float width = Mathf.Min(900f, Screen.width - 40f);
            float contentWidth = width - 36f;
            float questionHeight = Mathf.Clamp(
                questionStyle.CalcHeight(new GUIContent(q.questionText), contentWidth),
                54f,
                108f);
            float imageHeight = qImage != null
                ? Mathf.Min(contentWidth * (9f / 16f), Mathf.Min(230f, Screen.height * 0.28f))
                : 0f;
            float height = 142f + questionHeight + imageHeight +
                           (string.IsNullOrEmpty(feedbackMessage) ? 0f : 34f);

            Rect box = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(box, GUIContent.none, panelStyle);

            float y = box.y + 14f;

            // Header: Question number + Close button
            GUI.Label(
                new Rect(box.x + 18f, y, contentWidth - 130f, 32f),
                q.title,
                titleStyle);
            if (GUI.Button(new Rect(box.x + width - 134f, y, 116f, 30f), "Close (Esc)", smallButtonStyle))
            {
                gameManager?.PlayButtonClick();
                CloseQuestion(true);
                return;
            }
            y += 40f;

            GUI.Label(
                new Rect(box.x + 18f, y, contentWidth, questionHeight),
                q.questionText,
                questionStyle);
            y += questionHeight + 8f;

            if (qImage != null)
            {
                Rect imageRect = new Rect(box.x + 18f, y, contentWidth, imageHeight);
                GUI.DrawTexture(imageRect, qImage, ScaleMode.ScaleToFit);
                y += imageHeight + 8f;
            }

            int count = q.options != null ? q.options.Length : 0;
            float gap = 12f;
            float btnWidth = (contentWidth - gap * (count - 1)) / count;

            for (int i = 0; i < count; i++)
            {
                Rect btnRect = new Rect(box.x + 18f + i * (btnWidth + gap), y, btnWidth, 46f);
                if (GUI.Button(btnRect, $"{i + 1}. {q.options[i]}", buttonStyle))
                {
                    gameManager?.PlayButtonClick();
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