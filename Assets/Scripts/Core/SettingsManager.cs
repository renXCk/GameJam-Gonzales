using System;
using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Loads, applies and persists player settings with PlayerPrefs.
    /// Settings are applied automatically before the first scene loads.
    /// </summary>
    public static class SettingsManager
    {
        private const string MasterKey = "settings.masterVolume";
        private const string MusicKey = "settings.musicVolume";
        private const string SfxKey = "settings.sfxVolume";
        private const string SensitivityKey = "settings.mouseSensitivity";
        private const string QualityKey = "settings.qualityLevel";
        private const string FullscreenKey = "settings.fullscreen";
        private const string DifficultyKey = "settings.difficulty";

        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        public static float MasterVolume { get; private set; } = 0.8f;
        public static float MusicVolume { get; private set; } = 0.7f;
        public static float SfxVolume { get; private set; } = 0.9f;
        public static float MouseSensitivity { get; private set; } = 1f;
        public static int QualityLevel { get; private set; }
        public static bool Fullscreen { get; private set; } = true;
        /// <summary>0 = Easy, 1 = Normal (default), 2 = Hard. Read by SantaChaser and ScoreManager at the start of a run.</summary>
        public static int Difficulty { get; private set; } = 1;

        public static readonly string[] DifficultyNames = { "Easy", "Normal", "Hard" };
        public static string DifficultyName => DifficultyNames[Mathf.Clamp(Difficulty, 0, 2)];

        /// <summary>Raised after any setting changes.</summary>
        public static event Action Changed;

        private static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnStartup()
        {
            loaded = false;
            Load();
            ApplyAll();
        }

        public static void EnsureLoaded()
        {
            if (!loaded) Load();
        }

        public static void Load()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 0.8f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 0.7f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 0.9f));
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
            int levels = QualitySettings.names.Length;
            QualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()), 0, Mathf.Max(0, levels - 1));
            Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            Difficulty = Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, 2);
            loaded = true;
        }

        private static void ApplyAll()
        {
            AudioListener.volume = MasterVolume;
            if (QualitySettings.GetQualityLevel() != QualityLevel)
                QualitySettings.SetQualityLevel(QualityLevel, true);
#if !UNITY_EDITOR
            if (Screen.fullScreen != Fullscreen) ApplyFullscreen(Fullscreen);
#endif
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            AudioListener.volume = MasterVolume;
            PlayerPrefs.SetFloat(MasterKey, MasterVolume);
            Changed?.Invoke();
        }

        public static void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
            Changed?.Invoke();
        }

        public static void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxKey, SfxVolume);
            Changed?.Invoke();
        }

        public static void SetMouseSensitivity(float value)
        {
            MouseSensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            PlayerPrefs.SetFloat(SensitivityKey, MouseSensitivity);
            Changed?.Invoke();
        }

        public static void SetQualityLevel(int level)
        {
            int levels = QualitySettings.names.Length;
            if (levels == 0) return;
            QualityLevel = Mathf.Clamp(level, 0, levels - 1);
            QualitySettings.SetQualityLevel(QualityLevel, true);
            PlayerPrefs.SetInt(QualityKey, QualityLevel);
            Changed?.Invoke();
        }

        public static void SetFullscreen(bool fullscreen)
        {
            Fullscreen = fullscreen;
            ApplyFullscreen(fullscreen);
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            Changed?.Invoke();
        }

        public static void SetDifficulty(int difficulty)
        {
            Difficulty = Mathf.Clamp(difficulty, 0, 2);
            PlayerPrefs.SetInt(DifficultyKey, Difficulty);
            Changed?.Invoke();
        }

        private static void ApplyFullscreen(bool fullscreen)
        {
            if (fullscreen)
            {
                Resolution native = Screen.currentResolution;
                Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            }
        }

        /// <summary>Writes pending PlayerPrefs changes to disk.</summary>
        public static void Save() => PlayerPrefs.Save();
    }
}
