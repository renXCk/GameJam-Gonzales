using System;
using System.Collections.Generic;
using UnityEngine;

namespace RudolphGame
{
    /// <summary>Summary of a finished run, shown on the result screen.</summary>
    [Serializable]
    public struct RunResult
    {
        public bool Won;
        public float Time;
        public int Bells;
        public int TotalBells;
        public int BellScore;
        public int TimeBonus;
        public int ContinuePenalty;
        public int FinalScore;
        public int Continues;
        public bool NewBestScore;
        public bool NewBestTime;
        public int Difficulty;
        public float ScoreMultiplier;
    }

    /// <summary>
    /// Tracks bells, score and run time; computes the final score and persists the best score / best time
    /// with PlayerPrefs. Supports checkpoint snapshots so a continue restores the state at that checkpoint.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        private const string BestScoreKey = "rudolph.bestScore";
        private const string BestTimeKey = "rudolph.bestTime";

        [SerializeField] private Transform collectiblesRoot;
        [Tooltip("Finishing faster than this (seconds) earns a time bonus.")]
        [SerializeField] private float parTime = 360f;
        [SerializeField] private int timeBonusPerSecond = 20;
        [SerializeField] private int continuePenalty = 250;

        public int Score { get; private set; }
        public int BellsCollected { get; private set; }
        public int TotalBells { get; private set; }
        public float ElapsedTime { get; private set; }
        public int ContinuesUsed { get; private set; }
        /// <summary>Difficulty this run started with (changes in Settings apply from the next run).</summary>
        public int RunDifficulty { get; set; } = 1;
        public float ScoreMultiplier => SantaTuning.For(RunDifficulty).ScoreMultiplier;

        /// <summary>Raised when score or bell count changes.</summary>
        public event Action Changed;

        public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);
        /// <summary>Best completion time in seconds, or 0 if the level has never been completed.</summary>
        public static float BestTime => PlayerPrefs.GetFloat(BestTimeKey, 0f);

        private readonly List<Collectible> collectedSinceCheckpoint = new List<Collectible>();
        private int snapshotScore;
        private int snapshotBells;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SettingsManager.EnsureLoaded();
            RunDifficulty = SettingsManager.Difficulty;
            Collectible[] bells = collectiblesRoot != null
                ? collectiblesRoot.GetComponentsInChildren<Collectible>(true)
                : FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            TotalBells = bells.Length;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPlaying)
                ElapsedTime += Time.deltaTime;
        }

        public void AddBell(Collectible bell)
        {
            BellsCollected++;
            Score += bell.ScoreValue;
            collectedSinceCheckpoint.Add(bell);
            Changed?.Invoke();
        }

        /// <summary>Remembers the current score so a later continue can roll back to it.</summary>
        public void TakeSnapshot()
        {
            snapshotScore = Score;
            snapshotBells = BellsCollected;
            collectedSinceCheckpoint.Clear();
        }

        /// <summary>Rolls back to the last checkpoint snapshot and re-enables bells collected since then.</summary>
        public void RestoreSnapshot()
        {
            foreach (Collectible bell in collectedSinceCheckpoint)
                if (bell != null) bell.ResetCollectible();
            collectedSinceCheckpoint.Clear();
            Score = snapshotScore;
            BellsCollected = snapshotBells;
            ContinuesUsed++;
            Changed?.Invoke();
        }

        /// <summary>Computes the result of the run and saves best score / best time when the level is completed.</summary>
        public RunResult FinalizeRun(bool won)
        {
            var result = new RunResult
            {
                Won = won,
                Time = ElapsedTime,
                Bells = BellsCollected,
                TotalBells = TotalBells,
                BellScore = Score,
                Continues = ContinuesUsed,
                Difficulty = RunDifficulty,
                ScoreMultiplier = ScoreMultiplier
            };

            if (won)
            {
                result.TimeBonus = Mathf.Max(0, Mathf.RoundToInt((parTime - ElapsedTime) * timeBonusPerSecond));
                result.ContinuePenalty = ContinuesUsed * continuePenalty;
                result.FinalScore = Mathf.Max(0, Mathf.RoundToInt((Score + result.TimeBonus - result.ContinuePenalty) * result.ScoreMultiplier));

                if (result.FinalScore > BestScore)
                {
                    PlayerPrefs.SetInt(BestScoreKey, result.FinalScore);
                    result.NewBestScore = true;
                }
                float bestTime = BestTime;
                if (bestTime <= 0f || ElapsedTime < bestTime)
                {
                    PlayerPrefs.SetFloat(BestTimeKey, ElapsedTime);
                    result.NewBestTime = true;
                }
                PlayerPrefs.Save();
            }
            else
            {
                result.FinalScore = Score;
            }
            return result;
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int minutes = (int)(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return $"{minutes}:{rest:00.0}";
        }
    }
}
