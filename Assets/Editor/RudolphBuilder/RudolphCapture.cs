using System.Collections.Generic;
using System.IO;
using RudolphGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RudolphGame.EditorTools
{
    /// <summary>
    /// Development helper: renders preview screenshots of the generated scenes (gameplay viewpoints
    /// and every UI screen) to PNG files, so the look can be reviewed without entering Play Mode.
    /// Uses the same camera → RenderTexture → ReadPixels approach as the Unity-Skills
    /// camera_screenshot skill. Overlay canvases are switched to Screen Space - Camera
    /// for the capture only; the scenes are never saved by this tool.
    ///
    /// Menu: Rudolph/Capture Preview Screenshots
    /// Batch: Unity.exe -batchmode -projectPath &lt;path&gt; -executeMethod RudolphGame.EditorTools.RudolphCapture.CaptureAllBatch -quit -captureDir &lt;folder&gt;
    /// (do not pass -nographics: a GPU device is required to render)
    /// </summary>
    public static class RudolphCapture
    {
        private const int Width = 1600;
        private const int Height = 900;

        [MenuItem("Rudolph/Capture Preview Screenshots", priority = 30)]
        public static void CaptureAllMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots"));
            CaptureAll(dir);
            EditorUtility.RevealInFinder(dir);
        }

        public static void CaptureAllBatch()
        {
            string dir = null;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-captureDir") dir = args[i + 1];
            if (string.IsNullOrEmpty(dir)) dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots"));
            CaptureAll(dir);
        }

        public static void CaptureAll(string dir)
        {
            Directory.CreateDirectory(dir);
            CaptureGameScene(dir);
            CaptureMenuScene(dir);
            Debug.Log("[RudolphCapture] Screenshots written to " + dir);
        }

        // ------------------------------------------------------------------ Game scene

        private static void CaptureGameScene(string dir)
        {
            EditorSceneManager.OpenScene(RudolphGameBuilder.GameScenePath, OpenSceneMode.Single);
            PrepareScene();
            Camera cam = FindCamera("Main Camera");
            var rear = GameObject.Find("SantaCam (Rear View)");
            if (rear != null) rear.SetActive(false);

            var ui = Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
            var so = new SerializedObject(ui);
            GameObject hud = Ref(so, "hudRoot");
            GameObject pause = Ref(so, "pausePanel");
            GameObject result = Ref(so, "resultPanel");
            GameObject settings = Ref(so, "settingsPanel");
            GameObject message = Ref(so, "messageGroup");
            GameObject countdown = Ref(so, "countdownText");

            SetActive(false, pause, result, settings, countdown);
            if (message != null) message.GetComponent<CanvasGroup>().alpha = 0f;

            WarmUp(cam);
            Transform player = GameObject.FindGameObjectWithTag("Player").transform;
            Vector3 p = player.position;
            Vector3 f = player.forward;

            // Gameplay view, as the chase camera sees it at the start (HUD on), then the same without HUD.
            Shot(cam, dir, "01_gameplay_start", p - f * 6.2f + Vector3.up * 2.6f, p + f * 6f + Vector3.up * 1.2f, 62f);
            SetActive(false, hud);
            Shot(cam, dir, "01b_gameplay_start_nohud", p - f * 6.2f + Vector3.up * 2.6f, p + f * 6f + Vector3.up * 1.2f, 62f);

            // Character close-ups (HUD off).
            Shot(cam, dir, "02_rudolph_closeup", p + player.right * 2.6f + f * 2.4f + Vector3.up * 1.4f, p + Vector3.up * 0.8f, 45f);
            var santa = Object.FindFirstObjectByType<SantaChaser>();
            if (santa != null)
            {
                Vector3 s = santa.transform.position;
                Vector3 sf = santa.transform.forward;
                Shot(cam, dir, "03_santa_closeup", s + sf * 4.2f + santa.transform.right * 1.8f + Vector3.up * 2.2f, s + Vector3.up * 1.5f, 45f);
                Shot(cam, dir, "04_chase_side_view", (s + p) * 0.5f + Vector3.right * 9f + Vector3.up * 3.5f, (s + p) * 0.5f + Vector3.up * 1f, 62f);
            }

            // Section overviews.
            Shot(cam, dir, "05_village_overview", new Vector3(-26f, 22f, -18f), new Vector3(8f, 0f, 60f), 60f);

            var checkpoints = new List<Checkpoint>(Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            checkpoints.Sort((a, b) => new SerializedObject(a).FindProperty("order").intValue.CompareTo(new SerializedObject(b).FindProperty("order").intValue));
            int n = 6;
            foreach (var cp in checkpoints)
            {
                Transform t = cp.transform;
                Shot(cam, dir, (n++).ToString("00") + "_checkpoint_" + cp.name.Replace(' ', '_'),
                     t.position - t.forward * 9f + Vector3.up * 4.2f, t.position + t.forward * 18f + Vector3.up * 1f, 62f);
            }

            var finish = Object.FindFirstObjectByType<FinishZone>();
            if (finish != null)
            {
                Vector3 fz = finish.transform.position;
                Shot(cam, dir, (n++).ToString("00") + "_finish_refuge", fz + new Vector3(-14f, 6f, -26f), fz + new Vector3(0f, -1f, 4f), 60f);
            }
            // New parkour elements and the toy factory.
            Shot(cam, dir, (n++).ToString("00") + "_village_banner_crates", new Vector3(-9f, 4.5f, 66f), new Vector3(2f, 1f, 84f), 60f);
            Shot(cam, dir, (n++).ToString("00") + "_factory_overview", new Vector3(132f, 30f, 418f), new Vector3(108f, 10f, 490f), 60f);
            Shot(cam, dir, (n++).ToString("00") + "_factory_conveyor_pipes", new Vector3(110f, 15.5f, 427f), new Vector3(110f, 11f, 465f), 62f);
            Shot(cam, dir, (n++).ToString("00") + "_factory_hammers", new Vector3(114f, 15.5f, 500f), new Vector3(110f, 12.5f, 522f), 62f);
            Shot(cam, dir, (n++).ToString("00") + "_aerial_whole_level", new Vector3(-90f, 170f, 90f), new Vector3(70f, 0f, 230f), 60f);

            // UI screens over the start view.
            SetActive(true, hud);
            Vector3 camPos = p - f * 6.2f + Vector3.up * 2.6f, look = p + f * 6f + Vector3.up * 1.2f;
            SetText(so, "messageText", "Checkpoint reached: Frozen Pond");
            if (message != null) message.GetComponent<CanvasGroup>().alpha = 1f;
            Shot(cam, dir, "20_ui_hud_message", camPos, look, 62f);
            if (message != null) message.GetComponent<CanvasGroup>().alpha = 0f;
            SetActive(true, pause);
            Shot(cam, dir, "21_ui_pause", camPos, look, 62f);
            SetActive(false, pause);
            SetActive(true, settings);
            Shot(cam, dir, "22_ui_settings_ingame", camPos, look, 62f);
            SetActive(false, settings);
            // Sample values (the same format UIManager.ShowResults produces) so the layout can be reviewed.
            SetText(so, "resultSubtitleText", "Rudolph made it to the Reindeer Refuge. Santa will have to find another nose!");
            SetText(so, "resultStatsText", "Time: 5:42.3\nBells: 37 / 44   (3,700 pts)\nTime bonus: +0\n\n<size=44><b>SCORE: 3,700</b></size>  <color=#FFD84A>NEW BEST!</color>\n<size=24>Best score: 3,700    Best time: 5:42.3</size>");
            SetActive(false, Ref(so, "continueButton"));
            SetActive(true, result);
            Shot(cam, dir, "23_ui_results", camPos, look, 62f);
            SetActive(false, result);
        }

        // ------------------------------------------------------------------ Menu scene

        private static void CaptureMenuScene(string dir)
        {
            EditorSceneManager.OpenScene(RudolphGameBuilder.MainMenuScenePath, OpenSceneMode.Single);
            PrepareScene();
            Camera cam = FindCamera("Main Camera");

            var menu = Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
            var so = new SerializedObject(menu);
            GameObject main = Ref(so, "mainPanel");
            GameObject settings = Ref(so, "settingsPanel");
            GameObject howTo = Ref(so, "howToPlayPanel");
            GameObject exit = Ref(so, "exitConfirmPanel");

            // Place the menu characters part-way round their loop so they are in view.
            var loop = Object.FindFirstObjectByType<RudolphGame.MenuChaseLoop>();
            if (loop != null)
            {
                var method = typeof(RudolphGame.MenuChaseLoop).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (method != null) { try { method.Invoke(loop, null); } catch { /* edit-mode only preview */ } }
            }

            Vector3 pos = cam.transform.position;
            Vector3 fwd = cam.transform.forward;
            WarmUp(cam);
            SetActive(false, settings, howTo, exit);
            SetActive(true, main);
            Shot(cam, dir, "30_menu_main", pos, pos + fwd * 10f, cam.fieldOfView);
            SetActive(false, main);
            SetActive(true, settings);
            Shot(cam, dir, "31_menu_settings", pos, pos + fwd * 10f, cam.fieldOfView);
            SetActive(false, settings);
            SetActive(true, howTo);
            Shot(cam, dir, "32_menu_how_to_play", pos, pos + fwd * 10f, cam.fieldOfView);
            SetActive(false, howTo);
            SetActive(true, main, exit);
            Shot(cam, dir, "33_menu_exit_confirm", pos, pos + fwd * 10f, cam.fieldOfView);
        }

        // ------------------------------------------------------------------ Helpers

        private static void PrepareScene()
        {
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (ps.main.loop) ps.Simulate(6f, true, true);
        }

        private static Camera uiCamera;
        private const int CaptureUILayer = 31; // unused layer, capture-only (scenes are not saved)

        private static Camera FindCamera(string name)
        {
            var go = GameObject.Find(name);
            var cam = go != null ? go.GetComponent<Camera>() : Camera.main;
            cam.cullingMask &= ~(1 << CaptureUILayer); // overlay UI is drawn by the separate UI pass below

            // Overlay UI is drawn after post-processing at runtime, so capture it with its own
            // camera (no post) into a transparent target and composite it over the graded frame.
            var uiGo = new GameObject("CaptureUICamera", typeof(Camera));
            uiCamera = uiGo.GetComponent<Camera>();
            uiCamera.CopyFrom(cam);
            uiCamera.cullingMask = 1 << CaptureUILayer;
            uiCamera.clearFlags = CameraClearFlags.SolidColor;
            uiCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            uiCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            uiCamera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None;

            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = uiCamera;
                canvas.planeDistance = uiCamera.nearClipPlane + 0.05f;
                foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CaptureUILayer;
            }
            return cam;
        }

        /// <summary>Compiles all shader variants up front so the first capture is not drawn with placeholder shaders.</summary>
        private static void WarmUp(Camera cam)
        {
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            Object.DestroyImmediate(RenderToTexture(cam, 4));
            if (uiCamera != null) Object.DestroyImmediate(RenderToTexture(uiCamera, 1));
            ShaderUtil.allowAsyncCompilation = async;
        }

        private static GameObject Ref(SerializedObject so, string field)
        {
            var prop = so.FindProperty(field);
            if (prop == null || prop.objectReferenceValue == null) return null;
            var obj = prop.objectReferenceValue;
            if (obj is GameObject go) return go;
            if (obj is Component c) return c.gameObject;
            return null;
        }

        private static void SetText(SerializedObject so, string field, string value)
        {
            GameObject go = Ref(so, field);
            var text = go != null ? go.GetComponent<UnityEngine.UI.Text>() : null;
            if (text != null) text.text = value;
        }

        private static void SetActive(bool active, params GameObject[] objects)
        {
            foreach (var go in objects) if (go != null) go.SetActive(active);
        }

        private static void Shot(Camera cam, string dir, string name, Vector3 position, Vector3 lookAt, float fov)
        {
            cam.transform.position = position;
            cam.transform.rotation = Quaternion.LookRotation(lookAt - position, Vector3.up);
            cam.fieldOfView = fov;

            Texture2D world = RenderToTexture(cam, 4);
            Texture2D ui = uiCamera != null ? RenderToTexture(uiCamera, 1) : null;
            if (ui != null)
            {
                Color32[] w = world.GetPixels32();
                Color32[] u = ui.GetPixels32();
                for (int i = 0; i < w.Length; i++)
                {
                    float a = u[i].a / 255f;
                    if (a <= 0f) continue;
                    w[i] = Color32.Lerp(w[i], new Color32(u[i].r, u[i].g, u[i].b, 255), a);
                }
                world.SetPixels32(w);
                world.Apply();
                Object.DestroyImmediate(ui);
            }
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), world.EncodeToPNG());
            Object.DestroyImmediate(world);
        }

        private static Texture2D RenderToTexture(Camera cam, int msaa)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = msaa;
            RenderTexture previousTarget = cam.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            try
            {
                cam.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
            }
            finally
            {
                cam.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            return tex;
        }
    }
}
