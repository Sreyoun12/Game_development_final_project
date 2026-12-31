using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ExitIsland.Blockout
{
    public class GameCountdownTimer : MonoBehaviour
    {
        private static GameCountdownTimer instance;

        [Header("Timer Settings")]
        [SerializeField] private float totalTimeSeconds = 600f; // 10 minutes
        [SerializeField] private float wrongAnswerPenaltySeconds = 30f;

        [Header("References (auto-found if empty)")]
        [SerializeField] private LostInAngkorGameManager gameManager;
        [SerializeField] private PlayerBlockoutController playerController;

        private float remainingSeconds;
        private bool timerStarted;
        private bool gameOverShown;
        private string penaltyPopup = "";
        private float penaltyPopupTimer;

        private GUIStyle boxStyle;
        private GUIStyle labelStyle;
        private GUIStyle timeStyle;
        private GUIStyle penaltyStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle buttonStyle;
        private Texture2D panelBg;
        private Texture2D overlayBg;
        private Texture2D buttonBg;
        private Texture2D buttonHoverBg;

        public float RemainingSeconds => remainingSeconds;
        public float WrongAnswerPenaltySeconds => wrongAnswerPenaltySeconds;
        public bool IsGameOver => gameOverShown;

        public static GameCountdownTimer GetOrCreate()
        {
            if (instance != null)
            {
                return instance;
            }

            instance = FindFirstObjectByType<GameCountdownTimer>();
            if (instance != null)
            {
                return instance;
            }

            GameObject obj = new GameObject("GameCountdownTimer");
            instance = obj.AddComponent<GameCountdownTimer>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            remainingSeconds = totalTimeSeconds;
        }

        private void Start()
        {
            ResolveReferences();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }

            if (panelBg != null) Destroy(panelBg);
            if (overlayBg != null) Destroy(overlayBg);
            if (buttonBg != null) Destroy(buttonBg);
            if (buttonHoverBg != null) Destroy(buttonHoverBg);
        }

        private void ResolveReferences()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<LostInAngkorGameManager>();
            }

            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerBlockoutController>();
            }
        }

        private void Update()
        {
            if (penaltyPopupTimer > 0f)
            {
                penaltyPopupTimer -= Time.unscaledDeltaTime;
                if (penaltyPopupTimer <= 0f)
                {
                    penaltyPopup = "";
                }
            }

            if (gameOverShown)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            ResolveReferences();

            if (!timerStarted)
            {
                if (gameManager != null)
                {
                    if (gameManager.IsGameplayActive)
                    {
                        timerStarted = true;
                    }
                }
                else
                {
                    Keyboard kb = Keyboard.current;
                    if (kb != null && (
                        kb.wKey.isPressed || kb.aKey.isPressed ||
                        kb.sKey.isPressed || kb.dKey.isPressed ||
                        kb.upArrowKey.isPressed || kb.downArrowKey.isPressed ||
                        kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed ||
                        kb.eKey.wasPressedThisFrame))
                    {
                        timerStarted = true;
                    }
                }

                return;
            }

            // Pause automatically when Victory (Time.timeScale == 0) is shown
            if (Time.timeScale <= 0f)
            {
                return;
            }

            remainingSeconds -= Time.deltaTime;
            if (remainingSeconds <= 0f)
            {
                TriggerGameOver();
            }
        }

        public void ApplyWrongAnswerPenalty()
        {
            ApplyWrongAnswerPenalty(wrongAnswerPenaltySeconds);
        }

        public void ApplyWrongAnswerPenalty(float seconds)
        {
            if (gameOverShown)
            {
                return;
            }

            timerStarted = true;
            remainingSeconds = Mathf.Max(0f, remainingSeconds - seconds);
            penaltyPopup = $"-{Mathf.CeilToInt(seconds)}s!";
            penaltyPopupTimer = 2.2f;

            if (remainingSeconds <= 0f)
            {
                TriggerGameOver();
            }
        }

        private void TriggerGameOver()
        {
            remainingSeconds = 0f;
            gameOverShown = true;

            ResolveReferences();
            if (playerController != null)
            {
                playerController.SetGameplayEnabled(false);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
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
            if (boxStyle != null) return;

            panelBg = MakeTex(new Color(0.08f, 0.06f, 0.05f, 0.9f));
            overlayBg = MakeTex(new Color(0.04f, 0.02f, 0.02f, 0.8f));
            buttonBg = MakeTex(new Color(0.62f, 0.43f, 0.16f, 1f));
            buttonHoverBg = MakeTex(new Color(0.82f, 0.58f, 0.22f, 1f));

            boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = panelBg },
                padding = new RectOffset(14, 14, 10, 10)
            };

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.82f, 0.45f, 1f) }
            };

            timeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            penaltyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.3f, 0.25f, 1f) }
            };

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 44,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.32f, 0.25f, 1f) }
            };

            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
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
            GUI.depth = -1100;
            GUI.enabled = true;

            if (gameOverShown)
            {
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), overlayBg);

                float w = Mathf.Min(540f, Screen.width - 40f);
                float h = 300f;
                Rect box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
                GUI.Box(box, GUIContent.none, boxStyle);

                GUI.Label(new Rect(box.x + 20f, box.y + 30f, w - 40f, 58f), "TIME'S UP!", titleStyle);
                GUI.Label(
                    new Rect(box.x + 30f, box.y + 100f, w - 60f, 70f),
                    "You ran out of time and remain trapped in Angkor.",
                    bodyStyle);

                float gap = 16f;
                float btnW = (w - 60f - gap) * 0.5f;
                float btnY = box.y + h - 78f;

                if (GUI.Button(new Rect(box.x + 30f, btnY, btnW, 48f), "TRY AGAIN", buttonStyle))
                {
                    RestartGame();
                }

                if (GUI.Button(new Rect(box.x + 30f + btnW + gap, btnY, btnW, 48f), "QUIT", buttonStyle))
                {
                    QuitGame();
                }

                return;
            }

            if (!timerStarted)
            {
                return;
            }

            int total = Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds));
            int minutes = total / 60;
            int seconds = total % 60;
            string formatted = $"{minutes:00}:{seconds:00}";

            bool urgent = remainingSeconds <= 60f || penaltyPopupTimer > 0f;
            timeStyle.normal.textColor = urgent
                ? new Color(1f, 0.32f, 0.25f, 1f)
                : Color.white;

            float width = 164f;
            float height = 74f;
            Rect timerRect = new Rect(Screen.width - width - 16f, 16f, width, height);
            GUI.Box(timerRect, GUIContent.none, boxStyle);
            GUI.Label(new Rect(timerRect.x, timerRect.y + 6f, width, 20f), "TIME LEFT", labelStyle);
            GUI.Label(new Rect(timerRect.x, timerRect.y + 24f, width, 42f), formatted, timeStyle);

            if (!string.IsNullOrEmpty(penaltyPopup))
            {
                GUI.Label(
                    new Rect(timerRect.x, timerRect.yMax + 6f, width, 30f),
                    penaltyPopup,
                    penaltyStyle);
            }
        }
    }
}