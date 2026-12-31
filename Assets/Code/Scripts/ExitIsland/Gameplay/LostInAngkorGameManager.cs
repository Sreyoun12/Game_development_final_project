using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ExitIsland.Blockout
{
    public class LostInAngkorGameManager : MonoBehaviour
    {
        public enum SessionState
        {
            WaitingForStart,
            Playing,
            GameOver,
            Victory
        }

        [Serializable]
        private class QuizDefinition
        {
            public TempleElement element;
            public string templeName;
            [TextArea] public string question;
            public string[] answers = new string[4];
            [Range(0, 3)] public int correctAnswerIndex;
        }

        private const float VictoryGateDelaySeconds = 1.35f;

        [Header("Game timer")]
        [SerializeField, Min(1f)] private float startingTimeMinutes = 15f;
        [SerializeField, Min(0f)] private float wrongAnswerPenaltySeconds = 90f;

        [Header("Scene references")]
        [SerializeField] private TempleElementManager elementManager;
        [SerializeField] private PlayerBlockoutController player;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private TempleGateUnlockController gateway;
        [SerializeField] private Canvas uiCanvas;
        [SerializeField] private TMP_FontAsset uiFont;

        [Header("UI audio")]
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField, Range(0f, 1f)] private float buttonClickVolume = 0.75f;

        [Header("Background music")]
        [SerializeField] private AudioClip backgroundMusicClip;
        [SerializeField, Range(0f, 1f)] private float backgroundMusicVolume = 0.35f;

        [Header("Temple questions")]
        [SerializeField] private QuizDefinition[] quizzes =
        {
            new QuizDefinition
            {
                element = TempleElement.Fire,
                templeName = "Temple of Light",
                question = "What is Angkor Wat most famous for?",
                answers = new[]
                {
                    "A. Its ancient pyramids",
                    "B. Its magnificent temple architecture",
                    "C. Its underground railway",
                    "D. Its modern skyscrapers"
                },
                correctAnswerIndex = 1
            },
            new QuizDefinition
            {
                element = TempleElement.Water,
                templeName = "Temple of Wisdom",
                question = "Which Cambodian king is most closely associated with the construction of Angkor Thom and Bayon?",
                answers = new[]
                {
                    "A. Jayavarman VII",
                    "B. Suryavarman II",
                    "C. Jayavarman II",
                    "D. Norodom Sihanouk"
                },
                correctAnswerIndex = 0
            },
            new QuizDefinition
            {
                element = TempleElement.Wind,
                templeName = "Temple of Nature",
                question = "What is the largest natural source of energy for plants?",
                answers = new[]
                {
                    "A. Moonlight",
                    "B. Sunlight",
                    "C. Wind",
                    "D. Rain"
                },
                correctAnswerIndex = 1
            }
        };

        private GemDiscoveryInteractable[] gems = Array.Empty<GemDiscoveryInteractable>();
        private DiamondCollectible[] diamonds = Array.Empty<DiamondCollectible>();
        private SessionState state = SessionState.WaitingForStart;
        private float remainingSeconds = 15f * 60f;
        private GemDiscoveryInteractable currentGem;
        private int selectedAnswer = -1;
        private bool victoryPending;

        private GameObject quizPanel;
        private GameObject gameOverPanel;
        private GameObject victoryPanel;
        private TMP_Text quizTitleText;
        private TMP_Text questionText;
        private TMP_Text feedbackText;
        private Button[] answerButtons;
        private Image[] answerButtonImages;
        private Button submitButton;
        private AudioSource uiAudioSource;
        private AudioSource backgroundMusicSource;
        private GUIStyle hudLabelStyle;
        private GUIStyle hudValueStyle;
        private GUIStyle hudCountStyle;

        private float StartingSeconds => Mathf.Max(1f, startingTimeMinutes) * 60f;
        public float WrongAnswerPenaltySeconds => Mathf.Max(0f, wrongAnswerPenaltySeconds);
        public SessionState State => state;
        public bool IsGameplayActive => state == SessionState.Playing;
        public bool CanPlayerInteract =>
            IsGameplayActive && !victoryPending &&
            (quizPanel == null || !quizPanel.activeSelf) && DiamondCollectible.ActivePrompt == null;
        public float RemainingSeconds => remainingSeconds;

        public void ConfigureReferences(
            TempleElementManager manager,
            PlayerBlockoutController playerController,
            PlayerInteraction interaction)
        {
            elementManager = manager;
            player = playerController;
            playerInteraction = interaction;
        }

        public void ConfigureGateway(TempleGateUnlockController gatewayController)
        {
            gateway = gatewayController;
        }

        public void PlayButtonClick()
        {
            if (buttonClickClip != null && uiAudioSource != null)
            {
                uiAudioSource.PlayOneShot(buttonClickClip, buttonClickVolume);
            }
        }

        private void PlayBackgroundMusic()
        {
            if (backgroundMusicSource != null && !backgroundMusicSource.isPlaying)
            {
                backgroundMusicSource.Play();
            }
        }

        private void StopBackgroundMusic()
        {
            if (backgroundMusicSource != null)
            {
                backgroundMusicSource.Stop();
            }
        }

        private void Awake()
        {
            Time.timeScale = 1f;
            remainingSeconds = StartingSeconds;
            uiAudioSource = GetComponent<AudioSource>();
            if (uiAudioSource == null)
            {
                uiAudioSource = gameObject.AddComponent<AudioSource>();
            }
            uiAudioSource.playOnAwake = false;
            uiAudioSource.spatialBlend = 0f;

            if (backgroundMusicClip != null)
            {
                backgroundMusicSource = gameObject.AddComponent<AudioSource>();
                backgroundMusicSource.clip = backgroundMusicClip;
                backgroundMusicSource.loop = true;
                backgroundMusicSource.playOnAwake = false;
                backgroundMusicSource.spatialBlend = 0f;
                backgroundMusicSource.volume = backgroundMusicVolume;
            }

            if (elementManager == null)
            {
                elementManager = GetComponent<TempleElementManager>();
            }

            if (player == null)
            {
                player = FindFirstObjectByType<PlayerBlockoutController>();
            }

            if (playerInteraction == null && player != null)
            {
                playerInteraction = player.GetComponent<PlayerInteraction>();
                if (playerInteraction == null)
                {
                    playerInteraction = player.gameObject.AddComponent<PlayerInteraction>();
                }
            }

            if (quizzes == null || quizzes.Length < TempleElementManager.RequiredDiamondCount)
            {
                Debug.LogError("Lost in Angkor requires three temple quiz definitions.", this);
                enabled = false;
                return;
            }

            if (quizzes.Length > TempleElementManager.RequiredDiamondCount)
            {
                Array.Resize(ref quizzes, TempleElementManager.RequiredDiamondCount);
            }

            for (int i = 0; i < quizzes.Length; i++)
            {
                QuizDefinition definition = quizzes[i];
                if (definition == null || definition.answers == null ||
                    definition.answers.Length != 4 ||
                    definition.correctAnswerIndex < 0 ||
                    definition.correctAnswerIndex >= definition.answers.Length)
                {
                    Debug.LogError("Each temple quiz must define exactly four answers and one valid correct answer.", this);
                    enabled = false;
                    return;
                }

                for (int previous = 0; previous < i; previous++)
                {
                    if (quizzes[previous].element == definition.element)
                    {
                        Debug.LogError("Each of the three temple quizzes must use a different diamond.", this);
                        enabled = false;
                        return;
                    }
                }
            }

            if (elementManager == null || player == null || playerInteraction == null)
            {
                Debug.LogError("Lost in Angkor needs a TempleElementManager, PlayerBlockoutController, and PlayerInteraction.", this);
                enabled = false;
                return;
            }

            elementManager.ResetProgress();
            gems = FindObjectsByType<GemDiscoveryInteractable>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            diamonds = FindObjectsByType<DiamondCollectible>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            foreach (GemDiscoveryInteractable gem in gems)
            {
                if (gem != null)
                {
                    gem.Configure(elementManager, this, gem.Element, gem.InteractionDistance);
                }
            }
            EnsureEventSystem();
            BuildUserInterface();
            player.ConfigureGameManager(this);
            playerInteraction.ConfigureGameManager(this);
        }

        private void Update()
        {
            if (state != SessionState.Playing)
            {
                return;
            }

            if (victoryPending)
            {
                return;
            }

            remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
            if (remainingSeconds <= 0f)
            {
                TriggerGameOver();
            }
        }

        public void BeginAdventure()
        {
            if (state != SessionState.WaitingForStart)
            {
                return;
            }

            Time.timeScale = 1f;
            remainingSeconds = StartingSeconds;
            elementManager.ResetProgress();
            ResetGems();
            ResetDiamonds();
            ResetGateway();
            currentGem = null;
            selectedAnswer = -1;
            victoryPending = false;
            state = SessionState.Playing;
            PlayBackgroundMusic();
            SetPanelStates(false, false, false);
            playerInteraction.SetGameplayEnabled(true);
            player.SetGameplayEnabled(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public bool OpenQuiz(GemDiscoveryInteractable gem)
        {
            if (!CanPlayerInteract || gem == null || gem.IsCollected ||
                elementManager.IsUnlocked(gem.Element) ||
                elementManager.IsCollected(gem.Element))
            {
                return false;
            }

            QuizDefinition definition = GetQuiz(gem.Element);
            if (definition == null)
            {
                Debug.LogError("No quiz is configured for " + gem.Element + ".", gem);
                return false;
            }

            currentGem = gem;
            selectedAnswer = -1;
            quizTitleText.text = definition.templeName;
            questionText.text = definition.question;
            feedbackText.text = string.Empty;
            submitButton.interactable = true;
            for (int i = 0; i < answerButtons.Length; i++)
            {
                answerButtons[i].interactable = true;
                answerButtons[i].GetComponentInChildren<TMP_Text>().text = definition.answers[i];
                SetAnswerButtonColor(i, false);
            }

            quizPanel.SetActive(true);
            player.SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return true;
        }

        public void CollectGem(GemDiscoveryInteractable gem)
        {
            if (!CanPlayerInteract || gem == null ||
                !elementManager.IsUnlocked(gem.Element) ||
                !elementManager.TryCollect(gem.Element))
            {
                return;
            }

            gem.MarkCollected();
        }

        public void ApplyWrongAnswerPenalty()
        {
            ApplyWrongAnswerPenalty(WrongAnswerPenaltySeconds);
        }

        public void ApplyWrongAnswerPenalty(float penaltySeconds)
        {
            if (state != SessionState.Playing || victoryPending)
            {
                return;
            }

            remainingSeconds = Mathf.Max(0f, remainingSeconds - Mathf.Max(0f, penaltySeconds));
            if (remainingSeconds <= 0f)
            {
                TriggerGameOver();
            }
        }

        public bool CollectDiamondAfterCorrectAnswer(GemDiscoveryInteractable gem)
        {
            if (!CanPlayerInteract || gem == null || gem.IsCollected ||
                elementManager == null || elementManager.IsCollected(gem.Element))
            {
                return false;
            }

            if (!elementManager.IsUnlocked(gem.Element) &&
                !elementManager.TryUnlock(gem.Element))
            {
                return false;
            }

            if (!elementManager.TryCollect(gem.Element))
            {
                return false;
            }

            gem.MarkCollected();
            return true;
        }

        public bool TryActivateGateway(TempleGateUnlockController gateway, bool showVictoryPanel = true)
        {
            if (!CanPlayerInteract || gateway == null ||
                !elementManager.HasCollectedAll || victoryPending ||
                !gateway.TryOpenGateway())
            {
                return false;
            }

            victoryPending = true;
            playerInteraction.SetGameplayEnabled(false);
            player.SetGameplayEnabled(false);
            StartCoroutine(FinishVictoryAfterGateOpens(showVictoryPanel));
            return true;
        }

        public void Retry()
        {
            if (state != SessionState.GameOver)
            {
                return;
            }

            Time.timeScale = 1f;
            remainingSeconds = StartingSeconds;
            elementManager.ResetProgress();
            ResetGems();
            ResetDiamonds();
            ResetGateway();
            currentGem = null;
            selectedAnswer = -1;
            victoryPending = false;
            state = SessionState.Playing;
            PlayBackgroundMusic();
            SetPanelStates(false, false, false);
            playerInteraction.SetGameplayEnabled(true);
            player.RestartGameplay();
        }

        public void ReturnToIntroduction()
        {
            if (state != SessionState.GameOver && state != SessionState.Victory)
            {
                return;
            }

            Time.timeScale = 1f;
            remainingSeconds = StartingSeconds;
            elementManager.ResetProgress();
            ResetGems();
            ResetDiamonds();
            ResetGateway();
            currentGem = null;
            selectedAnswer = -1;
            victoryPending = false;
            state = SessionState.WaitingForStart;
            StopBackgroundMusic();
            SetPanelStates(false, false, false);
            playerInteraction.SetGameplayEnabled(false);
            player.ShowIntroduction();
        }

        private void SelectAnswer(int answerIndex)
        {
            if (state != SessionState.Playing || quizPanel == null ||
                !quizPanel.activeSelf || answerIndex < 0 || answerIndex >= answerButtons.Length)
            {
                return;
            }

            selectedAnswer = answerIndex;
            for (int i = 0; i < answerButtonImages.Length; i++)
            {
                SetAnswerButtonColor(i, i == selectedAnswer);
            }
            feedbackText.text = string.Empty;
        }

        private void SubmitAnswer()
        {
            if (state != SessionState.Playing || currentGem == null || selectedAnswer < 0)
            {
                feedbackText.text = "Select an answer before submitting.";
                return;
            }

            QuizDefinition definition = GetQuiz(currentGem.Element);
            if (definition == null)
            {
                Debug.LogError("The current temple quiz definition is missing.", this);
                return;
            }

            if (selectedAnswer == definition.correctAnswerIndex)
            {
                if (!elementManager.TryUnlock(currentGem.Element))
                {
                    return;
                }

                feedbackText.color = new Color(0.55f, 0.95f, 0.64f);
                feedbackText.text = "Correct! The gem is unlocked.";
                submitButton.interactable = false;
                for (int i = 0; i < answerButtons.Length; i++)
                {
                    answerButtons[i].interactable = false;
                }
                StartCoroutine(CloseQuizAfterSuccess(currentGem));
                return;
            }

            feedbackText.color = new Color(1f, 0.42f, 0.35f);
            feedbackText.text = "Wrong Answer!\nYou lost " +
                Mathf.CeilToInt(WrongAnswerPenaltySeconds) + " seconds!";
            ApplyWrongAnswerPenalty();
        }

        private void CloseQuiz()
        {
            if (state != SessionState.Playing)
            {
                return;
            }

            currentGem = null;
            selectedAnswer = -1;
            quizPanel.SetActive(false);
            player.SetGameplayEnabled(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void TriggerGameOver()
        {
            if (state != SessionState.Playing)
            {
                return;
            }

            remainingSeconds = 0f;
            state = SessionState.GameOver;
            StopBackgroundMusic();
            currentGem = null;
            victoryPending = false;
            SetPanelStates(false, true, false);
            playerInteraction.SetGameplayEnabled(false);
            player.SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
        }

        private IEnumerator CloseQuizAfterSuccess(GemDiscoveryInteractable gem)
        {
            yield return new WaitForSecondsRealtime(1.35f);
            if (state == SessionState.Playing && currentGem == gem)
            {
                CloseQuiz();
            }
        }

        private IEnumerator FinishVictoryAfterGateOpens(bool showVictoryPanel)
        {
            yield return new WaitForSecondsRealtime(VictoryGateDelaySeconds);
            if (state != SessionState.Playing)
            {
                yield break;
            }

            state = SessionState.Victory;
            StopBackgroundMusic();
            currentGem = null;
            SetPanelStates(false, false, showVictoryPanel);
            playerInteraction.SetGameplayEnabled(false);
            player.SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
        }

        private void ResetGems()
        {
            foreach (GemDiscoveryInteractable gem in gems)
            {
                if (gem != null)
                {
                    gem.ResetGem();
                }
            }
        }

        private void ResetDiamonds()
        {
            foreach (DiamondCollectible diamond in diamonds)
            {
                if (diamond != null)
                {
                    diamond.ResetCollectible();
                }
            }
        }

        private void ResetGateway()
        {
            if (gateway != null)
            {
                gateway.ResetGateway();
            }
        }

        private QuizDefinition GetQuiz(TempleElement element)
        {
            foreach (QuizDefinition definition in quizzes)
            {
                if (definition != null && definition.element == element)
                {
                    return definition;
                }
            }

            return null;
        }

        private void OnGUI()
        {
            if (state != SessionState.Playing || elementManager == null)
            {
                return;
            }

            float panelWidth = Mathf.Min(320f, Mathf.Max(0f, Screen.width - 24f));
            if (panelWidth <= 0f)
            {
                return;
            }

            EnsureHudStyles();
            float scale = panelWidth / 320f;
            float panelHeight = 88f * scale;
            Rect panel = new Rect(
                12f * scale,
                12f * scale,
                panelWidth,
                panelHeight);
            DrawHudRectangle(panel, new Color(0.015f, 0.025f, 0.03f, 0.82f));

            SetHudStyleSizes(scale);
            float contentX = panel.x + 11f * scale;
            float contentWidth = panelWidth - 22f * scale;
            float labelHeight = 22f * scale;
            float barHeight = 8f * scale;
            float timerLabelY = panel.y + 5f * scale;
            GUI.Label(
                new Rect(contentX, timerLabelY, contentWidth * 0.55f, labelHeight),
                "TIME LEFT",
                hudLabelStyle);
            GUI.Label(
                new Rect(contentX, timerLabelY, contentWidth, labelHeight),
                FormatRemainingTime(),
                hudValueStyle);

            Rect timerBar = new Rect(
                contentX,
                panel.y + 27f * scale,
                contentWidth,
                barHeight);
            DrawHudRectangle(timerBar, new Color(0.15f, 0.18f, 0.19f, 1f));
            float timeProgress = Mathf.Clamp01(remainingSeconds / StartingSeconds);
            Color timerColor = timeProgress > 0.5f
                ? new Color(0.88f, 0.67f, 0.25f, 1f)
                : timeProgress > 0.25f
                    ? new Color(0.93f, 0.43f, 0.16f, 1f)
                    : new Color(0.88f, 0.2f, 0.16f, 1f);
            DrawHudRectangle(
                new Rect(timerBar.x, timerBar.y, timerBar.width * timeProgress, timerBar.height),
                timerColor);

            float diamondLabelY = panel.y + 47f * scale;
            GUI.Label(
                new Rect(contentX, diamondLabelY, contentWidth * 0.55f, labelHeight),
                "DIAMONDS",
                hudLabelStyle);
            GUI.Label(
                new Rect(contentX, diamondLabelY, contentWidth, labelHeight),
                elementManager.CollectedCount + " / " + TempleElementManager.RequiredDiamondCount,
                hudCountStyle);

            float segmentGap = 5f * scale;
            float segmentWidth = (contentWidth - segmentGap * 2f) /
                TempleElementManager.RequiredDiamondCount;
            float diamondBarY = panel.y + 69f * scale;
            for (int i = 0; i < TempleElementManager.RequiredDiamondCount; i++)
            {
                Rect segment = new Rect(
                    contentX + i * (segmentWidth + segmentGap),
                    diamondBarY,
                    segmentWidth,
                    barHeight);
                DrawHudRectangle(segment, new Color(0.15f, 0.18f, 0.19f, 1f));
                if (elementManager.IsDiamondCollected(i))
                {
                    DrawHudRectangle(segment, new Color(0.92f, 0.69f, 0.24f, 1f));
                }
            }
        }

        private string FormatRemainingTime()
        {
            int shownSeconds = Mathf.CeilToInt(remainingSeconds);
            return string.Format("{0:00}:{1:00}", shownSeconds / 60, shownSeconds % 60);
        }

        private void EnsureHudStyles()
        {
            if (hudLabelStyle != null)
            {
                return;
            }

            hudLabelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.72f, 0.77f, 0.78f, 1f) }
            };
            hudValueStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            hudCountStyle = new GUIStyle(hudValueStyle)
            {
                alignment = TextAnchor.MiddleRight
            };
        }

        private void SetHudStyleSizes(float scale)
        {
            hudLabelStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(12f * scale));
            hudValueStyle.fontSize = Mathf.Max(14, Mathf.RoundToInt(21f * scale));
            hudCountStyle.fontSize = hudValueStyle.fontSize;
        }

        private static void DrawHudRectangle(Rect rect, Color color)
        {
            Color previousColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private void SetAnswerButtonColor(int answerIndex, bool selected)
        {
            answerButtonImages[answerIndex].color = selected
                ? new Color(0.58f, 0.42f, 0.19f, 1f)
                : new Color(0.12f, 0.15f, 0.18f, 1f);
        }

        private void SetPanelStates(bool showQuiz, bool showGameOver, bool showVictory)
        {
            if (quizPanel != null)
            {
                quizPanel.SetActive(showQuiz);
            }
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(showGameOver);
            }
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(showVictory);
            }
        }

        private void EnsureEventSystem()
        {
            EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject("LostInAngkor_EventSystem");
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
            }

            InputSystemUIInputModule inputModule =
                eventSystem.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();
            }

            BaseInputModule[] inputModules = eventSystem.GetComponents<BaseInputModule>();
            foreach (BaseInputModule module in inputModules)
            {
                if (module != inputModule)
                {
                    module.enabled = false;
                }
            }
        }

        private void BuildUserInterface()
        {
            if (uiCanvas == null)
            {
                GameObject canvasObject = new GameObject(
                    "LostInAngkor_UI",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));
                canvasObject.transform.SetParent(transform, false);
                uiCanvas = canvasObject.GetComponent<Canvas>();
                uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            if (uiFont == null)
            {
                uiFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }
            if (uiFont == null)
            {
                TMP_Settings settings = TMP_Settings.instance;
                if (settings != null)
                {
                    uiFont = TMP_Settings.defaultFontAsset;
                }
            }
            if (uiFont == null)
            {
                Debug.LogError(
                    "TextMeshPro Essential Resources are missing. Import them from Window > TextMeshPro > Import TMP Essential Resources.",
                    this);
                return;
            }

            quizPanel = CreateOverlayPanel("QuizPanel", 0.82f);
            RectTransform quizCard = CreateCard(quizPanel.transform, "QuizCard", new Vector2(780f, 710f));
            quizTitleText = CreateText(
                quizCard,
                "TempleTitleText",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(680f, 52f),
                new Vector2(0f, -30f),
                30,
                TextAlignmentOptions.Center);
            quizTitleText.color = new Color(0.97f, 0.78f, 0.4f);
            questionText = CreateText(
                quizCard,
                "QuestionText",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(680f, 100f),
                new Vector2(0f, -92f),
                25,
                TextAlignmentOptions.Center);

            answerButtons = new Button[4];
            answerButtonImages = new Image[4];
            for (int i = 0; i < answerButtons.Length; i++)
            {
                int answerIndex = i;
                answerButtons[i] = CreateButton(
                    quizCard,
                    "AnswerButton" + (char)('A' + i),
                    string.Empty,
                    new Vector2(660f, 58f),
                    new Vector2(0f, -190f - i * 70f),
                    () => SelectAnswer(answerIndex));
                answerButtonImages[i] = answerButtons[i].GetComponent<Image>();
                SetAnswerButtonColor(i, false);
            }

            feedbackText = CreateText(
                quizCard,
                "FeedbackText",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(660f, 62f),
                new Vector2(0f, 132f),
                22,
                TextAlignmentOptions.Center);
            submitButton = CreateButton(
                quizCard,
                "SubmitButton",
                "SUBMIT",
                new Vector2(300f, 56f),
                new Vector2(0f, -610f),
                SubmitAnswer);
            CreateButton(
                quizCard,
                "CloseButton",
                "CLOSE",
                new Vector2(130f, 44f),
                new Vector2(300f, -30f),
                CloseQuiz);

            gameOverPanel = CreateOverlayPanel("GameOverPanel", 0.9f);
            BuildEndPanel(
                gameOverPanel.transform,
                "GAME OVER",
                "You have run out of time.\nYou are lost in Angkor forever.\nYour escape has failed.",
                "RETRY",
                Retry,
                "MAIN MENU",
                ReturnToIntroduction);

            victoryPanel = CreateOverlayPanel("VictoryPanel", 0.88f);
            BuildEndPanel(
                victoryPanel.transform,
                "VICTORY",
                "The three diamonds awaken the Ancient Heart.\nThe gateway opens and you escape Angkor!",
                "PLAY AGAIN",
                RetryAfterVictory,
                "MAIN MENU",
                ReturnToIntroduction);

            SetPanelStates(false, false, false);
        }

        private void BuildEndPanel(
            Transform parent,
            string title,
            string message,
            string primaryLabel,
            Action primaryAction,
            string secondaryLabel,
            Action secondaryAction)
        {
            RectTransform card = CreateCard(parent, title + "Card", new Vector2(760f, 500f));
            CreateText(
                card,
                "TitleText",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(680f, 80f),
                new Vector2(0f, -70f),
                48,
                TextAlignmentOptions.Center).text = title;
            CreateText(
                card,
                "MessageText",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(660f, 180f),
                new Vector2(0f, 30f),
                28,
                TextAlignmentOptions.Center).text = message;
            CreateButton(
                card,
                primaryLabel.Replace(" ", string.Empty) + "Button",
                primaryLabel,
                new Vector2(300f, 60f),
                new Vector2(0f, -325f),
                primaryAction);
            CreateButton(
                card,
                secondaryLabel.Replace(" ", string.Empty) + "Button",
                secondaryLabel,
                new Vector2(300f, 60f),
                new Vector2(0f, -405f),
                secondaryAction);
        }

        private void RetryAfterVictory()
        {
            if (state != SessionState.Victory)
            {
                return;
            }

            Time.timeScale = 1f;
            state = SessionState.GameOver;
            Retry();
        }

        private GameObject CreateOverlayPanel(string name, float alpha)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(uiCanvas.transform, false);
            StretchToParent(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = new Color(0.015f, 0.02f, 0.025f, alpha);
            return panel;
        }

        private RectTransform CreateCard(Transform parent, string name, Vector2 size)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            card.GetComponent<Image>().color = new Color(0.055f, 0.075f, 0.085f, 0.98f);
            return rect;
        }

        private TMP_Text CreateText(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 size,
            Vector2 position,
            float fontSize,
            TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, anchorMin.y == 1f ? 1f : 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = uiFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 size,
            Vector2 position,
            Action callback)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.18f, 0.22f, 0.24f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.18f, 0.22f, 0.24f, 1f);
            colors.highlightedColor = new Color(0.31f, 0.36f, 0.37f, 1f);
            colors.pressedColor = new Color(0.57f, 0.42f, 0.2f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                PlayButtonClick();
                callback();
            });

            TMP_Text text = CreateText(
                buttonObject.transform,
                "Label",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                23,
                TextAlignmentOptions.Center);
            text.text = label;
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        private static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
