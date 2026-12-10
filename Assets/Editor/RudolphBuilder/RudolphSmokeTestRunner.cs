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
    /// Runs the smoke-test scenario inside Play Mode. Editor-assembly MonoBehaviours cannot be attached,
    /// so the scenario is a plain iterator stepped from EditorApplication.update (once per editor tick).
    /// </summary>
    public class RudolphSmokeTestRunner
    {
        private readonly StringBuilder report = new StringBuilder();
        private readonly List<string> loggedErrors = new List<string>();
        private string reportPath;
        private int failures;
        private int passes;

        // PlayerPrefs keys the test changes; restored at the end.
        private static readonly string[] FloatKeys = { "rudolph.bestTime", "settings.masterVolume" };
        private static readonly string[] IntKeys = { "rudolph.bestScore", "settings.difficulty" };
        private readonly Dictionary<string, object> savedPrefs = new Dictionary<string, object>();

        private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();

        public RudolphSmokeTestRunner(string path)
        {
            reportPath = path;
            Application.logMessageReceived += OnLog;
            SavePrefs();
            stack.Push(Run());
            EditorApplication.update += Tick;
        }

        private void Tick()
        {
            if (!EditorApplication.isPlaying || stack.Count == 0) return;
            IEnumerator top = stack.Peek();
            bool moved;
            try { moved = top.MoveNext(); }
            catch (System.Exception e)
            {
                failures++;
                Line("[FAIL] Scenario threw: " + e);
                stack.Clear();
                stack.Push(Complete());
                return;
            }
            if (!moved) { stack.Pop(); return; }
            if (top.Current is IEnumerator nested) stack.Push(nested);
        }

        private void Stop()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                loggedErrors.Add(type + ": " + condition + "\n" + stackTrace);
        }

        private IEnumerator Run()
        {
            Line("Rudolph smoke test — " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Line("Unity " + Application.unityVersion);

            // ---------------------------------------------------------------- main menu
            yield return WaitRealtime(1.5f);
            Check(SceneManager.GetActiveScene().name == "MainMenu", "Main menu scene loads first");
            Check(Object.FindAnyObjectByType<MainMenuController>() != null, "MainMenuController present");
            Check(GameObject.Find("ChaseLoop") != null, "Menu diorama chase loop present");

            float previousVolume = SettingsManager.MasterVolume;
            SettingsManager.SetMasterVolume(0.25f);
            Check(Mathf.Approximately(AudioListener.volume, 0.25f), "Master volume applies to AudioListener");
            Check(Mathf.Approximately(PlayerPrefs.GetFloat("settings.masterVolume", -1f), 0.25f), "Master volume persisted to PlayerPrefs");
            SettingsManager.SetMasterVolume(previousVolume);

            // ---------------------------------------------------------------- start game
            SceneLoader.LoadGame();
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "RudolphEscape" && GameManager.Instance != null, 10f);
            Check(GameManager.Instance != null, "Game scene loads with GameManager");
            if (GameManager.Instance == null) { yield return Complete(); yield break; }

            Check(GameManager.Instance.State == GameState.Intro, "Game starts in intro countdown");
            yield return WaitUntil(() => GameManager.Instance.State == GameState.Playing, 8f);
            Check(GameManager.Instance.State == GameState.Playing, "Countdown ends in Playing state");

            var player = Object.FindAnyObjectByType<RudolphController>();
            var santa = Object.FindAnyObjectByType<SantaChaser>();
            var score = ScoreManager.Instance;
            Check(player != null && santa != null && score != null, "Player, Santa and ScoreManager present");
            Check(score.TotalBells > 0, "Bells registered (" + score.TotalBells + ")");

            float gapBefore = santa.Gap;
            yield return WaitGame(1.5f);
            Check(score.ElapsedTime > 1f, "Run timer advances (" + score.ElapsedTime.ToString("0.00") + " s)");
            Check(santa.Gap < gapBefore - 1f, "Santa closes in on a stationary Rudolph (" + gapBefore.ToString("0.0") + " m -> " + santa.Gap.ToString("0.0") + " m)");
            Check(GameObject.Find("SantaCam (Rear View)")?.GetComponent<Camera>()?.targetTexture != null, "Santa Cam renders to a RenderTexture");

            // ---------------------------------------------------------------- pause / resume
            GameManager.Instance.Pause();
            yield return null;
            Check(GameManager.Instance.State == GameState.Paused && Time.timeScale == 0f, "Pause freezes time");
            Check(GameObject.Find("PausePanel") != null, "Pause panel shown");
            GameManager.Instance.Resume();
            yield return null;
            Check(GameManager.Instance.State == GameState.Playing && Time.timeScale == 1f, "Resume restores time");

            // ---------------------------------------------------------------- bell
            Collectible bell = null;
            foreach (var c in Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
                if (!c.IsCollected && (bell == null || Vector3.Distance(c.transform.position, player.transform.position) < Vector3.Distance(bell.transform.position, player.transform.position)))
                    bell = c;
            if (bell != null)
            {
                int scoreBefore = score.Score;
                player.Teleport(bell.transform.position + Vector3.down * 0.6f, player.transform.rotation);
                yield return WaitGame(0.4f);
                Check(score.BellsCollected == 1 && score.Score > scoreBefore, "Bell pickup adds score (" + score.Score + ")");
            }
            else Check(false, "Found a bell to collect");

            // ---------------------------------------------------------------- checkpoint
            Checkpoint first = null;
            foreach (var cp in Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
                if (first == null || cp.Order < first.Order) first = cp;
            player.Teleport(first.transform.position + Vector3.up * 0.3f, first.transform.rotation);
            yield return WaitGame(0.5f);
            Check(LevelManager.Instance.HasCheckpoint && LevelManager.Instance.CurrentCheckpoint == first, "Checkpoint '" + first.DisplayName + "' activates");

            // ---------------------------------------------------------------- fall + continue
            Vector3 cpPos = first.transform.position;
            player.Teleport(cpPos + Vector3.down * 60f, first.transform.rotation);
            yield return WaitUntil(() => GameManager.Instance.State == GameState.GameOver, 4f);
            Check(GameManager.Instance.State == GameState.GameOver && GameManager.Instance.LastGameOverReason == GameOverReason.Fell, "Falling triggers Game Over (Fell)");
            yield return WaitRealtime(2.2f);
            Check(GameObject.Find("ResultPanel") != null, "Result screen shown after falling");
            Check(GameObject.Find("ContinueButton") != null, "Continue-from-checkpoint offered");

            GameManager.Instance.ContinueFromCheckpoint();
            yield return WaitUntil(() => GameManager.Instance.State == GameState.Playing, 8f);
            Check(GameManager.Instance.State == GameState.Playing, "Continue returns to Playing");
            Check(Vector3.Distance(player.transform.position, first.SpawnPoint.position) < 4f, "Rudolph respawned at checkpoint");
            Check(score.ContinuesUsed == 1, "Continue counted");
            Check(santa.Gap > 5f, "Santa reset behind Rudolph (" + santa.Gap.ToString("0.0") + " m)");

            // ---------------------------------------------------------------- caught by Santa
            Time.timeScale = 4f;
            yield return WaitUntil(() => GameManager.Instance.State == GameState.GameOver, 20f);
            Time.timeScale = 1f;
            Check(GameManager.Instance.State == GameState.GameOver && GameManager.Instance.LastGameOverReason == GameOverReason.Caught, "Santa catches a stationary Rudolph (Game Over: Caught)");
            yield return WaitRealtime(2.2f);

            // ---------------------------------------------------------------- restart on Hard + win
            int previousDifficulty = SettingsManager.Difficulty;
            SettingsManager.SetDifficulty(2);
            Check(PlayerPrefs.GetInt("settings.difficulty", -1) == 2, "Difficulty setting persisted to PlayerPrefs");
            GameManager.Instance.RestartLevel();
            yield return WaitRealtime(1f);
            yield return WaitUntil(() => GameManager.Instance != null && GameManager.Instance.State == GameState.Playing, 10f);
            Check(GameManager.Instance != null && GameManager.Instance.State == GameState.Playing, "Restart reloads into Playing");
            Check(ScoreManager.Instance.BellsCollected == 0 && ScoreManager.Instance.ContinuesUsed == 0, "Restart resets run stats");

            player = Object.FindAnyObjectByType<RudolphController>();
            santa = Object.FindAnyObjectByType<SantaChaser>();
            Check(santa.Difficulty == 2 && Mathf.Approximately(santa.EffectiveBaseSpeed, santa.BaseSpeed * 1.15f), "Hard difficulty applies on restart: Santa x1.15 speed (" + santa.EffectiveBaseSpeed.ToString("0.00") + " m/s)");
            Check(Mathf.Approximately(ScoreManager.Instance.ScoreMultiplier, 1.5f), "Hard difficulty score multiplier x1.5");

            yield return ParkourChecks(player, santa);

            var finish = Object.FindAnyObjectByType<FinishZone>();
            player.Teleport(finish.transform.position, player.transform.rotation);
            yield return WaitUntil(() => GameManager.Instance.State == GameState.Won, 4f);
            Check(GameManager.Instance.State == GameState.Won, "Reaching the refuge wins the game");
            yield return WaitRealtime(2.2f);
            Check(GameManager.Instance.LastResult.Won && GameManager.Instance.LastResult.FinalScore >= 0, "Win result computed (score " + GameManager.Instance.LastResult.FinalScore + ")");
            Check(ScoreManager.BestTime > 0f, "Best time saved (" + ScoreManager.FormatTime(ScoreManager.BestTime) + ")");
            Check(GameObject.Find("ResultPanel") != null && GameObject.Find("ContinueButton") == null, "Win screen shown without continue button");
            Check(GameManager.Instance.LastResult.Difficulty == 2 && Mathf.Approximately(GameManager.Instance.LastResult.ScoreMultiplier, 1.5f), "Win result records Hard difficulty and x1.5 multiplier");
            SettingsManager.SetDifficulty(previousDifficulty);

            // ---------------------------------------------------------------- back to menu
            GameManager.Instance.ReturnToMainMenu();
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu", 10f);
            yield return WaitRealtime(1.5f);
            Check(SceneManager.GetActiveScene().name == "MainMenu" && Time.timeScale == 1f, "Return to main menu (time scale reset)");

            yield return Complete();
        }

        /// <summary>Drives the real movement code through RudolphController.SetTestInput and checks the parkour systems.</summary>
        private IEnumerator ParkourChecks(RudolphController player, SantaChaser santa)
        {
            santa.enabled = false; // keep Santa out of the way while the movement checks run
            Quaternion north = Quaternion.identity;

            // Sprint, stamina and exhaustion (village street, running into the first fence).
            player.Teleport(new Vector3(0f, 0.1f, -8f), north);
            yield return WaitGame(0.2f);
            player.SetTestInput(Vector3.forward, false, true, false);
            yield return WaitGame(0.9f);
            Check(player.IsSprinting && player.HorizontalSpeed > player.RunSpeed + 1f, "Sprint is faster than running (" + player.HorizontalSpeed.ToString("0.0") + " m/s)");
            Check(player.Stamina01 < 0.9f, "Sprinting drains stamina (" + player.Stamina01.ToString("0.00") + ")");
            yield return WaitUntil(() => player.IsExhausted, 6f);
            Check(player.IsExhausted, "Emptying stamina makes Rudolph exhausted");
            yield return WaitGame(0.3f);
            Check(!player.IsSprinting, "Exhausted Rudolph cannot sprint");
            player.ClearTestInput();

            // Slide under the MERRY CHRISTMAS banner (z 77.5, bottom 0.95 m).
            player.Teleport(new Vector3(4.5f, 0.1f, 69.5f), north);
            yield return WaitGame(0.2f);
            player.SetTestInput(Vector3.forward, false, false, false);
            yield return WaitGame(0.55f);
            player.SetTestInput(Vector3.forward, false, false, true);
            yield return null;
            yield return null;
            Check(player.IsSliding && player.ColliderHeight < 1f, "Slide starts and shrinks the collider (height " + player.ColliderHeight.ToString("0.00") + ")");
            player.SetTestInput(Vector3.forward, false, false, false);
            yield return WaitGame(1.2f);
            Check(player.transform.position.z > 78.2f, "Sliding passes under the banner (z " + player.transform.position.z.ToString("0.0") + ")");
            yield return WaitGame(0.6f);
            Check(!player.IsSliding && player.ColliderHeight > 1.3f, "Rudolph stands up again after the slide");
            player.ClearTestInput();

            // Mantle onto the 2.4 m crate wall (z 85.2).
            player.Teleport(new Vector3(-4f, 0.1f, 82.4f), north);
            yield return WaitGame(0.2f);
            player.SetTestInput(Vector3.forward, false, false, false);
            yield return WaitGame(0.25f);
            player.SetTestInput(Vector3.forward, true, false, false);
            bool mantled = false;
            float end = Time.time + 1.6f;
            while (Time.time < end && !(mantled && !player.IsMantling))
            {
                if (player.IsMantling) mantled = true;
                yield return null;
            }
            player.ClearTestInput(); // stop on top (the crates are only 1.6 m deep)
            yield return WaitGame(0.2f);
            Check(mantled && player.transform.position.y > 2.2f, "Jumping at the crate wall mantles on top (y " + player.transform.position.y.ToString("0.00") + ")");

            // Conveyor belt (toy factory R2) pushes an idle Rudolph back toward Santa.
            player.Teleport(new Vector3(110f, 11.7f, 444f), north);
            yield return WaitGame(1.0f);
            Check(player.transform.position.z < 442.5f, "Conveyor belt pushes Rudolph backwards (z 444 -> " + player.transform.position.z.ToString("0.0") + ")");

            // Swinging hammer knocks Rudolph sideways on the catwalk.
            player.Teleport(new Vector3(110f, 12.1f, 512f), north);
            bool knocked = false;
            end = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < end && !knocked)
            {
                knocked = player.IsStumbling || Mathf.Abs(player.transform.position.x - 110f) > 0.8f;
                yield return null;
            }
            player.Teleport(new Vector3(110f, 12.1f, 497f), north); // back to safety before the fall
            Check(knocked, "Swinging hammer knocks Rudolph back");
            yield return WaitGame(0.3f);
            Check(GameManager.Instance.State == GameState.Playing, "Still playing after the hammer check");

            // Santa outpaces a plain run once his checkpoint speed is above Rudolph's run speed.
            player.Teleport(new Vector3(0f, 0.1f, -8f), north);
            santa.enabled = true;
            santa.ResetChase(new Vector3(0f, 0f, -20f)); // 12 m: inside the Hard leash, so this is his base speed
            santa.BaseSpeed = 7.95f; // checkpoint 3 speed (x1.15 on Hard)
            santa.SkipGraceForTests();
            player.SetTestInput(Vector3.forward, false, false, false);
            yield return WaitGame(1.3f);
            float gap1 = santa.Gap;
            yield return WaitGame(1.3f);
            float gap2 = santa.Gap;
            player.ClearTestInput();
            Check(gap2 < gap1 - 0.3f, "Santa gains on a running (not sprinting) Rudolph (" + gap1.ToString("0.0") + " m -> " + gap2.ToString("0.0") + " m)");

            // Lunge when close.
            player.Teleport(new Vector3(0f, 0.1f, -8f), north);
            santa.ResetChase(new Vector3(0f, 0f, -16f));
            santa.SkipGraceForTests();
            int lunges = santa.LungesStarted;
            yield return WaitUntil(() => santa.LungesStarted > lunges, 4f);
            bool lunged = santa.LungesStarted > lunges && (santa.IsLungeWindup || santa.IsLunging);
            santa.enabled = false;
            Check(lunged, "Santa winds up a lunge when he gets close");
            Check(GameManager.Instance.State == GameState.Playing, "Still playing after the lunge check");

            // Present throw lands on an idle Rudolph and makes him stumble.
            player.Teleport(new Vector3(0f, 0.1f, -5f), north);
            yield return WaitGame(0.3f);
            int thrown = santa.PresentsThrown;
            bool launched = santa.TryThrow();
            Check(launched && santa.PresentsThrown == thrown + 1, "Santa throws a present from his pool");
            yield return WaitUntil(() => player.IsStumbling, 2.5f);
            Check(player.IsStumbling, "A present landing on Rudolph makes him stumble");

            // Candy-cane hook.
            SantaTuning hard = santa.Tuning;
            Check(hard.LeashDistance < SantaTuning.Normal.LeashDistance && hard.HookEnabled && hard.HookCooldown < SantaTuning.Normal.HookCooldown &&
                  hard.SpeedMultiplier > SantaTuning.Normal.SpeedMultiplier && !SantaTuning.Easy.HookEnabled,
                "Hard tuning: faster Santa, 12 m leash, more frequent hook than Normal; no hook on Easy");

            // A hit yanks an idle Rudolph back toward Santa and stuns him.
            yield return WaitUntil(() => !player.IsStumbling, 3f);
            player.Teleport(new Vector3(0f, 0.1f, -5f), north);
            santa.enabled = true;
            santa.ResetChase(new Vector3(0f, 0f, -14f));
            santa.SkipGraceForTests();
            yield return null;
            int hookHits = santa.HookHits;
            int hooksThrown = santa.HooksThrown;
            bool aimed = santa.TryHook() && santa.IsHookWindup;
            Check(aimed, "Santa winds up the candy-cane hook at mid range");
            yield return WaitUntil(() => santa.HookHits > hookHits, 2f);
            santa.enabled = false; // the yank pulls Rudolph toward Santa: stop him before a lunge or catch
            bool hooked = santa.HookHits == hookHits + 1 && santa.HooksThrown == hooksThrown + 1;
            yield return WaitGame(0.25f);
            float pulledZ = player.transform.position.z;
            Check(hooked && player.IsStumbling && pulledZ < -5.4f,
                "Hook hits an idle Rudolph, yanks him toward Santa and stuns him (z -5.0 -> " + pulledZ.ToString("0.0") + ")");
            Check(GameManager.Instance.State == GameState.Playing, "Still playing after the hook hit");

            // The hook leads its target: sprinting straight away doesn't outrun it.
            yield return WaitUntil(() => !player.IsStumbling && !santa.IsHookBusy, 3f);
            player.Teleport(new Vector3(0f, 0.1f, -8f), north);
            santa.enabled = true;
            santa.ResetChase(new Vector3(0f, 0f, -17f));
            santa.SkipGraceForTests();
            player.SetTestInput(Vector3.forward, false, true, false);
            yield return WaitGame(0.5f);
            hookHits = santa.HookHits;
            bool aimedSprint = santa.TryHook();
            yield return WaitUntil(() => santa.HookHits > hookHits || (!santa.IsHookBusy && santa.HooksThrown > hooksThrown + 1), 3f);
            santa.enabled = false;
            player.ClearTestInput();
            Check(aimedSprint && santa.HookHits == hookHits + 1, "Hook catches a Rudolph sprinting straight away (it aims ahead of him)");

            // Sliding ducks under it: the hook flies ~1 m up, the slide collider is 0.7 m tall.
            yield return WaitUntil(() => !player.IsStumbling && !santa.IsHookBusy, 3f);
            player.Teleport(new Vector3(0f, 0.1f, -8f), north);
            santa.enabled = true;
            santa.ResetChase(new Vector3(0f, 0f, -17f));
            santa.SkipGraceForTests();
            player.SetTestInput(Vector3.forward, false, true, false);
            yield return WaitGame(0.5f);
            hookHits = santa.HookHits;
            bool aimedRun = santa.TryHook();
            yield return WaitUntil(() => santa.IsHookFlying && Vector3.Distance(santa.HookTip, player.transform.position) < 4.5f, 2.5f);
            bool closing = santa.IsHookFlying;
            player.SetTestInput(Vector3.forward, false, true, true);
            yield return null;
            yield return null;
            bool ducked = player.IsSliding;
            yield return WaitUntil(() => !santa.IsHookBusy, 2f);
            player.ClearTestInput();
            santa.enabled = false;
            Check(aimedRun && closing && ducked && santa.HookHits == hookHits,
                "Sliding ducks under the candy-cane hook (hook led the sprinting Rudolph: " + closing + ", slid: " + ducked + ")");

            // Easy has no hook.
            santa.Difficulty = 0;
            Check(!santa.TryHook(), "No candy-cane hook on Easy");
            santa.Difficulty = 2;
            yield return WaitUntil(() => !player.IsStumbling, 2f);
            player.Teleport(new Vector3(0f, 0.1f, -5f), north);

            santa.enabled = true;
            santa.ResetChase(new Vector3(0f, 0f, -40f));
            yield return null;
        }

        private IEnumerator Complete()
        {
            RestorePrefs();
            Line("");
            Line("Logged errors/exceptions during run: " + loggedErrors.Count);
            foreach (string e in loggedErrors) Line("  " + e.Replace("\n", "\n    "));
            if (loggedErrors.Count > 0) failures++;
            Line("");
            Line($"RESULT: {(failures == 0 ? "PASS" : "FAIL")} — {passes} checks passed, {failures} failed");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, report.ToString());
            Debug.Log("[RudolphSmokeTest] Report written to " + reportPath + "\n" + report);
            yield return null;
            Stop();
            RudolphSmokeTest.ReportResult(failures);
        }

        private void Check(bool condition, string description)
        {
            if (condition) passes++; else failures++;
            Line((condition ? "[PASS] " : "[FAIL] ") + description);
        }

        private void Line(string text) => report.AppendLine(text);

        private static IEnumerator WaitGame(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeoutRealtime)
        {
            float end = Time.realtimeSinceStartup + timeoutRealtime;
            while (Time.realtimeSinceStartup < end)
            {
                bool done;
                try { done = condition(); } catch { done = false; }
                if (done) yield break;
                yield return null;
            }
        }

        private void SavePrefs()
        {
            foreach (string k in FloatKeys) if (PlayerPrefs.HasKey(k)) savedPrefs[k] = PlayerPrefs.GetFloat(k);
            foreach (string k in IntKeys) if (PlayerPrefs.HasKey(k)) savedPrefs[k] = PlayerPrefs.GetInt(k);
        }

        private void RestorePrefs()
        {
            foreach (string k in FloatKeys)
            {
                if (savedPrefs.TryGetValue(k, out object v)) PlayerPrefs.SetFloat(k, (float)v); else PlayerPrefs.DeleteKey(k);
            }
            foreach (string k in IntKeys)
            {
                if (savedPrefs.TryGetValue(k, out object v)) PlayerPrefs.SetInt(k, (int)v); else PlayerPrefs.DeleteKey(k);
            }
            PlayerPrefs.Save();
        }
    }
}
