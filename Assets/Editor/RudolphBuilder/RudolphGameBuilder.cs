using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RudolphGame.EditorTools
{
    /// <summary>
    /// One-click project generator for "Rudolph the Red-Nosed (Game) Render".
    /// Creates textures, materials, low-poly meshes, prefabs, the MainMenu and RudolphEscape scenes
    /// (level geometry, gameplay objects, UI) and the Windows build configuration.
    /// Safe to run again: generated assets are updated in place and scenes are regenerated.
    ///
    /// Menu: Rudolph > Build Game (Generate Assets + Scenes)
    /// Batch: Unity.exe -batchmode -projectPath &lt;path&gt; -executeMethod RudolphGame.EditorTools.RudolphGameBuilder.BuildAllBatch -quit
    /// </summary>
    public static partial class RudolphGameBuilder
    {
        public const string ScenesFolder = "Assets/Scenes";
        public const string MaterialsFolder = "Assets/Materials";
        public const string TexturesFolder = "Assets/Textures";
        public const string MeshesFolder = "Assets/Models/Generated";
        public const string PrefabsFolder = "Assets/Prefabs";
        public const string SettingsFolder = "Assets/Settings";
        public const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        public const string GameScenePath = "Assets/Scenes/RudolphEscape.unity";
        public const string WindowsBuildPath = "Builds/Windows/RudolphTheRedNosed.exe";

        public const int PlayerLayer = 8;
        public const int DecorLayer = 9;

        [MenuItem("Rudolph/Build Game (Generate Assets + Scenes)", priority = 0)]
        public static void BuildGameMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                BuildAll();
                EditorSceneManager.OpenScene(MainMenuScenePath);
                EditorUtility.DisplayDialog("Rudolph the Red-Nosed (Game) Render",
                    "Generation complete.\n\nOpen Assets/Scenes/MainMenu.unity and press Play.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Rudolph builder failed", exception.Message + "\n\nSee the Console for details.", "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Rudolph/Build Windows Player", priority = 20)]
        public static void BuildWindowsMenu()
        {
            BuildReport report = BuildWindowsPlayer();
            EditorUtility.DisplayDialog("Windows build",
                report.summary.result == BuildResult.Succeeded
                    ? "Build succeeded:\n" + Path.GetFullPath(WindowsBuildPath)
                    : "Build failed: " + report.summary.result + "\nSee the Console for details.", "OK");
        }

        /// <summary>Entry point for -executeMethod (generation only).</summary>
        public static void BuildAllBatch()
        {
            try
            {
                BuildAll();
                Debug.Log("[RudolphBuilder] Generation finished successfully.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[RudolphBuilder] Generation FAILED: " + exception);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Entry point for -executeMethod (Windows build only; run after generation).</summary>
        public static void BuildWindowsBatch()
        {
            BuildReport report = BuildWindowsPlayer();
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        public static void BuildAll()
        {
            Progress("Preparing folders and layers", 0.02f);
            EnsureFolders();
            EnsureLayers();

            // Work in a throwaway scene while generating prefabs.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Progress("Textures", 0.05f);
            CreateTextures();
            Progress("Materials", 0.1f);
            CreateMaterials();
            Progress("Meshes", 0.15f);
            CreateMeshes();
            Progress("Post-processing profile", 0.18f);
            CreateVolumeProfile();
            Progress("Prefabs", 0.25f);
            CreatePrefabs();
            Progress("Game scene", 0.45f);
            BuildGameScene();
            Progress("Main menu scene", 0.8f);
            BuildMainMenuScene();
            Progress("Build settings", 0.92f);
            ConfigureBuildSettings();
            ConfigurePlayerSettings();
            RemoveTemplateLeftovers();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.ClearProgressBar();
        }

        private static void Progress(string step, float value)
        {
            Debug.Log("[RudolphBuilder] " + step);
            if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("Building Rudolph the Red-Nosed (Game) Render", step, value);
        }

        // ------------------------------------------------------------------ project setup

        private static void EnsureFolders()
        {
            string[] folders =
            {
                ScenesFolder, MaterialsFolder, TexturesFolder, "Assets/Models", MeshesFolder, PrefabsFolder,
                PrefabsFolder + "/Characters", PrefabsFolder + "/Environment", PrefabsFolder + "/Obstacles",
                PrefabsFolder + "/Collectibles", PrefabsFolder + "/Effects", "Assets/Documentation"
            };
            foreach (string folder in folders) EnsureFolder(folder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void EnsureLayers()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) throw new Exception("TagManager.asset not found.");
            var tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            SetLayer(layers, PlayerLayer, "Player");
            SetLayer(layers, DecorLayer, "Decor");
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            SerializedProperty element = layers.GetArrayElementAtIndex(index);
            if (!string.IsNullOrEmpty(element.stringValue) && element.stringValue != name)
                Debug.LogWarning($"[RudolphBuilder] Layer {index} was '{element.stringValue}', renaming to '{name}'.");
            element.stringValue = name;
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.productName = "Rudolph the Red-Nosed (Game) Render";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = false;
        }

        /// <summary>Removes the URP template sample content that the game does not use.</summary>
        private static void RemoveTemplateLeftovers()
        {
            string[] leftovers = { "Assets/Scenes/SampleScene.unity", "Assets/TutorialInfo", "Assets/Readme.asset" };
            foreach (string path in leftovers)
            {
                // File check (not LoadAssetAtPath): Readme.asset no longer loads once TutorialInfo's script is gone.
                if (!System.IO.File.Exists(path) && !AssetDatabase.IsValidFolder(path)) continue;
                if (AssetDatabase.DeleteAsset(path)) Debug.Log("[RudolphBuilder] Removed template leftover: " + path);
            }
        }

        public static BuildReport BuildWindowsPlayer()
        {
            string directory = Path.GetDirectoryName(WindowsBuildPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainMenuScenePath, GameScenePath },
                locationPathName = WindowsBuildPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[RudolphBuilder] Windows build: {report.summary.result}, {report.summary.totalErrors} errors, " +
                      $"{report.summary.totalSize / (1024 * 1024)} MB -> {Path.GetFullPath(WindowsBuildPath)}");
            return report;
        }

        // ------------------------------------------------------------------ serialized field wiring

        /// <summary>
        /// Assigns serialized fields by name (works for private [SerializeField] fields).
        /// Throws if a field does not exist, so mismatches between builder and scripts are caught immediately.
        /// </summary>
        public static void Wire(Object target, params (string field, object value)[] values)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            var serialized = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property == null)
                    throw new Exception($"Serialized field '{field}' not found on {target.GetType().Name}.");
                Assign(property, value, target);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(SerializedProperty property, object value, Object owner)
        {
            switch (value)
            {
                case null:
                    property.objectReferenceValue = null;
                    break;
                case Object[] array:
                    property.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++)
                        property.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                    break;
                case Object reference:
                    property.objectReferenceValue = reference;
                    break;
                case Enum enumValue:
                    property.enumValueIndex = Convert.ToInt32(enumValue);
                    break;
                case LayerMask mask:
                    property.intValue = mask.value;
                    break;
                case bool boolean:
                    property.boolValue = boolean;
                    break;
                case int integer:
                    if (property.propertyType == SerializedPropertyType.Float) property.floatValue = integer;
                    else property.intValue = integer;
                    break;
                case float number:
                    property.floatValue = number;
                    break;
                case string text:
                    property.stringValue = text;
                    break;
                case Color color:
                    property.colorValue = color;
                    break;
                case Vector3 vector:
                    property.vector3Value = vector;
                    break;
                case Vector2Int vector2Int:
                    property.vector2IntValue = vector2Int;
                    break;
                default:
                    throw new Exception($"Unsupported value type {value.GetType().Name} for {owner.GetType().Name}.{property.name}");
            }
        }

        // ------------------------------------------------------------------ generic object helpers

        public static GameObject Empty(string name, Transform parent, Vector3 localPosition = default)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        /// <summary>Creates a primitive. Its collider is removed unless <paramref name="keepCollider"/> is true.</summary>
        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, Vector3 euler = default, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition,
            Vector3 localScale, Vector3 euler = default)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = localScale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        public static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }

        public static GameObject SavePrefab(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path, out bool success);
            Object.DestroyImmediate(go);
            if (!success || prefab == null) throw new Exception("Failed to save prefab " + path);
            return prefab;
        }

        public static GameObject Instantiate(GameObject prefab, Transform parent, Vector3 position, float yaw = 0f, float scale = 1f)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale = Vector3.one * scale;
            return instance;
        }
    }
}
