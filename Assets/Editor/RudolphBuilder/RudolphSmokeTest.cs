using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RudolphGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RudolphGame.EditorTools
{
    /// <summary>
    /// Automated Play Mode smoke test of the full game loop, driven from the editor:
    /// countdown → playing, timer, bell pickup, checkpoint, fall + continue, pause/resume,
    /// Santa catching a stationary Rudolph, restart, reaching the finish (win + best score),
    /// settings persistence, and returning to the main menu. Any error or exception logged
    /// during the run fails the test. PlayerPrefs touched by the test are restored afterwards.
    ///
    /// Menu: Rudolph/Run Smoke Test (Play Mode)
    /// Batch: Unity.exe -batchmode -projectPath &lt;path&gt; -executeMethod RudolphGame.EditorTools.RudolphSmokeTest.RunBatch -smokeReport &lt;file&gt;
    /// (no -quit: the test exits the editor itself with code 0 = pass, 1 = fail, 2 = timeout)
    /// </summary>
    [InitializeOnLoad]
    public static class RudolphSmokeTest
    {
        private const string ActiveKey = "RudolphSmoke.Active";
        private const string BatchKey = "RudolphSmoke.Batch";
        private const string ReportKey = "RudolphSmoke.Report";
        private const string ResultKey = "RudolphSmoke.Result";
        private const string StartKey = "RudolphSmoke.Start";
        private const double TimeoutSeconds = 300;

        static RudolphSmokeTest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += WatchTimeout;
        }

        [MenuItem("Rudolph/Run Smoke Test (Play Mode)", priority = 40)]
        public static void RunFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Begin(false, Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/RudolphSmokeTest.txt")));
        }

        public static void RunBatch()
        {
            string report = null;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-smokeReport") report = args[i + 1];
            if (string.IsNullOrEmpty(report)) report = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/RudolphSmokeTest.txt"));
            Begin(true, report);
        }

        private static void Begin(bool batch, string reportPath)
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, batch);
            SessionState.SetString(ReportKey, reportPath);
            SessionState.SetInt(ResultKey, -1);
            SessionState.SetString(StartKey, EditorApplication.timeSinceStartup.ToString(System.Globalization.CultureInfo.InvariantCulture));
            EditorSceneManager.OpenScene(RudolphGameBuilder.MainMenuScenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                new RudolphSmokeTestRunner(SessionState.GetString(ReportKey, "RudolphSmokeTest.txt"));
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                Finish(SessionState.GetInt(ResultKey, 1));
            }
        }

        internal static void ReportResult(int failures)
        {
            SessionState.SetInt(ResultKey, failures > 0 ? 1 : 0);
            EditorApplication.ExitPlaymode();
        }

        private static void Finish(int code)
        {
            bool batch = SessionState.GetBool(BatchKey, false);
            SessionState.EraseBool(ActiveKey);
            Debug.Log("[RudolphSmokeTest] Finished with exit code " + code);
            if (batch) EditorApplication.Exit(code < 0 ? 1 : code);
        }

        private static void WatchTimeout()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            double.TryParse(SessionState.GetString(StartKey, "0"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double start);
            if (EditorApplication.timeSinceStartup - start < TimeoutSeconds) return;
            Debug.LogError("[RudolphSmokeTest] Timed out.");
            SessionState.EraseBool(ActiveKey);
            if (SessionState.GetBool(BatchKey, false)) EditorApplication.Exit(2);
            else if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        }
    }
}
