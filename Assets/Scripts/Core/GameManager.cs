using System;
using System.Collections;
using UnityEngine;

namespace RudolphGame
{
    public enum GameState
    {
        Intro,      // countdown before the chase starts (or resumes after a checkpoint continue)
        Playing,
        Paused,
        Won,
        GameOver
    }

    public enum GameOverReason
    {
        None,
        Caught,
        Fell
    }

    /// <summary>
    /// Owns the high-level game state of the escape level: intro countdown, playing, paused,
    /// won and game over. Other systems poll <see cref="State"/> or subscribe to <see cref="StateChanged"/>.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private float introDuration = 3f;
        [SerializeField] private float continueIntroDuration = 2f;
        [Tooltip("Real-time delay between the win / caught moment and the result screen.")]
        [SerializeField] private float resultScreenDelay = 1.6f;

        public GameState State { get; private set; } = GameState.Intro;
        public GameOverReason LastGameOverReason { get; private set; } = GameOverReason.None;
        public RunResult LastResult { get; private set; }

        /// <summary>Raised whenever <see cref="State"/> changes.</summary>
        public event Action<GameState> StateChanged;
        /// <summary>Countdown value: 3, 2, 1 then 0 for "RUN!".</summary>
        public event Action<int> CountdownTick;
        /// <summary>Raised when the result (win / game over) screen should be shown.</summary>
        public event Action ResultReady;

        public bool IsPlaying => State == GameState.Playing;

        private Coroutine introRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Duplicate GameManager found; destroying the newer one.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void Start()
        {
            AudioManager.Instance.PlayMusic(MusicTrack.Chase);
            BeginIntro(introDuration);
        }

        private void BeginIntro(float duration)
        {
            if (introRoutine != null) StopCoroutine(introRoutine);
            SetState(GameState.Intro);
            introRoutine = StartCoroutine(IntroRoutine(duration));
        }

        private IEnumerator IntroRoutine(float duration)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(duration));
            var wait = new WaitForSeconds(duration / steps);
            for (int i = steps; i > 0; i--)
            {
                CountdownTick?.Invoke(i);
                AudioManager.Play(SfxId.Countdown);
                yield return wait;
            }
            CountdownTick?.Invoke(0);
            AudioManager.Play(SfxId.Go);
            introRoutine = null;
            SetState(GameState.Playing);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void TriggerWin()
        {
            if (State != GameState.Playing) return;
            LastGameOverReason = GameOverReason.None;
            LastResult = ScoreManager.Instance != null ? ScoreManager.Instance.FinalizeRun(true) : default;
            SetState(GameState.Won);
            AudioManager.Play(SfxId.Win);
            StartCoroutine(ShowResultAfterDelay());
        }

        public void TriggerGameOver(GameOverReason reason)
        {
            if (State != GameState.Playing) return;
            LastGameOverReason = reason;
            LastResult = ScoreManager.Instance != null ? ScoreManager.Instance.FinalizeRun(false) : default;
            SetState(GameState.GameOver);
            AudioManager.Play(reason == GameOverReason.Fell ? SfxId.Splash : SfxId.Caught);
            if (reason == GameOverReason.Caught) AudioManager.Play(SfxId.SantaLaugh, 0.9f);
            StartCoroutine(ShowResultAfterDelay());
        }

        private IEnumerator ShowResultAfterDelay()
        {
            yield return new WaitForSecondsRealtime(resultScreenDelay);
            ResultReady?.Invoke();
        }

        /// <summary>Respawns Rudolph at the last checkpoint after a game over.</summary>
        public void ContinueFromCheckpoint()
        {
            if (State != GameState.GameOver) return;
            if (LevelManager.Instance == null || !LevelManager.Instance.HasCheckpoint)
            {
                RestartLevel();
                return;
            }
            StopAllCoroutines();
            LevelManager.Instance.RespawnAtCheckpoint();
            BeginIntro(continueIntroDuration);
        }

        public void RestartLevel()
        {
            SceneLoader.ReloadCurrentScene();
        }

        public void ReturnToMainMenu()
        {
            SceneLoader.LoadMainMenu();
        }

        private void SetState(GameState newState)
        {
            State = newState;
            bool lockCursor = newState == GameState.Playing || newState == GameState.Intro;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
            StateChanged?.Invoke(newState);
        }
    }
}
