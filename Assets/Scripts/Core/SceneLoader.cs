using UnityEngine;
using UnityEngine.SceneManagement;

namespace RudolphGame
{
    /// <summary>Central place for scene names and scene transitions.</summary>
    public static class SceneLoader
    {
        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "RudolphEscape";

        public static void LoadMainMenu() => Load(MainMenuScene);

        public static void LoadGame() => Load(GameScene);

        public static void ReloadCurrentScene() => Load(SceneManager.GetActiveScene().name);

        private static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"Scene '{sceneName}' is not in the build settings. Run 'Rudolph > Build Game' in the editor.");
                return;
            }
            SceneManager.LoadScene(sceneName);
        }

        public static void QuitGame()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
