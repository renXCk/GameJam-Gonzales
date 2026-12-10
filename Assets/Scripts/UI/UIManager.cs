using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RudolphGame
{
    /// <summary>
    /// In-game UI: HUD (score, bells, time, Santa proximity meter, stamina, danger vignette, hints),
    /// countdown, pause menu, settings and the win / game-over result screen.
    /// Also routes the Escape key (pause / resume / close settings).
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Gameplay References")]
        [SerializeField] private RudolphController player;
        [SerializeField] private SantaChaser santa;

        [Header("HUD")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text bellText;
        [SerializeField] private Text timeText;
        [SerializeField] private Image santaMeterFill;
        [SerializeField] private Text santaDistanceText;
        [SerializeField] private Text santaWarningText;
        [SerializeField] private CanvasGroup staminaGroup;
        [SerializeField] private Image staminaFill;
        [SerializeField] private Image dangerVignette;
        [SerializeField] private Text countdownText;
        [SerializeField] private CanvasGroup messageGroup;
        [SerializeField] private Text messageText;
        [TextArea]
        [SerializeField] private string introMessage = "Santa wants you back in the sleigh harness!\nRun to the Reindeer Refuge!";

        [Header("Pause")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button pauseFirstButton;
        [SerializeField] private SettingsPanel settingsPanel;

        [Header("Results")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text resultSubtitleText;
        [SerializeField] private Text resultStatsText;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Text retryButtonLabel;

        private static readonly Color SafeColor = new Color(0.35f, 0.85f, 0.45f);
        private static readonly Color WarningColor = new Color(1f, 0.8f, 0.2f);
        private static readonly Color DangerColor = new Color(1f, 0.18f, 0.15f);

        private int shownScore = -1;
        private int shownBells = -1;
        private int shownTenths = -1;
        private int shownDistance = -1;
        private float messageTimer;
        private float countdownTimer;
        private Color staminaBaseColor = Color.white;
        private string closeWarning = "SANTA IS RIGHT BEHIND YOU!";
        private const string LungeWarning = "SANTA'S LUNGING! SPRINT!";
        private const string HookWarning = "HOOK! JUMP, SLIDE OR SIDESTEP!";
        private readonly StringBuilder builder = new StringBuilder(256);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (resultPanel != null) resultPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            if (messageGroup != null) messageGroup.alpha = 0f;
            if (countdownText != null) countdownText.text = "";
            if (santaWarningText != null)
            {
                santaWarningText.enabled = false;
                closeWarning = santaWarningText.text;
            }
            if (staminaFill != null) staminaBaseColor = staminaFill.color;
        }

        private void OnEnable()
        {
            // GameManager.Instance is assigned in its Awake (execution order -100), before this runs.
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged += HandleStateChanged;
                GameManager.Instance.CountdownTick += HandleCountdown;
                GameManager.Instance.ResultReady += ShowResults;
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged -= HandleStateChanged;
                GameManager.Instance.CountdownTick -= HandleCountdown;
                GameManager.Instance.ResultReady -= ShowResults;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            ShowMessage(introMessage, 3.5f);
            RefreshHud(true);
        }

        private void Update()
        {
            HandleEscape();
            RefreshHud(false);
            AnimateTransientText();
        }

        // ------------------------------------------------------------------ input

        private void HandleEscape()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || GameManager.Instance == null) return;

            if (settingsPanel != null && settingsPanel.IsOpen)
            {
                OnSettingsClosed();
                return;
            }
            if (GameManager.Instance.State == GameState.Playing) GameManager.Instance.Pause();
            else if (GameManager.Instance.State == GameState.Paused) GameManager.Instance.Resume();
        }

        // ------------------------------------------------------------------ HUD

        private void RefreshHud(bool force)
        {
            ScoreManager score = ScoreManager.Instance;
            if (score != null)
            {
                if (force || score.Score != shownScore)
                {
                    shownScore = score.Score;
                    if (scoreText != null) scoreText.text = "SCORE  " + shownScore.ToString("N0");
                }
                if (force || score.BellsCollected != shownBells)
                {
                    shownBells = score.BellsCollected;
                    if (bellText != null) bellText.text = "BELLS  " + shownBells + " / " + score.TotalBells;
                }
                int tenths = Mathf.FloorToInt(score.ElapsedTime * 10f);
                if (force || tenths != shownTenths)
                {
                    shownTenths = tenths;
                    if (timeText != null) timeText.text = "TIME  " + ScoreManager.FormatTime(tenths / 10f);
                }
            }

            if (santa != null)
            {
                float danger = santa.Danger01;
                int distance = Mathf.RoundToInt(santa.Gap);
                if (force || distance != shownDistance)
                {
                    shownDistance = distance;
                    if (santaDistanceText != null) santaDistanceText.text = "SANTA  " + distance + " m";
                }
                Color meterColor = danger < 0.5f
                    ? Color.Lerp(SafeColor, WarningColor, danger * 2f)
                    : Color.Lerp(WarningColor, DangerColor, (danger - 0.5f) * 2f);
                if (santaMeterFill != null)
                {
                    santaMeterFill.fillAmount = Mathf.Max(0.03f, danger);
                    santaMeterFill.color = meterColor;
                }
                bool playing = GameManager.Instance != null && GameManager.Instance.IsPlaying;
                if (santaWarningText != null)
                {
                    bool hooking = playing && (santa.IsHookWindup || santa.IsHookFlying);
                    bool lunging = playing && (santa.IsLungeWindup || santa.IsLunging || hooking);
                    bool warn = playing && (danger > 0.7f || lunging);
                    santaWarningText.enabled = warn;
                    if (warn)
                    {
                        string text = hooking ? HookWarning : lunging ? LungeWarning : closeWarning;
                        if (santaWarningText.text != text) santaWarningText.text = text;
                        float speed = lunging ? 16f : 7f;
                        float pulse = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * speed));
                        santaWarningText.color = new Color(DangerColor.r, DangerColor.g, DangerColor.b, pulse);
                        santaWarningText.rectTransform.localScale = Vector3.one * (lunging ? 1.08f + 0.06f * pulse : 1f);
                    }
                }
                if (dangerVignette != null)
                {
                    float vignette = playing ? Mathf.InverseLerp(0.45f, 1f, danger) : 0f;
                    float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 8f);
                    Color c = dangerVignette.color;
                    c.a = Mathf.MoveTowards(c.a, vignette * 0.75f * pulse, Time.unscaledDeltaTime * 2f);
                    dangerVignette.color = c;
                }
            }

            if (player != null)
            {
                if (staminaFill != null)
                {
                    staminaFill.fillAmount = player.Stamina01;
                    // Exhausted: red and pulsing until it refills enough to sprint again.
                    staminaFill.color = player.IsExhausted
                        ? Color.Lerp(DangerColor, new Color(0.55f, 0.08f, 0.08f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f))
                        : staminaBaseColor;
                }
                if (staminaGroup != null)
                {
                    float target = player.Stamina01 < 0.999f || player.IsSprinting ? 1f : 0.25f;
                    staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, target, Time.unscaledDeltaTime * 3f);
                }
            }
        }

        private void AnimateTransientText()
        {
            float dt = Time.unscaledDeltaTime;
            if (messageGroup != null)
            {
                if (messageTimer > 0f)
                {
                    messageTimer -= dt;
                    messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, 1f, dt * 6f);
                }
                else
                {
                    messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, 0f, dt * 3f);
                }
            }

            if (countdownText != null && countdownTimer > 0f)
            {
                countdownTimer -= dt;
                float scale = 1f + Mathf.Clamp01(countdownTimer - 0.6f) * 1.2f;
                countdownText.rectTransform.localScale = Vector3.one * scale;
                if (countdownTimer <= 0f) countdownText.text = "";
            }
        }

        /// <summary>Shows a short message banner in the upper middle of the screen.</summary>
        public void ShowMessage(string message, float duration)
        {
            if (messageText == null) return;
            messageText.text = message;
            messageTimer = duration;
        }

        // ------------------------------------------------------------------ game state

        private void HandleCountdown(int value)
        {
            if (countdownText == null) return;
            countdownText.text = value > 0 ? value.ToString() : "RUN!";
            countdownText.color = value > 0 ? Color.white : new Color(1f, 0.85f, 0.2f);
            countdownTimer = value > 0 ? 1f : 0.9f;
        }

        private void HandleStateChanged(GameState state)
        {
            if (pausePanel != null)
            {
                bool paused = state == GameState.Paused;
                pausePanel.SetActive(paused);
                if (paused) Select(pauseFirstButton);
            }
            if (state != GameState.Paused && settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Close();
            if (state == GameState.Intro && resultPanel != null) resultPanel.SetActive(false);
            if (hudRoot != null) hudRoot.SetActive(true);
        }

        private void ShowResults()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || resultPanel == null) return;
            RunResult result = gm.LastResult;

            if (result.Won)
            {
                resultTitleText.text = "YOU ESCAPED!";
                resultTitleText.color = new Color(1f, 0.85f, 0.25f);
                resultSubtitleText.text = "Rudolph made it to the Reindeer Refuge. Santa will have to find another nose!";
            }
            else if (gm.LastGameOverReason == GameOverReason.Fell)
            {
                resultTitleText.text = "OOPS! YOU FELL!";
                resultTitleText.color = new Color(0.55f, 0.8f, 1f);
                resultSubtitleText.text = "Dark water and bottomless chasms are deadly. Watch your step!";
            }
            else
            {
                resultTitleText.text = "CAUGHT BY SANTA!";
                resultTitleText.color = DangerColor;
                resultSubtitleText.text = "\"Ho ho ho! Back to the sleigh, Rudolph!\"";
            }

            builder.Clear();
            builder.Append("Time: ").Append(ScoreManager.FormatTime(result.Time)).Append('\n');
            builder.Append("Bells: ").Append(result.Bells).Append(" / ").Append(result.TotalBells)
                   .Append("   (").Append(result.BellScore.ToString("N0")).Append(" pts)\n");
            if (result.Won)
            {
                builder.Append("Time bonus: +").Append(result.TimeBonus.ToString("N0")).Append('\n');
                if (result.ContinuePenalty > 0)
                    builder.Append("Checkpoint continues (").Append(result.Continues).Append("): -")
                           .Append(result.ContinuePenalty.ToString("N0")).Append('\n');
            }
            if (result.Won)
                builder.Append("Difficulty: ").Append(SettingsManager.DifficultyNames[Mathf.Clamp(result.Difficulty, 0, 2)])
                       .Append("  (x").Append(result.ScoreMultiplier.ToString("0.##")).Append(")\n");
            else
                builder.Append("Difficulty: ").Append(SettingsManager.DifficultyNames[Mathf.Clamp(result.Difficulty, 0, 2)]).Append('\n');
            builder.Append("\n<size=44><b>SCORE: ").Append(result.FinalScore.ToString("N0")).Append("</b></size>");
            if (result.NewBestScore) builder.Append("  <color=#FFD84A>NEW BEST!</color>");
            builder.Append('\n');
            float bestTime = ScoreManager.BestTime;
            builder.Append("<size=24>Best score: ").Append(ScoreManager.BestScore.ToString("N0"));
            builder.Append("    Best time: ").Append(bestTime > 0f ? ScoreManager.FormatTime(bestTime) : "--");
            if (result.NewBestTime) builder.Append("  <color=#FFD84A>NEW RECORD TIME!</color>");
            builder.Append("</size>");
            resultStatsText.text = builder.ToString();

            bool canContinue = !result.Won && LevelManager.Instance != null && LevelManager.Instance.HasCheckpoint;
            if (continueButton != null) continueButton.gameObject.SetActive(canContinue);
            if (retryButtonLabel != null) retryButtonLabel.text = result.Won ? "Play Again" : "Restart Level";

            resultPanel.SetActive(true);
            Select(canContinue ? continueButton : retryButton);
        }

        private static void Select(Selectable selectable)
        {
            if (selectable != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }

        // ------------------------------------------------------------------ button hooks (wired in the scene)

        public void OnResumePressed()
        {
            if (GameManager.Instance != null) GameManager.Instance.Resume();
        }

        public void OnRestartPressed()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        }

        public void OnSettingsPressed()
        {
            if (settingsPanel == null) return;
            if (pausePanel != null) pausePanel.SetActive(false);
            settingsPanel.Open();
        }

        public void OnSettingsClosed()
        {
            if (settingsPanel != null) settingsPanel.Close();
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused && pausePanel != null)
            {
                pausePanel.SetActive(true);
                Select(pauseFirstButton);
            }
        }

        public void OnMainMenuPressed()
        {
            if (GameManager.Instance != null) GameManager.Instance.ReturnToMainMenu();
            else SceneLoader.LoadMainMenu();
        }

        public void OnContinuePressed()
        {
            if (resultPanel != null) resultPanel.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.ContinueFromCheckpoint();
        }

        public void OnRetryPressed()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        }
    }
}
