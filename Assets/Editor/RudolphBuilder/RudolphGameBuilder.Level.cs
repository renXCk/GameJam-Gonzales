using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RudolphGame.EditorTools
{
    /// <summary>
    /// The handcrafted escape route (RudolphEscape scene):
    ///   A. Candy Cane Village (start, Santa's workshop) - fences, presents, deep snow, plaza   (+Z)
    ///   B. Frozen Pond and Icy River - slippery ice with deadly holes, bridge / ice floes      (+X)
    ///   C. Whispering Pines - logs, falling snow, ravine jumps, fallen-tree beam, ledges      (+Z)
    ///   D. Mountain Pass - icy pillars over a chasm, cliff ledge, watchtower                  (+Z)
    ///   E. Elf Toy Factory Rooftops - conveyor, steam pipes and vents, hammers, chimney hops     (+Z)
    ///   then the candy-cane bridge and the Reindeer Refuge (finish), built with the mountain pass.
    /// Parkour vocabulary: jump, sprint-jump gaps (6+ m), slide-under banners/logs/pipes (0.95 m clearance),
    /// mantle walls (up to ~2.4 m above the jump), ice, deep snow, conveyors and timed hazards.
    /// </summary>
    public static partial class RudolphGameBuilder
    {
        private static Transform envRoot, gameplayRoot, bellsRoot, hintsRoot, hazardsRoot, killRoot, checkpointsRoot;
        private static System.Random rng;
        private static readonly List<Checkpoint> checkpoints = new List<Checkpoint>();
        private static readonly List<ParticleSystem> finishEffects = new List<ParticleSystem>();
        private static int bellCount;

        /// <summary>How far the candy-cane bridge and the Reindeer Refuge were moved north to make room for section E.</summary>
        public const float FinalOffsetZ = 180f;
        /// <summary>World position of the finish trigger (used by tests and screenshots).</summary>
        public static readonly Vector3 FinishPosition = new Vector3(110f, 11.4f, 458f + FinalOffsetZ);

        private static void BuildGameScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rng = new System.Random(2512);
            checkpoints.Clear();
            finishEffects.Clear();
            bellCount = 0;

            ApplyRenderSettings(true);

            // --- managers
            Transform managers = Empty("--- Managers ---", null).transform;
            var gameManager = Empty("GameManager", managers).AddComponent<GameManager>();
            var scoreManager = Empty("ScoreManager", managers).AddComponent<ScoreManager>();
            var levelManager = Empty("LevelManager", managers).AddComponent<LevelManager>();

            CreateLighting();

            envRoot = Empty("--- Environment ---", null).transform;
            gameplayRoot = Empty("--- Gameplay ---", null).transform;
            bellsRoot = Empty("Collectibles", gameplayRoot).transform;
            hintsRoot = Empty("Hints", gameplayRoot).transform;
            hazardsRoot = Empty("Hazards", gameplayRoot).transform;
            killRoot = Empty("KillZones", gameplayRoot).transform;
            checkpointsRoot = Empty("Checkpoints", gameplayRoot).transform;
            Transform spawns = Empty("SpawnPoints", gameplayRoot).transform;

            BuildVillage(Section("A_CandyCaneVillage"));
            BuildFrozenRiver(Section("B_FrozenPondAndRiver"));
            BuildForest(Section("C_WhisperingPines"));
            BuildMountainPass(Section("D_MountainPass_ReindeerRefuge"));
            BuildToyFactory(Section("E_ToyFactoryRooftops"));
            BuildBackdrop(Section("Backdrop"));

            // Global safety net far below the level.
            KillVolume("GlobalFallZone", new Vector3(100f, -45f, 200f), new Vector3(700f, 20f, 1000f));

            Transform playerStart = Empty("PlayerStart", spawns, new Vector3(0f, 0.1f, -8f)).transform;
            Transform santaStart = Empty("SantaStart", spawns, new Vector3(0f, 0f, -23f)).transform;

            // --- characters
            Transform characters = Empty("--- Characters ---", null).transform;
            GameObject rudolph = Instantiate(rudolphPrefab, characters, playerStart.position);
            GameObject santa = Instantiate(santaPrefab, characters, santaStart.position);
            var rudolphController = rudolph.GetComponent<RudolphController>();
            var santaChaser = santa.GetComponent<SantaChaser>();

            // --- cameras
            Transform cameras = Empty("--- Cameras ---", null).transform;
            var mainCameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            mainCameraGo.tag = "MainCamera";
            mainCameraGo.transform.SetParent(cameras, false);
            mainCameraGo.transform.position = playerStart.position + new Vector3(0f, 3f, -6.5f);
            var mainCamera = mainCameraGo.GetComponent<Camera>();
            mainCamera.nearClipPlane = 0.1f;
            mainCamera.farClipPlane = 450f;
            mainCamera.fieldOfView = 62f;
            var mainData = mainCamera.GetUniversalAdditionalCameraData();
            mainData.renderPostProcessing = true;
            mainData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var thirdPerson = mainCameraGo.AddComponent<ThirdPersonCamera>();
            int cameraMask = ~((1 << PlayerLayer) | (1 << DecorLayer) | (1 << 2) | (1 << 5));
            Wire(thirdPerson, ("player", rudolphController), ("collisionMask", (LayerMask)cameraMask));

            var rearGo = new GameObject("SantaCam (Rear View)", typeof(Camera));
            rearGo.transform.SetParent(cameras, false);
            var rearCamera = rearGo.GetComponent<Camera>();
            rearCamera.fieldOfView = 48f;
            rearCamera.farClipPlane = 160f;
            rearCamera.depth = -2;
            var rearView = rearGo.AddComponent<RearViewCamera>();

            Wire(rudolphController, ("cameraRig", thirdPerson));
            var presentPool = new ThrownPresent[3];
            for (int i = 0; i < presentPool.Length; i++)
            {
                GameObject present = Instantiate(thrownPresentPrefab, hazardsRoot, new Vector3(0f, -100f, 0f));
                present.name = "ThrownPresent_" + (i + 1);
                presentPool[i] = present.GetComponent<ThrownPresent>();
            }
            GameObject hookGo = Instantiate(candyHookPrefab, hazardsRoot, new Vector3(0f, -100f, 0f));
            hookGo.name = "SantaCandyCaneHook";
            Wire(santaChaser, ("target", rudolphController), ("cameraRig", thirdPerson), ("presentPool", presentPool),
                ("hook", hookGo.GetComponent<CandyCaneHook>()));

            // --- effects
            Transform effects = Empty("--- Effects ---", null).transform;
            var snowfall = (GameObject)PrefabUtility.InstantiatePrefab(snowfallPrefab, effects);
            Wire(snowfall.GetComponent<FollowTargetXZ>(), ("target", mainCameraGo.transform), ("offset", new Vector3(0f, 14f, 10f)));
            var volume = new GameObject("Global Volume", typeof(Volume)).GetComponent<Volume>();
            volume.transform.SetParent(effects, false);
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // --- managers wiring
            Wire(scoreManager, ("collectiblesRoot", bellsRoot));
            Wire(levelManager, ("player", rudolphController), ("santa", santaChaser), ("playerStart", playerStart),
                ("santaStart", santaStart), ("startSantaSpeed", 7.2f));

            // --- UI
            BuildGameUI(rudolphController, santaChaser, rearView, out _);
            Wire(rearView, ("player", rudolph.transform), ("santa", santa.transform));

            MarkEnvironmentStatic(envRoot);
            Debug.Log($"[RudolphBuilder] Game scene: {bellCount} golden bells, {checkpoints.Count} checkpoints.");
            EditorSceneManager.SaveScene(scene, GameScenePath);
            _ = gameManager;
        }

        private static Transform Section(string name) => Empty(name, envRoot).transform;

        // ------------------------------------------------------------------ render settings & lighting

        private static void ApplyRenderSettings(bool gameplay)
        {
            RenderSettings.skybox = skyboxMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.64f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.31f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.84f, 0.8f, 0.82f);
            RenderSettings.fogStartDistance = gameplay ? 45f : 35f;
            RenderSettings.fogEndDistance = gameplay ? 300f : 160f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }

        private static void CreateLighting()
        {
            Transform lighting = Empty("--- Lighting ---", null).transform;
            var sunGo = new GameObject("Sun (Directional)", typeof(Light));
            sunGo.transform.SetParent(lighting, false);
            sunGo.transform.rotation = Quaternion.Euler(28f, -38f, 0f);
            var sun = sunGo.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.8f, 0.6f);
            sun.intensity = 1.9f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            RenderSettings.sun = sun;
        }

        // ------------------------------------------------------------------ building blocks

        private static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, bool collider = true, float yaw = 0f)
        {
            GameObject go = Prim(PrimitiveType.Cube, name, parent, center, size, material, new Vector3(0f, yaw, 0f), collider);
            return go;
        }

        /// <summary>Solid block from (topY - depth) to topY with a slightly larger snow/ice cap for a soft look.</summary>
        private static GameObject Ground(string name, Transform parent, float x0, float x1, float z0, float z1, float topY, float depth,
            string capMaterial = "Snow", string sideMaterial = "SnowBank", bool ice = false)
        {
            Vector3 center = new Vector3((x0 + x1) * 0.5f, topY - depth * 0.5f, (z0 + z1) * 0.5f);
            GameObject body = Box(name, parent, center, new Vector3(x1 - x0, depth, z1 - z0), Mat(sideMaterial));
            GameObject cap = Box("Cap", body.transform, Vector3.zero, Vector3.one, Mat(ice ? "Ice" : capMaterial), false);
            cap.transform.SetParent(parent, true);
            cap.transform.position = new Vector3(center.x, topY - 0.07f, center.z);
            cap.transform.localScale = new Vector3(x1 - x0 + 0.12f, 0.18f, z1 - z0 + 0.12f);
            cap.transform.SetParent(body.transform, true);
            if (ice) Wire(body.AddComponent<ParkourObstacle>(), ("type", ObstacleType.Ice));
            return body;
        }

        private static GameObject Pillar(string name, Transform parent, float x0, float x1, float z0, float z1, float topY, bool ice = false, float bottom = -22f)
        {
            return Ground(name, parent, x0, x1, z0, z1, topY, topY - bottom, "Snow", "Rock", ice);
        }

        private static GameObject Ramp(string name, Transform parent, Vector3 bottom, Vector3 top, float width, string material = "Snow")
        {
            Vector3 direction = top - bottom;
            Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            const float thickness = 1.2f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation((bottom + top) * 0.5f - rotation * Vector3.up * (thickness * 0.5f), rotation);
            go.transform.localScale = new Vector3(width, thickness, direction.magnitude + 0.4f);
            go.GetComponent<Renderer>().sharedMaterial = Mat(material);
            return go;
        }

        /// <summary>Snowbank boundary wall between two XZ points with lumpy snow on top.</summary>
        private static void Wall(Transform parent, Vector2 a, Vector2 b, float baseY, float topY, float thickness = 2f)
        {
            Vector3 pa = new Vector3(a.x, 0f, a.y), pb = new Vector3(b.x, 0f, b.y);
            Vector3 dir = pb - pa;
            float length = dir.magnitude + thickness;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Vector3 mid = (pa + pb) * 0.5f;
            // Boundary: Rudolph may not mantle onto it (that would let him leave the route).
            Transform container = Empty("SnowbankWall", parent).transform;
            container.gameObject.AddComponent<NoMantle>();
            GameObject wall = Box("Snowbank", container, new Vector3(mid.x, (baseY + topY) * 0.5f, mid.z), new Vector3(thickness, topY - baseY, length), Mat("SnowBank"), true, yaw);
            int lumps = Mathf.Max(1, Mathf.RoundToInt(length / 3.2f));
            for (int i = 0; i < lumps; i++)
            {
                float t = (i + 0.5f) / lumps;
                Vector3 p = Vector3.Lerp(pa - dir.normalized * thickness * 0.5f, pb + dir.normalized * thickness * 0.5f, t);
                float s = 2.6f + (float)rng.NextDouble() * 1.2f;
                Prim(PrimitiveType.Sphere, "Lump", wall.transform.parent, new Vector3(p.x, topY - 0.1f, p.z),
                    new Vector3(thickness * 1.5f, 1.1f + (float)rng.NextDouble() * 0.6f, s), Mat("Snow"), new Vector3(0f, yaw, 0f));
            }
        }

        private static GameObject Fence(Transform parent, Vector3 a, Vector3 b, float height = 0.85f)
        {
            var fence = Empty("Fence", parent);
            Vector3 dir = b - a;
            float length = dir.magnitude;
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            fence.transform.SetPositionAndRotation((a + b) * 0.5f, rot);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.8f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float z = -length * 0.5f + length * i / (posts - 1);
                Prim(PrimitiveType.Cube, "Post", fence.transform, new Vector3(0f, height * 0.5f, z), new Vector3(0.16f, height, 0.16f), Mat("Wood"));
                Prim(PrimitiveType.Sphere, "PostSnow", fence.transform, new Vector3(0f, height + 0.03f, z), new Vector3(0.22f, 0.1f, 0.22f), Mat("Snow"));
            }
            Prim(PrimitiveType.Cube, "RailTop", fence.transform, new Vector3(0f, height * 0.8f, 0f), new Vector3(0.08f, 0.12f, length), Mat("CandyRed"));
            Prim(PrimitiveType.Cube, "RailLow", fence.transform, new Vector3(0f, height * 0.38f, 0f), new Vector3(0.08f, 0.12f, length), Mat("Wood"));
            var collider = fence.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, height * 0.5f, 0f);
            collider.size = new Vector3(0.3f, height, length);
            return fence;
        }

        private static GameObject Log(Transform parent, Vector3 a, Vector3 b, float radius = 0.45f)
        {
            Vector3 dir = b - a;
            var log = Empty("Log", parent);
            log.transform.SetPositionAndRotation((a + b) * 0.5f + Vector3.up * radius, Quaternion.LookRotation(dir.normalized, Vector3.up));
            Prim(PrimitiveType.Cylinder, "Bark", log.transform, Vector3.zero, new Vector3(radius * 2f, dir.magnitude * 0.5f, radius * 2f), Mat("DarkWood"), new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Cylinder, "SnowTop", log.transform, new Vector3(0f, radius * 0.55f, 0f), new Vector3(radius * 1.4f, dir.magnitude * 0.49f, radius * 0.7f), Mat("Snow"), new Vector3(90f, 0f, 0f));
            var collider = log.AddComponent<CapsuleCollider>();
            collider.direction = 2;
            collider.radius = radius;
            collider.height = dir.magnitude + radius * 2f;
            return log;
        }

        private static void IcePatch(Transform parent, float x0, float x1, float z0, float z1, float topY)
        {
            GameObject ice = Box("IcePatch", parent, new Vector3((x0 + x1) * 0.5f, topY + 0.02f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), Mat("Ice"));
            Wire(ice.AddComponent<ParkourObstacle>(), ("type", ObstacleType.Ice));
        }

        private static void DeepSnow(Transform parent, float x0, float x1, float z0, float z1, float topY, float multiplier, string hint)
        {
            var zone = Empty("DeepSnow", parent, new Vector3((x0 + x1) * 0.5f, topY + 1f, (z0 + z1) * 0.5f));
            var trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(x1 - x0, 2f, z1 - z0);
            Wire(zone.AddComponent<ParkourObstacle>(), ("type", ObstacleType.DeepSnow), ("speedMultiplier", multiplier), ("hintMessage", hint));
            int mounds = Mathf.Max(3, Mathf.RoundToInt((x1 - x0) * (z1 - z0) / 7f));
            for (int i = 0; i < mounds; i++)
            {
                float x = Mathf.Lerp(x0 + 0.8f, x1 - 0.8f, (float)rng.NextDouble());
                float z = Mathf.Lerp(z0 + 0.8f, z1 - 0.8f, (float)rng.NextDouble());
                float s = 1.4f + (float)rng.NextDouble() * 1.4f;
                Prim(PrimitiveType.Sphere, "Drift", zone.transform, zone.transform.InverseTransformPoint(new Vector3(x, topY, z)),
                    new Vector3(s, 0.55f + (float)rng.NextDouble() * 0.3f, s * 1.2f), Mat("DeepSnow"), new Vector3(0f, (float)rng.NextDouble() * 180f, 0f));
            }
        }

        private static void WaterSurface(Transform parent, float x0, float x1, float z0, float z1, float y)
        {
            Box("FreezingWater", parent, new Vector3((x0 + x1) * 0.5f, y - 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 1f, z1 - z0), Mat("Water"), false);
        }

        private static void KillVolume(string name, Vector3 center, Vector3 size)
        {
            var go = Empty(name, killRoot, center);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            go.AddComponent<KillZone>();
        }

        private static void Bell(float x, float groundY, float z, float lift = 1.0f)
        {
            GameObject bell = Instantiate(bellPrefab, bellsRoot, new Vector3(x, groundY + lift, z));
            bell.name = "GoldenBell_" + (++bellCount).ToString("00");
        }

        private static void Hint(string message, Vector3 center, Vector3 size, float duration = 4f)
        {
            var go = Empty("Hint", hintsRoot, center);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            Wire(go.AddComponent<HintZone>(), ("message", message), ("duration", duration));
        }

        private static void Hazard(Vector3 position, float yaw, float offset)
        {
            GameObject hazard = Instantiate(snowHazardPrefab, hazardsRoot, position, yaw);
            Wire(hazard.GetComponent<FallingSnowHazard>(), ("timeOffset", offset));
        }

        private static GameObject Tree(Transform parent, float x, float y, float z, float scaleMin = 0.9f, float scaleMax = 1.4f)
        {
            float s = Mathf.Lerp(scaleMin, scaleMax, (float)rng.NextDouble());
            return Instantiate(pineTreePrefab, parent, new Vector3(x, y, z), (float)rng.NextDouble() * 360f, s);
        }

        private static void TreeRow(Transform parent, Vector3 a, Vector3 b, float spacing, float jitter, float scaleMin = 0.9f, float scaleMax = 1.5f)
        {
            float length = Vector3.Distance(a, b);
            int count = Mathf.Max(1, Mathf.RoundToInt(length / spacing));
            for (int i = 0; i <= count; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)count);
                p.x += ((float)rng.NextDouble() - 0.5f) * jitter * 2f;
                p.z += ((float)rng.NextDouble() - 0.5f) * jitter * 2f;
                Tree(parent, p.x, p.y, p.z, scaleMin, scaleMax);
            }
        }

        private static void Garland(Transform parent, Vector3 a, Vector3 b, int bulbs, float sag)
        {
            var garland = Empty("Garland", parent);
            for (int i = 0; i < bulbs; i++)
            {
                float t = i / (float)(bulbs - 1);
                Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;
                Prim(PrimitiveType.Sphere, "Bulb", garland.transform, p, Vector3.one * 0.24f, Mat(BulbMaterials[i % 4]));
                if (i == 0) continue;
                // Thin wire between this bulb and the previous one.
                float tp = (i - 1) / (float)(bulbs - 1);
                Vector3 prev = Vector3.Lerp(a, b, tp) + Vector3.down * Mathf.Sin(tp * Mathf.PI) * sag;
                Vector3 mid = (prev + p) * 0.5f + Vector3.up * 0.1f;
                Vector3 dir = p - prev;
                var wire = Prim(PrimitiveType.Cube, "Wire", garland.transform, mid, new Vector3(0.035f, 0.035f, dir.magnitude), Mat("Black"));
                wire.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
            garland.AddComponent<TwinkleLights>();
        }

        private static void CandyPosts(Transform parent, float x, float y, float z0, float z1, float spacing)
        {
            for (float z = z0; z <= z1 + 0.01f; z += spacing)
                Instantiate(candyCanePrefab, parent, new Vector3(x, y, z), x < 110f ? 0f : 180f);
        }

        /// <summary>
        /// A hanging banner between two ground points: bottom 0.95 m, top 2.4 m. Too low to run under, too high to jump over,
        /// and marked <see cref="NoMantle"/> - the only way through is a slide. Text faces travellers heading along <paramref name="facingYaw"/>.
        /// </summary>
        private static void SlideBanner(Transform parent, Vector3 a, Vector3 b, float facingYaw, string text)
        {
            const float bottom = 0.95f, top = 2.4f;
            Vector3 dir = b - a;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Vector3 mid = (a + b) * 0.5f;
            GameObject board = Box("SlideBanner", parent, mid + Vector3.up * ((bottom + top) * 0.5f), new Vector3(0.35f, top - bottom, dir.magnitude), Mat("Banner"), true, yaw);
            board.AddComponent<NoMantle>();
            Box("BannerTrimLow", parent, mid + Vector3.up * (bottom + 0.07f), new Vector3(0.42f, 0.14f, dir.magnitude), Mat("Gold"), false, yaw);
            Box("BannerTrimHigh", parent, mid + Vector3.up * (top - 0.07f), new Vector3(0.42f, 0.14f, dir.magnitude), Mat("Gold"), false, yaw);
            Garland(parent, a + Vector3.up * (bottom - 0.05f), b + Vector3.up * (bottom - 0.05f), Mathf.Max(6, Mathf.RoundToInt(dir.magnitude / 1.1f)), 0f);
            Vector3 facing = Quaternion.Euler(0f, facingYaw, 0f) * Vector3.forward;
            float width = Mathf.Min(12f, dir.magnitude * 0.8f);
            Sign(parent, text, mid + Vector3.up * ((bottom + top) * 0.5f) - facing * 0.2f, facingYaw, new Vector2(width, 1.15f), 80);
            Sign(parent, text, mid + Vector3.up * ((bottom + top) * 0.5f) + facing * 0.2f, facingYaw + 180f, new Vector2(width, 1.15f), 80);
        }

        /// <summary>Giant fallen log propped up on stumps: bottom 0.95 m above the ground, so it can only be slid under.</summary>
        private static void RaisedLog(Transform parent, Vector3 a, Vector3 b)
        {
            const float radius = 0.65f;
            GameObject log = Log(parent, a + Vector3.up * 0.95f, b + Vector3.up * 0.95f, radius);
            log.name = "RaisedLog";
            log.AddComponent<NoMantle>();
            Vector3 dir = (b - a).normalized;
            foreach (Vector3 end in new[] { a + dir * 0.5f, b - dir * 0.5f })
                Prim(PrimitiveType.Cylinder, "Stump", parent, end + Vector3.up * 0.8f, new Vector3(0.9f, 0.8f, 0.9f), Mat("DarkWood"), default, true);
        }

        /// <summary>Wall of stacked wooden crates to mantle over (jump at it and Rudolph climbs up).</summary>
        private static void CrateWall(Transform parent, float x0, float x1, float z, float height, float depth = 1.6f)
        {
            var wall = Empty("CrateWall", parent);
            float width = x1 - x0;
            Box("Crates", wall.transform, new Vector3((x0 + x1) * 0.5f, height * 0.5f, z), new Vector3(width, height, depth), Mat("Wood"));
            Box("CratesSnow", wall.transform, new Vector3((x0 + x1) * 0.5f, height + 0.04f, z), new Vector3(width - 0.1f, 0.08f, depth - 0.1f), Mat("Snow"), false);
            int columns = Mathf.Max(1, Mathf.RoundToInt(width / 1.6f));
            for (int side = -1; side <= 1; side += 2)
            {
                float faceZ = z + side * (depth * 0.5f + 0.02f);
                for (int i = 0; i <= columns; i++)
                    Box("Seam", wall.transform, new Vector3(x0 + width * i / columns, height * 0.5f, faceZ), new Vector3(0.12f, height, 0.04f), Mat("DarkWood"), false);
                for (float y = 0.06f; y < height; y += height / 2f)
                    Box("Seam", wall.transform, new Vector3((x0 + x1) * 0.5f, y, faceZ), new Vector3(width, 0.12f, 0.04f), Mat("DarkWood"), false);
                Box("SeamTop", wall.transform, new Vector3((x0 + x1) * 0.5f, height - 0.06f, faceZ), new Vector3(width, 0.12f, 0.04f), Mat("DarkWood"), false);
            }
            GameObject[] presents = { presentRedPrefab, presentGreenPrefab, presentBluePrefab };
            for (int i = 0; i < 4; i++)
            {
                // Decoration only: no collider, so it never blocks a mantle onto the crates.
                GameObject present = Instantiate(presents[i % 3], wall.transform, new Vector3(Mathf.Lerp(x0 + 2f, x1 - 2f, i / 3f), height, z + depth * 0.25f), (float)rng.NextDouble() * 40f - 20f, 0.55f);
                foreach (Collider c in present.GetComponentsInChildren<Collider>()) c.enabled = false;
            }
        }

        /// <summary>Brick factory building from the abyss up to a snowy roof at <paramref name="topY"/>, with glowing windows.</summary>
        private static GameObject FactoryBlock(string name, Transform parent, float x0, float x1, float z0, float z1, float topY)
        {
            GameObject block = Ground(name, parent, x0, x1, z0, z1, topY, topY + 22f, "Snow", "FactoryBrick");
            Box("Cornice", block.transform, new Vector3((x0 + x1) * 0.5f, topY - 0.38f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 + 0.3f, 0.3f, z1 - z0 + 0.3f), Mat("FactoryTrim"), false);
            // Windows on the face toward the approaching player (-Z) and along both sides.
            foreach (float y in new[] { topY - 2.6f, topY - 6.2f })
            {
                for (float x = x0 + 2f; x <= x1 - 1.9f; x += 3.2f)
                    Box("Window", block.transform, new Vector3(x, y, z0 - 0.04f), new Vector3(1.3f, 1.7f, 0.06f), Mat("WindowGlow"), false);
                for (float z = z0 + 2.5f; z <= z1 - 2.4f; z += 4.5f)
                {
                    Box("Window", block.transform, new Vector3(x0 - 0.04f, y, z), new Vector3(0.06f, 1.7f, 1.3f), Mat("WindowGlow"), false);
                    Box("Window", block.transform, new Vector3(x1 + 0.04f, y, z), new Vector3(0.06f, 1.7f, 1.3f), Mat("WindowGlow"), false);
                }
            }
            return block;
        }

        /// <summary>Bundle of candy-striped steam pipes across a roof: bottom 0.95 m above it, slide under.</summary>
        private static void PipeBundle(Transform parent, float x0, float x1, float z, float roofY)
        {
            var bundle = Empty("SteamPipes", parent);
            bundle.AddComponent<NoMantle>();
            float length = x1 - x0;
            string[] mats = { "Metal", "CandyRed", "Gold" };
            for (int i = 0; i < 3; i++)
                Prim(PrimitiveType.Cylinder, "Pipe" + i, bundle.transform, new Vector3((x0 + x1) * 0.5f, roofY + 1.2f + i * 0.5f, z), new Vector3(0.5f, length * 0.5f, 0.5f),
                    Mat(mats[i]), new Vector3(0f, 0f, 90f));
            var collider = bundle.AddComponent<BoxCollider>();
            collider.center = new Vector3((x0 + x1) * 0.5f, roofY + 0.95f + 0.75f, z);
            collider.size = new Vector3(length, 1.5f, 0.5f);
            foreach (float x in new[] { x0 + 0.2f, x1 - 0.2f })
                Prim(PrimitiveType.Cylinder, "PipeStand", bundle.transform, new Vector3(x, roofY + 1.4f, z), new Vector3(0.3f, 1.4f, 0.3f), Mat("Metal"));
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Cylinder, "Valve", bundle.transform, new Vector3(Mathf.Lerp(x0 + 2f, x1 - 2f, i / 3f), roofY + 2.25f, z), new Vector3(0.35f, 0.06f, 0.35f), Mat("BulbRed"), new Vector3(90f, 0f, 0f));
        }

        private static Checkpoint CreateCheckpoint(int order, string displayName, Vector3 position, float yaw, float width, float santaBack, float santaSpeed)
        {
            var root = Empty($"Checkpoint_{order}_{displayName.Replace(' ', '_')}", checkpointsRoot);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 2.5f, 0f);
            trigger.size = new Vector3(width, 5f, 3f);

            var spawn = Empty("SpawnPoint", root.transform, new Vector3(0f, 0.1f, 0f));
            var santaSpawn = Empty("SantaSpawn", root.transform, new Vector3(0f, 0f, -santaBack));

            var flags = new List<Renderer>();
            float half = width * 0.5f - 0.8f;
            for (int side = -1; side <= 1; side += 2)
            {
                Prim(PrimitiveType.Cylinder, "Pole", root.transform, new Vector3(half * side, 2f, 0f), new Vector3(0.18f, 2f, 0.18f), Mat("CandyWhite"));
                GameObject flag = Prim(PrimitiveType.Cube, "Flag", root.transform, new Vector3(half * side - 0.55f * side, 3.5f, 0f), new Vector3(1.0f, 0.7f, 0.06f), Mat("FlagRed"));
                flags.Add(flag.GetComponent<Renderer>());
            }
            var lightGo = Empty("Beacon", root.transform, new Vector3(0f, 4.5f, 0f));
            var beacon = lightGo.AddComponent<Light>();
            beacon.type = LightType.Point;
            beacon.color = new Color(1f, 0.3f, 0.25f);
            beacon.range = 10f;
            beacon.intensity = 2f;
            Garland(root.transform, new Vector3(-half, 4f, 0f), new Vector3(half, 4f, 0f), Mathf.Max(6, Mathf.RoundToInt(width / 1.2f)), 0.6f);

            var effect = (GameObject)PrefabUtility.InstantiatePrefab(sparklePrefab, root.transform);
            effect.transform.localPosition = new Vector3(0f, 2f, 0f);
            var effectSystem = effect.GetComponent<ParticleSystem>();
            var main = effectSystem.main;
            main.playOnAwake = false;

            var checkpoint = root.AddComponent<Checkpoint>();
            Wire(checkpoint, ("order", order), ("displayName", displayName), ("spawnPoint", spawn.transform), ("santaSpawn", santaSpawn.transform),
                ("santaSpeed", santaSpeed), ("flagRenderers", flags.ToArray()), ("activeMaterial", Mat("FlagGreen")), ("beaconLight", beacon),
                ("activateEffect", effectSystem));
            checkpoints.Add(checkpoint);
            return checkpoint;
        }

        // ------------------------------------------------------------------ A. Candy Cane Village

        private static void BuildVillage(Transform s)
        {
            Ground("VillageGround", s, -14f, 14f, -38f, 132f, 0f, 6f);

            // Boundaries (exit opening on the right side between z 116 and 132)
            Wall(s, new Vector2(-15f, -38f), new Vector2(-15f, 132f), -1f, 3.2f);
            Wall(s, new Vector2(15f, -38f), new Vector2(15f, 116f), -1f, 3.2f);
            Wall(s, new Vector2(-15f, -39f), new Vector2(15f, -39f), -1f, 3.2f);
            Wall(s, new Vector2(-15f, 133f), new Vector2(15f, 133f), -1f, 3.2f);

            // Santa's Workshop (Santa bursts out of here)
            Transform workshop = Empty("SantasWorkshop", s).transform;
            Box("Walls", workshop, new Vector3(0f, 4f, -31f), new Vector3(20f, 8f, 10f), Mat("CabinRed"));
            MeshObject("Roof", workshop, GetMesh("Prism"), Mat("Roof"), new Vector3(0f, 7.95f, -31f), new Vector3(22f, 4.5f, 11.5f), Vector3.zero)
                .transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Box("Door", workshop, new Vector3(0f, 2.2f, -25.97f), new Vector3(4.2f, 4.4f, 0.1f), Mat("DarkWood"), false);
            Box("DoorTrim", workshop, new Vector3(0f, 4.5f, -25.95f), new Vector3(4.8f, 0.3f, 0.12f), Mat("Gold"), false);
            for (int i = -1; i <= 1; i += 2)
            {
                Box("Window", workshop, new Vector3(6f * i, 3.5f, -25.97f), new Vector3(2.4f, 2f, 0.1f), Mat("WindowGlow"), false);
                Box("UpperWindow", workshop, new Vector3(3f * i, 6.4f, -25.97f), new Vector3(1.4f, 1.2f, 0.1f), Mat("WindowGlow"), false);
            }
            Prim(PrimitiveType.Cylinder, "Wreath", workshop, new Vector3(0f, 6.3f, -25.9f), new Vector3(1.6f, 0.05f, 1.6f), Mat("Pine"), new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "WreathBow", workshop, new Vector3(0f, 5.6f, -25.8f), new Vector3(0.6f, 0.35f, 0.2f), Mat("BulbRed"));
            Garland(workshop, new Vector3(-10f, 7.8f, -25.6f), new Vector3(10f, 7.8f, -25.6f), 26, 0.5f);
            Sign(workshop, "SANTA'S WORKSHOP", new Vector3(0f, 9.6f, -25.6f), 0f, new Vector2(9f, 1.4f), 90);
            Instantiate(candyCanePrefab, workshop, new Vector3(-3f, 0f, -25f));
            Instantiate(candyCanePrefab, workshop, new Vector3(3f, 0f, -25f), 180f);

            // Cabins along the street
            Transform cabins = Empty("Cabins", s).transform;
            Instantiate(cabinRedPrefab, cabins, new Vector3(-10.5f, 0f, 6f), 90f);
            Instantiate(cabinBluePrefab, cabins, new Vector3(-10.5f, 0f, 62f), 90f);
            Instantiate(cabinGreenPrefab, cabins, new Vector3(-10.5f, 0f, 122f), 90f);
            Instantiate(cabinGreenPrefab, cabins, new Vector3(10.5f, 0f, 8f), -90f);
            Instantiate(cabinRedPrefab, cabins, new Vector3(10.5f, 0f, 40f), -90f);
            Instantiate(cabinBluePrefab, cabins, new Vector3(10.5f, 0f, 74f), -90f);

            // Fence 1 + jump hint
            Fence(s, new Vector3(-14f, 0f, 16f), new Vector3(14f, 0f, 16f), 0.8f);
            Hint("WASD / Arrow keys to run  -  Mouse to look around", new Vector3(0f, 1f, -3f), new Vector3(28f, 3f, 4f), 3.5f);
            Hint("Press SPACE to jump over the fence!", new Vector3(0f, 1f, 10f), new Vector3(28f, 3f, 4f), 3f);

            // Optional high route: present steps -> wooden walkway with bells and gaps
            Transform high = Empty("PresentWalkway", s).transform;
            Instantiate(presentRedPrefab, high, new Vector3(-11.5f, 0f, 21.5f), 10f, 1.0f);
            Instantiate(presentGreenPrefab, high, new Vector3(-11.5f, 0f, 24f), -5f, 2.0f);
            float[,] planks = { { 25f, 31f }, { 37f, 41.5f }, { 47.5f, 51f } }; // 6 m sprint-jump gaps
            for (int i = 0; i < 3; i++)
            {
                float z0 = planks[i, 0], z1 = planks[i, 1];
                Box("Walkway", high, new Vector3(-11.5f, 2.65f, (z0 + z1) * 0.5f), new Vector3(4f, 0.3f, z1 - z0), Mat("Wood"));
                Box("WalkwaySnow", high, new Vector3(-11.5f, 2.81f, (z0 + z1) * 0.5f), new Vector3(3.6f, 0.04f, z1 - z0 - 0.3f), Mat("Snow"), false);
                foreach (float z in new[] { z0 + 0.4f, z1 - 0.4f })
                {
                    Prim(PrimitiveType.Cylinder, "Support", high, new Vector3(-13.2f, 1.25f, z), new Vector3(0.25f, 1.25f, 0.25f), Mat("DarkWood"), default, true);
                    Prim(PrimitiveType.Cylinder, "Support", high, new Vector3(-9.8f, 1.25f, z), new Vector3(0.25f, 1.25f, 0.25f), Mat("DarkWood"), default, true);
                }
            }
            Bell(-11.5f, 2.8f, 28f);
            Bell(-11.5f, 3.6f, 34f);
            Bell(-11.5f, 2.8f, 39.25f);
            Bell(-11.5f, 3.6f, 44.5f);
            Bell(-11.5f, 2.8f, 49.25f);
            Hint("Climb the presents for bonus bells!  SPRINT to clear the gaps.", new Vector3(-10f, 1f, 19f), new Vector3(8f, 3f, 3f), 3f);

            // Street obstacles
            Log(s, new Vector3(-9f, 0f, 28f), new Vector3(14f, 0f, 28f));
            Hint("Hold LEFT SHIFT to sprint.  Don't run the stamina bar dry - you'll be exhausted!", new Vector3(0f, 1f, 32f), new Vector3(28f, 3f, 3f), 3.5f);
            Box("HayBale", s, new Vector3(2f, 0.5f, 35f), new Vector3(1.6f, 1f, 1.2f), Mat("Hay"));
            Box("HayBale", s, new Vector3(6.5f, 0.5f, 36f), new Vector3(1.6f, 1f, 1.2f), Mat("Hay"), true, 20f);
            Box("HayBale", s, new Vector3(-3f, 0.5f, 37.5f), new Vector3(1.6f, 1f, 1.2f), Mat("Hay"), true, -15f);
            Bell(2f, 1f, 35f);
            Hint("Santa Cam (top right) shows how close Santa is.  Hold Q or Right Mouse to look back.", new Vector3(0f, 1f, 44f), new Vector3(28f, 3f, 3f), 4.5f);

            // Fence 2 with a gate gap on the right (jump it, or detour through the gate)
            Fence(s, new Vector3(-14f, 0f, 52f), new Vector3(8.5f, 0f, 52f), 0.9f);
            Instantiate(candyCanePrefab, s, new Vector3(8.8f, 0f, 52f));
            Instantiate(candyCanePrefab, s, new Vector3(13.4f, 0f, 52f), 180f);

            // Deep snow (left) vs snowman slalom (right)
            DeepSnow(s, -7.8f, 0f, 56f, 74f, 0f, 0.55f, "Deep snow slows you down - and Santa doesn't care!");
            Instantiate(snowmanPrefab, s, new Vector3(3f, 0f, 60f), 200f);
            Instantiate(snowmanPrefab, s, new Vector3(7f, 0f, 65f), 160f);
            Instantiate(snowmanPrefab, s, new Vector3(2f, 0f, 69f), 190f);
            Bell(5f, 0f, 62.5f);
            Bell(-4f, 0f, 65f);

            // Slide banner, then a crate wall to climb
            Hint("Banner ahead!  Tap LEFT CTRL (or C) while running to SLIDE under it.", new Vector3(0f, 1f, 68f), new Vector3(28f, 3f, 3f), 3.5f);
            SlideBanner(s, new Vector3(-14f, 0f, 77.5f), new Vector3(14f, 0f, 77.5f), 0f, "MERRY CHRISTMAS!");
            Hint("Crates!  Jump at a ledge and Rudolph CLIMBS up.", new Vector3(0f, 1f, 80.5f), new Vector3(28f, 3f, 3f), 3f);
            CrateWall(s, -14f, 14f, 86f, 2.4f);

            // Town plaza with the big Christmas tree
            Instantiate(christmasTreePrefab, s, new Vector3(0f, 0f, 98f));
            for (int i = 0; i < 6; i++)
            {
                float a = (i + 0.5f) / 6f * Mathf.PI * 2f;
                Bell(Mathf.Cos(a) * 5.6f, 0f, 98f + Mathf.Sin(a) * 5.6f);
            }
            BuildMarketStall(s, new Vector3(-9.5f, 0f, 90f), 90f, "PresentRed");
            BuildMarketStall(s, new Vector3(9.5f, 0f, 104f), -90f, "PresentGreen");
            Instantiate(presentBluePrefab, s, new Vector3(-6f, 0f, 104f), 15f, 0.8f);
            Instantiate(presentRedPrefab, s, new Vector3(6.5f, 0f, 91f), -20f, 0.7f);

            // Present row before the exit: jump it or slip around on the right
            GameObject[] presents = { presentRedPrefab, presentGreenPrefab, presentBluePrefab };
            int presentIndex = 0;
            for (float x = -13f; x <= 5f; x += 1.5f)
                Instantiate(presents[presentIndex++ % 3], s, new Vector3(x, 0f, 113f), (float)rng.NextDouble() * 30f - 15f, 0.95f);
            Sign(s, "ESCAPE ROUTE  >>  FROZEN POND", new Vector3(5f, 4.2f, 131.9f), 0f, new Vector2(8.5f, 1.2f), 70);
            Hint("Turn right - SLIDE under the banner and out of the village!", new Vector3(0f, 1f, 118f), new Vector3(28f, 3f, 3f), 3f);
            SlideBanner(s, new Vector3(15f, 0f, 115.5f), new Vector3(15f, 0f, 133.5f), 90f, "HAPPY HOLIDAYS!");

            // Lamps and garlands
            Transform deco = Empty("StreetDecor", s).transform;
            foreach (float z in new[] { -2f, 22f, 47f, 70f, 88f, 108f, 126f })
            {
                Instantiate(lampPrefab, deco, new Vector3(-6.8f, 0f, z));
                Instantiate(lampPrefab, deco, new Vector3(6.8f, 0f, z + 4f));
            }
            foreach (float z in new[] { 6f, 26f, 58f, 86f, 112f })
                Garland(deco, new Vector3(-7f, 4.6f, z), new Vector3(7f, 4.6f, z), 18, 0.9f);
            Instantiate(snowmanPrefab, deco, new Vector3(-12.5f, 0f, -12f), 60f);
            Instantiate(snowmanPrefab, deco, new Vector3(12.5f, 0f, 90f), -120f);
            Instantiate(rockPrefab, deco, new Vector3(12.5f, 0f, -20f), 30f);
        }

        private static void BuildMarketStall(Transform parent, Vector3 position, float yaw, string accent)
        {
            var stall = Empty("MarketStall", parent);
            stall.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Prim(PrimitiveType.Cube, "Counter", stall.transform, new Vector3(0f, 0.55f, 0f), new Vector3(3.2f, 1.1f, 1.4f), Mat("Wood"), default, true);
            for (int i = -1; i <= 1; i += 2)
                Prim(PrimitiveType.Cylinder, "Post", stall.transform, new Vector3(1.5f * i, 1.4f, -0.6f), new Vector3(0.14f, 1.4f, 0.14f), Mat("DarkWood"));
            for (int i = 0; i < 6; i++)
                Prim(PrimitiveType.Cube, "Canopy", stall.transform, new Vector3(-1.5f + 0.6f * i + 0.3f, 2.85f, 0.1f), new Vector3(0.6f, 0.08f, 2.0f),
                    Mat(i % 2 == 0 ? accent : "CandyWhite"), new Vector3(-12f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "Goods", stall.transform, new Vector3(-0.8f, 1.25f, 0f), Vector3.one * 0.35f, Mat("Gold"));
            Prim(PrimitiveType.Sphere, "Goods2", stall.transform, new Vector3(0.6f, 1.25f, 0.1f), Vector3.one * 0.3f, Mat("BulbRed"));
        }

        // ------------------------------------------------------------------ B. Frozen Pond and Icy River

        private static void BuildFrozenRiver(Transform s)
        {
            Ground("PondGround", s, 14f, 62f, 108f, 140f, 0f, 6f);
            Wall(s, new Vector2(14f, 107f), new Vector2(62f, 107f), -1f, 3.2f);
            Wall(s, new Vector2(14f, 141f), new Vector2(62f, 141f), -1f, 3.2f);
            Wall(s, new Vector2(15f, 133f), new Vector2(15f, 141f), -1f, 3.2f);

            CreateCheckpoint(1, "Frozen Pond", new Vector3(21f, 0f, 124f), 90f, 32f, 15f, 7.45f);

            // Frozen pond: slippery ice with deadly holes; the snowy edges are slower but safe
            IcePatch(s, 25f, 50f, 108.5f, 136f, 0f);
            DeepSnow(s, 25f, 50f, 136f, 139.8f, 0f, 0.65f, "");
            Vector2[] holes = { new Vector2(32f, 126f), new Vector2(40.5f, 116.5f), new Vector2(45f, 130.5f), new Vector2(34.5f, 112.5f) };
            foreach (Vector2 h in holes)
            {
                Prim(PrimitiveType.Cylinder, "IceHole", s, new Vector3(h.x, 0.075f, h.y), new Vector3(3.2f, 0.02f, 3.2f), Mat("Water"));
                Prim(PrimitiveType.Cylinder, "IceHoleRim", s, new Vector3(h.x, 0.07f, h.y), new Vector3(3.6f, 0.015f, 3.6f), Mat("Snow"));
                KillVolume("IceHoleKill", new Vector3(h.x, 0.6f, h.y), new Vector3(2.1f, 1f, 2.1f));
            }
            Bell(29f, 0f, 117f);
            Bell(37f, 0f, 131f);
            Bell(46f, 0f, 121f);
            Hint("Ice is slippery and the dark holes are deadly!  The deep-snow edge on the left is safer but slower.", new Vector3(22.5f, 1f, 124f), new Vector3(3f, 3f, 32f), 4.5f);
            Instantiate(snowmanPrefab, s, new Vector3(20f, 0f, 112f), 120f);
            Instantiate(rockPrefab, s, new Vector3(55f, 0f, 110f), 10f);
            Instantiate(rockPrefab, s, new Vector3(57f, 0f, 138f), 75f, 0.8f);

            // The icy river: dark water is fatal
            WaterSurface(s, 56f, 90f, 94f, 154f, -2.5f);
            KillVolume("RiverKill", new Vector3(72f, -6.6f, 124f), new Vector3(20f, 10.8f, 60f));
            Hint("Freezing river ahead!  SPRINT-jump the broken bridge or hop across the ice floes.", new Vector3(55f, 1f, 124f), new Vector3(3f, 3f, 32f), 4f);

            // Crossing 1: plank bridge with a broken gap
            Transform bridge = Empty("BrokenBridge", s).transform;
            Box("Planks", bridge, new Vector3(65.75f, -0.15f, 117f), new Vector3(7.5f, 0.3f, 1.8f), Mat("Wood"));
            Box("Planks", bridge, new Vector3(78.75f, -0.15f, 117f), new Vector3(6.5f, 0.3f, 1.8f), Mat("Wood")); // 6 m gap: sprint-jump
            foreach (float x in new[] { 62.3f, 69.2f, 75.8f, 81.7f })
                for (int side = -1; side <= 1; side += 2)
                    Prim(PrimitiveType.Cylinder, "Pile", bridge, new Vector3(x, -1.5f, 117f + 1.05f * side), new Vector3(0.25f, 1.9f, 0.25f), Mat("DarkWood"));
            Sign(bridge, "SPRINT + JUMP!", new Vector3(62.5f, 2.2f, 115.6f), 90f, new Vector2(2.6f, 0.6f), 40);

            // Crossing 2: icy floes (riskier, with bells)
            Transform floes = Empty("IceFloes", s).transform;
            Pillar("Floe", floes, 64.5f, 67f, 127f, 130f, 0.15f, true, -3.2f);
            Pillar("Floe", floes, 70.5f, 73f, 128f, 131f, 0.15f, true, -3.2f);
            Pillar("Floe", floes, 76.5f, 79f, 129f, 132f, 0.15f, true, -3.2f);
            Bell(71.75f, 0.15f, 129.5f);
            Bell(77.75f, 0.15f, 130.5f);

            // Far bank
            Ground("FarBank", s, 82f, 126f, 100f, 146f, 0f, 6f);
            Wall(s, new Vector2(82f, 99f), new Vector2(127f, 99f), -1f, 3.2f);
            Wall(s, new Vector2(127f, 99f), new Vector2(127f, 147f), -1f, 3.2f);
            Wall(s, new Vector2(82f, 147f), new Vector2(95f, 147f), -1f, 3.2f);
            Instantiate(cabinBluePrefab, s, new Vector3(103f, 0f, 104f), 0f);
            Instantiate(lampPrefab, s, new Vector3(85f, 0f, 119.5f));
            Instantiate(lampPrefab, s, new Vector3(85f, 0f, 133f));
            Instantiate(lampPrefab, s, new Vector3(108f, 0f, 142f));
            Instantiate(lampPrefab, s, new Vector3(120f, 0f, 142f));
            Instantiate(rockPrefab, s, new Vector3(122f, 0f, 104f), 45f, 1.3f);
            TreeRow(s, new Vector3(123f, 0f, 108f), new Vector3(123f, 0f, 138f), 5f, 1f);
            Bell(95f, 0f, 128f);
            Sign(s, "WHISPERING PINES  ^", new Vector3(110f, 4.4f, 146.2f), 0f, new Vector2(7f, 1.1f), 60);

            CreateCheckpoint(2, "Whispering Pines", new Vector3(110f, 0f, 150f), 0f, 28f, 16f, 7.7f);
        }

        // ------------------------------------------------------------------ C. Whispering Pines

        private static void BuildForest(Transform s)
        {
            // Forest corridor walls (snowy cliffs) along the whole forest
            Wall(s, new Vector2(95f, 146f), new Vector2(95f, 300f), -6f, 7f);
            Wall(s, new Vector2(125f, 146f), new Vector2(125f, 300f), -6f, 7f);

            // C1: logs and falling snow
            Ground("ForestFloor", s, 94f, 126f, 146f, 182f, 0f, 6f);
            Hint("Fallen log!  SLIDE under it (LEFT CTRL while running).", new Vector3(110f, 1f, 155f), new Vector3(28f, 3f, 3f), 3f);
            RaisedLog(s, new Vector3(96f, 0f, 160f), new Vector3(124f, 0f, 160f));
            Log(s, new Vector3(96f, 0f, 167f), new Vector3(113f, 0f, 171f), 0.5f);
            Bell(118f, 0f, 164f);
            Bell(100f, 0f, 175f);
            Hint("Glowing orange circles = falling snow!  Don't get buried.", new Vector3(110f, 1f, 166f), new Vector3(28f, 3f, 3f), 3.5f);
            Hazard(new Vector3(104f, 0f, 177f), 0f, 0f);
            Hazard(new Vector3(117f, 0f, 174f), 180f, 1.4f);
            TreeRow(s, new Vector3(97.5f, 0f, 150f), new Vector3(97.5f, 0f, 180f), 6f, 0.4f, 0.9f, 1.2f);
            TreeRow(s, new Vector3(122.5f, 0f, 152f), new Vector3(122.5f, 0f, 180f), 6f, 0.4f, 0.9f, 1.2f);

            // C2: the ravine
            Ground("RavineFloor", s, 94f, 126f, 182f, 230f, -4.5f, 3f);
            DeepSnow(s, 96f, 124f, 182.5f, 229.5f, -4.5f, 0.75f, "Deep snow! Climb out using the ramp at the far end.");
            Ramp("RavineExitRamp", s, new Vector3(121.5f, -4.5f, 211f), new Vector3(121.5f, 0f, 230.2f), 5f);
            Hint("The ravine!  Jump across the rocks or balance along the fallen tree.", new Vector3(110f, 1f, 178f), new Vector3(28f, 3f, 3f), 4f);

            Transform rocks = Empty("RavineRocks", s).transform;
            Pillar("Rock1", rocks, 100f, 107f, 185.5f, 189f, 0f, false, -5f);
            Pillar("Rock2", rocks, 103f, 110f, 193.5f, 197f, 0.6f, false, -5f);
            Pillar("Rock3", rocks, 100f, 107f, 201f, 204f, 1.2f, false, -5f);
            GameObject beam = Box("LogBeam", rocks, new Vector3(103.5f, 1.0f, 208.5f), new Vector3(1.3f, 0.4f, 9.2f), Mat("Wood"));
            Prim(PrimitiveType.Cube, "BeamSnow", beam.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.8f, 0.1f, 0.98f), Mat("Snow"));
            Pillar("Rock4", rocks, 100f, 107f, 213f, 217f, 1.2f, false, -5f);
            Pillar("Rock5", rocks, 102f, 109f, 222f, 226f, 0.6f, false, -5f);
            Bell(103.5f, 0f, 187.25f);
            Bell(106.5f, 1.4f, 195.25f);
            Bell(103.5f, 1.2f, 208.5f);
            Bell(105.5f, 0.6f, 224f);

            // Fallen giant tree: a long, narrow balance beam
            Transform fallen = Empty("FallenTree", s).transform;
            Prim(PrimitiveType.Cylinder, "Trunk", fallen, new Vector3(116f, -0.7f, 206f), new Vector3(1.45f, 24.2f, 1.45f), Mat("DarkWood"), new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Cube, "SnowStrip", fallen, new Vector3(116f, 0.0f, 206f), new Vector3(0.7f, 0.06f, 47.5f), Mat("Snow"));
            Box("TrunkWalkCollider", fallen, new Vector3(116f, -0.2f, 206f), new Vector3(1.3f, 0.4f, 48f), Mat("DarkWood"), true).GetComponent<Renderer>().enabled = false;
            Prim(PrimitiveType.Sphere, "RootBall", fallen, new Vector3(116f, -1.2f, 181f), new Vector3(3.5f, 3f, 2.5f), Mat("DarkWood"));
            Box("Knot", fallen, new Vector3(116f, 0.25f, 206f), new Vector3(1.1f, 0.5f, 0.5f), Mat("DarkWood"));
            Bell(116f, 0f, 196f);
            Bell(116f, 0f, 216f);

            // C3: logs, ledges and a ramp
            Ground("ForestFloor2", s, 94f, 126f, 230f, 256f, 0f, 6f);
            RaisedLog(s, new Vector3(96f, 0f, 239f), new Vector3(119.4f, 0f, 239f));
            Pillar("Ledge1", s, 96f, 119.5f, 244f, 250f, 2.0f, false, -1f);  // mantle
            Pillar("Ledge2", s, 96f, 119.5f, 250f, 256f, 3.6f, false, -1f);  // mantle
            GameObject ramp = Ramp("LedgeRamp", s, new Vector3(122f, 0f, 233f), new Vector3(122f, 3.6f, 256.2f), 5f, "DeepSnow");
            var rampSnow = Empty("DeepSnowRamp", s);
            rampSnow.transform.SetPositionAndRotation(ramp.transform.position + ramp.transform.up * 1.6f, ramp.transform.rotation);
            var rampTrigger = rampSnow.AddComponent<BoxCollider>();
            rampTrigger.isTrigger = true;
            rampTrigger.size = new Vector3(5f, 2.2f, ramp.transform.localScale.z);
            Wire(rampSnow.AddComponent<ParkourObstacle>(), ("type", ObstacleType.DeepSnow), ("speedMultiplier", 0.6f),
                ("hintMessage", "Deep snow on the ramp - climbing the ledges is faster!"));
            Bell(100f, 2.0f, 247f);
            Bell(100f, 3.6f, 253f);
            Hint("Slide under the log, then jump at the ledges to CLIMB.  (The snowy ramp is slow.)", new Vector3(110f, 1f, 232.5f), new Vector3(28f, 3f, 3f), 3.5f);

            // C4: plateau
            Ground("Plateau", s, 94f, 126f, 256f, 300f, 3.6f, 10f);
            CreateCheckpoint(3, "Pine Plateau", new Vector3(110f, 3.6f, 275f), 0f, 28f, 15f, 7.95f);
            Hazard(new Vector3(112f, 3.6f, 263f), 0f, 1.2f);
            Transform island = Empty("TreeIsland", s).transform;
            Tree(island, 108f, 3.6f, 286f, 1.2f, 1.4f);
            Tree(island, 112f, 3.6f, 288f, 1.1f, 1.3f);
            Tree(island, 109.5f, 3.6f, 291.5f, 1.0f, 1.3f);
            Instantiate(rockPrefab, island, new Vector3(111.5f, 3.6f, 284f), 20f, 1.2f);
            Hazard(new Vector3(101f, 3.6f, 285f), 0f, 0.6f);
            Hazard(new Vector3(119.5f, 3.6f, 290f), 180f, 2.0f);
            DeepSnow(s, 96f, 104f, 292f, 299.5f, 3.6f, 0.6f, "");
            Bell(98f, 3.6f, 280f);
            Bell(122f, 3.6f, 282f);
            Bell(110f, 3.6f, 297f);
            TreeRow(s, new Vector3(97.5f, 3.6f, 258f), new Vector3(97.5f, 3.6f, 272f), 7f, 0.3f, 0.9f, 1.2f);
            TreeRow(s, new Vector3(122.5f, 3.6f, 258f), new Vector3(122.5f, 3.6f, 272f), 7f, 0.3f, 0.9f, 1.2f);
            Hint("The Mountain Pass!  Don't fall into the chasm.", new Vector3(110f, 4.6f, 294f), new Vector3(28f, 3f, 3f), 3.5f);
            foreach (float x in new[] { 95.8f, 124.2f })
                Instantiate(candyCanePrefab, s, new Vector3(x, 3.6f, 299.3f));
        }

        // ------------------------------------------------------------------ D. Mountain Pass and Reindeer Refuge

        private static void BuildMountainPass(Transform s)
        {
            KillVolume("ChasmKill", new Vector3(110f, -11f, 373f), new Vector3(140f, 20f, 150f));
            Box("ChasmFloor", s, new Vector3(110f, -24f, 373f), new Vector3(160f, 1f, 160f), Mat("Abyss"), false);

            Transform pass = Empty("Pillars", s).transform;
            Pillar("P1", pass, 104f, 112f, 304f, 308f, 4.2f);
            Pillar("P2_Ice", pass, 109f, 119f, 313f, 318f, 4.8f, true);   // 5 m gap: sprint
            Pillar("P3", pass, 100f, 111f, 322.5f, 327f, 5.4f);
            Bell(108f, 4.2f, 306f);
            Bell(114f, 4.8f, 315.5f);

            // Cliff wall and narrow ledge
            Ground("CliffWall", s, 90f, 100f, 316f, 352f, 16f, 38f, "Snow", "Rock");
            Pillar("NarrowLedgeA", pass, 100f, 101.2f, 327f, 334f, 5.4f);
            Pillar("NarrowLedgeB", pass, 100f, 101.2f, 337f, 346f, 5.4f);
            Pillar("P4", pass, 100f, 108f, 346f, 351f, 5.4f);
            Bell(100.6f, 5.4f, 330.5f);
            Bell(100.6f, 6.2f, 335.5f);
            Hint("Narrow ledge - steady now...", new Vector3(104f, 6.4f, 324f), new Vector3(10f, 3f, 3f), 2.5f);

            // Rest area with the last checkpoint
            Pillar("Watchtower Ledge", pass, 96f, 124f, 354f, 376f, 6f);
            Fence(s, new Vector3(96.3f, 6f, 355f), new Vector3(96.3f, 6f, 375.5f), 1f);
            Fence(s, new Vector3(123.7f, 6f, 355f), new Vector3(123.7f, 6f, 375.5f), 1f);
            CreateCheckpoint(4, "Watchtower", new Vector3(110f, 6f, 372f), 0f, 26f, 15f, 8.2f);
            Box("Watchtower", s, new Vector3(120f, 9f, 358.5f), new Vector3(3f, 6f, 3f), Mat("Wood"));
            MeshObject("WatchtowerRoof", s, GetMesh("Cone"), Mat("CabinRed"), new Vector3(120f, 12f, 358.5f), new Vector3(4.6f, 2.4f, 4.6f));
            Box("WatchtowerWindow", s, new Vector3(118.47f, 10.5f, 358.5f), new Vector3(0.06f, 1f, 1.2f), Mat("WindowGlow"), false);
            Instantiate(lampPrefab, s, new Vector3(98f, 6f, 360f));
            Instantiate(lampPrefab, s, new Vector3(98f, 6f, 370f));
            Bell(100f, 6f, 365f);
            Bell(116f, 6f, 368f);
            Hint("Climb the peaks to the Elf Toy Factory - the Reindeer Refuge is just beyond!", new Vector3(110f, 7f, 358f), new Vector3(26f, 3f, 3f), 3.5f);

            // Final climb
            Pillar("E1", pass, 106f, 114f, 379f, 383f, 8.2f);   // 2.2 m above the ledge: jump and mantle
            Pillar("E2", pass, 110f, 118f, 386f, 390f, 8.4f);
            Pillar("BonusPerch", pass, 119.5f, 122.5f, 392f, 395f, 8.4f);
            Pillar("E3_Ice", pass, 102f, 113f, 394f, 398f, 8.4f, true);
            Pillar("E4", pass, 105f, 113f, 402f, 406f, 8.4f);
            Bell(121f, 8.4f, 393.5f);
            Bell(121f, 9.4f, 393.5f, 2.2f);
            Bell(107f, 8.4f, 396f);

            // Candy-cane bridge to the refuge. Everything from here on sits beyond the Elf Toy Factory (section E).
            const float F = FinalOffsetZ;
            Transform bridge = Empty("CandyCaneBridge", s).transform;
            Box("Deck", bridge, new Vector3(110f, 8.25f, 423f + F), new Vector3(3f, 0.3f, 34f), Mat("Wood"));
            Box("DeckSnow", bridge, new Vector3(110f, 8.41f, 423f + F), new Vector3(2.6f, 0.04f, 33.6f), Mat("Snow"), false);
            for (int side = -1; side <= 1; side += 2)
                Prim(PrimitiveType.Cylinder, "Support", bridge, new Vector3(110f + 1.2f * side, -6f, 423f + F), new Vector3(0.6f, 14f, 0.6f), Mat("Rock"));
            CandyPosts(bridge, 108.3f, 8.4f, 407f + F, 439f + F, 5.3f);
            CandyPosts(bridge, 111.7f, 8.4f, 407f + F, 439f + F, 5.3f);
            Fence(bridge, new Vector3(108.5f, 8.4f, 416f + F), new Vector3(111.5f, 8.4f, 416f + F), 0.8f);
            Fence(bridge, new Vector3(108.5f, 8.4f, 431f + F), new Vector3(111.5f, 8.4f, 431f + F), 0.8f);
            IcePatch(bridge, 108.5f, 111.5f, 421f + F, 426f + F, 8.4f);
            Garland(bridge, new Vector3(108.3f, 11f, 407f + F), new Vector3(108.3f, 11f, 439f + F), 40, 0.6f);
            Garland(bridge, new Vector3(111.7f, 11f, 407f + F), new Vector3(111.7f, 11f, 439f + F), 40, 0.6f);
            Bell(110f, 8.4f, 412f + F);
            Bell(110f, 8.4f, 436f + F);

            // Reindeer Refuge (finish)
            Transform refuge = Empty("ReindeerRefuge", s).transform;
            Pillar("RefugePlateau", refuge, 94f, 126f, 440f + F, 482f + F, 8.4f);
            Wall(refuge, new Vector2(94f, 439f + F), new Vector2(107.5f, 439f + F), 7f, 11f);
            Wall(refuge, new Vector2(112.5f, 439f + F), new Vector2(126f, 439f + F), 7f, 11f);
            Wall(refuge, new Vector2(93f, 440f + F), new Vector2(93f, 482f + F), 7f, 11f);
            Wall(refuge, new Vector2(127f, 440f + F), new Vector2(127f, 482f + F), 7f, 11f);
            Wall(refuge, new Vector2(94f, 483f + F), new Vector2(126f, 483f + F), 7f, 11f);

            // Finish gate
            Transform gate = Empty("EscapeGate", refuge).transform;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 10; i++)
                    Prim(PrimitiveType.Cylinder, "PillarStripe", gate, new Vector3(110f + 5.5f * side, 8.7f + i * 0.6f, 458f + F), new Vector3(0.9f, 0.3f, 0.9f),
                        Mat(i % 2 == 0 ? "CandyRed" : "CandyWhite"));
            }
            Box("GateBeam", gate, new Vector3(110f, 15f, 458f + F), new Vector3(12.5f, 0.9f, 0.9f), Mat("FinishGlow"), false);
            Garland(gate, new Vector3(104.5f, 14.4f, 457.4f + F), new Vector3(115.5f, 14.4f, 457.4f + F), 20, 0.8f);
            Sign(gate, "REINDEER REFUGE", new Vector3(110f, 16.4f, 457.5f + F), 0f, new Vector2(9f, 1.4f), 90);
            var finish = Empty("FinishZone", gate, new Vector3(110f, 11.4f, 458f + F));
            var finishTrigger = finish.AddComponent<BoxCollider>();
            finishTrigger.isTrigger = true;
            finishTrigger.size = new Vector3(32f, 6f, 4f);
            for (int side = -1; side <= 1; side += 2)
            {
                var confetti = (GameObject)PrefabUtility.InstantiatePrefab(confettiPrefab, gate);
                confetti.transform.SetPositionAndRotation(new Vector3(110f + 5.5f * side, 14.6f, 458f + F), Quaternion.Euler(-90f, 0f, 0f));
                finishEffects.Add(confetti.GetComponent<ParticleSystem>());
            }
            Wire(finish.AddComponent<FinishZone>(), ("celebrationEffects", finishEffects.ToArray()));

            // Beacon, cabin and reindeer friends waiting at the refuge
            Prim(PrimitiveType.Cylinder, "BeaconPillar", refuge, new Vector3(118f, 18.4f, 474f + F), new Vector3(0.8f, 10f, 0.8f), Mat("FinishGlow"));
            GameObject beaconStar = Prim(PrimitiveType.Sphere, "BeaconStar", refuge, new Vector3(118f, 29f, 474f + F), Vector3.one * 1.8f, Mat("BulbGold"));
            beaconStar.AddComponent<SpinBob>();
            var beaconLight = Empty("BeaconLight", refuge, new Vector3(118f, 20f, 474f + F)).AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.color = new Color(0.45f, 1f, 0.65f);
            beaconLight.range = 30f;
            beaconLight.intensity = 3f;
            Instantiate(cabinGreenPrefab, refuge, new Vector3(101f, 8.4f, 474f + F), 180f);
            Instantiate(christmasTreePrefab, refuge, new Vector3(120f, 8.4f, 448f + F), 0f, 0.6f);
            foreach (var p in new[] { new Vector3(104f, 8.4f, 466f + F), new Vector3(110f, 8.4f, 468f + F), new Vector3(116f, 8.4f, 466f + F) })
            {
                GameObject friend = Instantiate(rudolphDisplayPrefab, refuge, p, 180f);
                friend.name = "ReindeerFriend";
                foreach (Renderer r in friend.GetComponentsInChildren<Renderer>())
                    if (r.name == "RedNose") r.sharedMaterial = Mat("Black");
                foreach (Light l in friend.GetComponentsInChildren<Light>()) l.enabled = false;
            }
            Instantiate(lampPrefab, refuge, new Vector3(100f, 8.4f, 446f + F));
            Instantiate(lampPrefab, refuge, new Vector3(120f, 8.4f, 462f + F));
        }

        // ------------------------------------------------------------------ E. Elf Toy Factory Rooftops

        private static void BuildToyFactory(Transform s)
        {
            // Route (z): E4 peak 406 -> R1 411.5 (sprint-jump) -> R2 432 (mantle, conveyor) -> R3 456 (pipes, vents)
            // -> R4 485 (checkpoint 5) -> hammer catwalk 505-533 -> R5 -> chimney hops 550/559 -> R6 565 -> gift chute -> bridge 586.
            KillVolume("FactoryKill", new Vector3(110f, -11f, 570f), new Vector3(140f, 20f, 260f));
            Box("FactoryAbyss", s, new Vector3(110f, -24f, 575f), new Vector3(170f, 1f, 260f), Mat("Abyss"), false);
            Ground("FactoryCliffWest", s, 66f, 86f, 404f, 600f, 16f, 42f, "Snow", "Rock");
            Ground("FactoryCliffEast", s, 134f, 154f, 404f, 600f, 16f, 42f, "Snow", "Rock");
            for (int i = 0; i < 26; i++)
            {
                Tree(s, 69f + (float)rng.NextDouble() * 15f, 16f, 408f + (float)rng.NextDouble() * 188f, 1.1f, 1.9f);
                Tree(s, 136f + (float)rng.NextDouble() * 15f, 16f, 408f + (float)rng.NextDouble() * 188f, 1.1f, 1.9f);
            }

            Transform roofs = Empty("Rooftops", s).transform;
            Transform moving = Empty("FactoryMachines", hazardsRoot).transform; // dynamic parts stay out of static batching

            // R1: loading-dock roof, reached with a sprint-jump from the last peak.
            FactoryBlock("R1_LoadingDock", roofs, 102f, 118f, 411.5f, 432f, 9f);
            Hint("The ELF TOY FACTORY!  Sprint-jump onto the roofs - and climb!", new Vector3(110f, 9.4f, 400f), new Vector3(14f, 3f, 3f), 3.5f);
            Bell(106f, 9f, 420f);
            Bell(114f, 9f, 426f);
            Instantiate(presentRedPrefab, roofs, new Vector3(103.5f, 9f, 414f), 12f, 1.2f);
            Instantiate(presentBluePrefab, roofs, new Vector3(116.5f, 9f, 416f), -8f, 0.9f);
            Instantiate(lampPrefab, roofs, new Vector3(102.8f, 9f, 428f));
            Instantiate(lampPrefab, roofs, new Vector3(117.2f, 9f, 428f));

            // R2: 2.4 m higher (mantle), with a conveyor belt running back toward Santa.
            FactoryBlock("R2_ConveyorRoof", roofs, 102f, 118f, 432f, 452f, 11.4f);
            Hint("Conveyor belt!  SPRINT against it.", new Vector3(110f, 12.4f, 434f), new Vector3(16f, 3f, 2f), 2.5f);
            GameObject belt = Box("ConveyorBelt", moving, new Vector3(110f, 11.45f, 442f), new Vector3(15f, 0.1f, 16f), Mat("Conveyor"));
            var beltSurface = belt.AddComponent<ParkourObstacle>();
            Wire(beltSurface, ("type", ObstacleType.Conveyor), ("pushVelocity", new Vector3(0f, 0f, -3.2f)));
            var stripes = new Transform[8];
            for (int i = 0; i < stripes.Length; i++)
                stripes[i] = Box("BeltStripe", moving, new Vector3(110f, 11.51f, 435f + i * 2f), new Vector3(14.6f, 0.02f, 0.4f), Mat("ConveyorStripe"), false).transform;
            Wire(belt.AddComponent<ConveyorBelt>(), ("surface", beltSurface), ("stripes", stripes), ("length", 16f));
            foreach (float z in new[] { 433.6f, 450.4f })
                Prim(PrimitiveType.Cylinder, "Roller", roofs, new Vector3(110f, 11.45f, z), new Vector3(0.5f, 7.6f, 0.5f), Mat("Metal"), new Vector3(0f, 0f, 90f));
            Bell(104f, 11.5f, 438f);
            Bell(110f, 11.5f, 446f);

            // Billboard above the conveyor roof.
            for (int side = -1; side <= 1; side += 2)
                Prim(PrimitiveType.Cylinder, "BillboardPost", roofs, new Vector3(110f + 7.6f * side, 13.4f, 451.6f), new Vector3(0.25f, 2f, 0.25f), Mat("Metal"));
            Box("Billboard", roofs, new Vector3(110f, 16.2f, 451.6f), new Vector3(15f, 2.2f, 0.25f), Mat("CandyRed"), false);
            Sign(roofs, "ELF TOY FACTORY", new Vector3(110f, 16.2f, 451.4f), 0f, new Vector2(13f, 1.8f), 110);
            Garland(roofs, new Vector3(102.6f, 17.4f, 451.4f), new Vector3(117.4f, 17.4f, 451.4f), 18, 0.25f);

            // R3: steam pipes to slide under, and timed steam vents.
            FactoryBlock("R3_PipeRoof", roofs, 102f, 118f, 456f, 481f, 11.4f);
            Hint("Steam pipes!  SLIDE under them - and stay off the glowing vents.", new Vector3(110f, 12.4f, 457.5f), new Vector3(16f, 3f, 2f), 3f);
            PipeBundle(roofs, 102f, 118f, 462f, 11.4f);
            PipeBundle(roofs, 102f, 118f, 472f, 11.4f);
            Bell(110f, 11.4f, 462f, 0.45f);
            Bell(110f, 11.4f, 472f, 0.45f);
            SteamVentAt(moving, new Vector3(105.5f, 11.4f, 466.5f), 0f);
            SteamVentAt(moving, new Vector3(114.5f, 11.4f, 467.5f), 1.3f);
            SteamVentAt(moving, new Vector3(110f, 11.4f, 477f), 0.6f);

            // R4: elf yard with the last checkpoint.
            FactoryBlock("R4_ElfYard", roofs, 100f, 120f, 485f, 505f, 12f);
            CreateCheckpoint(5, "Toy Factory", new Vector3(110f, 12f, 489f), 0f, 20f, 14f, 8.4f);
            Bell(103f, 12f, 495f);
            Bell(117f, 12f, 500f);
            CandyPosts(roofs, 100.6f, 12f, 491f, 503f, 6f);
            CandyPosts(roofs, 119.4f, 12f, 491f, 503f, 6f);
            Garland(roofs, new Vector3(100.6f, 14.4f, 491f), new Vector3(100.6f, 14.4f, 503f), 16, 0.4f);
            Garland(roofs, new Vector3(119.4f, 14.4f, 491f), new Vector3(119.4f, 14.4f, 503f), 16, 0.4f);
            GameObject[] presents = { presentRedPrefab, presentGreenPrefab, presentBluePrefab };
            for (int i = 0; i < 5; i++)
                Instantiate(presents[i % 3], roofs, new Vector3(i % 2 == 0 ? 102.5f : 117.5f, 12f, 493f + i * 2.4f), (float)rng.NextDouble() * 50f, 0.7f + (float)rng.NextDouble() * 0.5f);
            Instantiate(snowmanPrefab, roofs, new Vector3(117.5f, 12f, 489f), 200f);
            Hint("Giant toy hammers!  Time your run across the catwalk.", new Vector3(110f, 13f, 501f), new Vector3(20f, 3f, 2f), 3f);

            // Catwalk with swinging candy-cane hammers (no railings: a hit can knock Rudolph off).
            Box("Catwalk", roofs, new Vector3(110f, 11.85f, 519f), new Vector3(2.4f, 0.3f, 28f), Mat("Metal"));
            Box("CatwalkSnow", roofs, new Vector3(110f, 12.01f, 519f), new Vector3(1.9f, 0.03f, 27.6f), Mat("Snow"), false);
            for (int side = -1; side <= 1; side += 2)
                Box("CatwalkLip", roofs, new Vector3(110f + 1.17f * side, 12.05f, 519f), new Vector3(0.08f, 0.1f, 28f), Mat("CandyRed"), false);
            foreach (float z in new[] { 508f, 515.5f, 522.5f, 530f })
                Prim(PrimitiveType.Cylinder, "CatwalkStrut", roofs, new Vector3(110f, 0f, z), new Vector3(0.4f, 11.7f, 0.4f), Mat("Metal"));
            float[] hammerZ = { 512f, 519f, 526f };
            for (int i = 0; i < hammerZ.Length; i++)
            {
                GameObject hammer = Instantiate(hammerPrefab, moving, new Vector3(110f, 12f, hammerZ[i]));
                Wire(hammer.GetComponent<SwingingHammer>(), ("phaseOffset", i * 0.33f), ("period", 2.4f));
            }
            Bell(110f, 12f, 515.5f);
            Bell(110f, 12f, 522.5f);

            // R5 and the chimney hops.
            FactoryBlock("R5_Roof", roofs, 102f, 118f, 533f, 545f, 12f);
            Hint("Chimney hops - SPRINT and jump!", new Vector3(110f, 13f, 539f), new Vector3(16f, 3f, 2f), 2.5f);
            Chimney(roofs, 108f, 112f, 550f, 554f, 12.6f);
            Chimney(roofs, 110f, 114f, 559f, 563f, 13.2f);
            Bell(110f, 12.6f, 552f);
            Bell(112f, 13.2f, 561f);

            // R6: the gift-chute roof (mantle up), then slide down the chute onto the candy-cane bridge.
            FactoryBlock("R6_GiftChuteRoof", roofs, 102f, 118f, 565f, 578f, 14.6f);
            Bell(110f, 14.6f, 572f);
            Sign(roofs, "REINDEER REFUGE  >>", new Vector3(110f, 17.4f, 577.6f), 0f, new Vector2(7f, 1f), 60);
            for (int side = -1; side <= 1; side += 2)
                Prim(PrimitiveType.Cylinder, "SignPost", roofs, new Vector3(110f + 3.6f * side, 16.2f, 577.7f), new Vector3(0.18f, 1.6f, 0.18f), Mat("Metal"));
            GameObject chute = Ramp("GiftChute", roofs, new Vector3(110f, 8.4f, 587f), new Vector3(110f, 14.6f, 578f), 3.2f, "CandyWhite");
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject rail = Box("ChuteRail", roofs, Vector3.zero, new Vector3(0.2f, 0.5f, chute.transform.localScale.z), Mat("CandyRed"), false);
                rail.transform.SetPositionAndRotation(chute.transform.position + chute.transform.up * 0.75f + chute.transform.right * 1.65f * side, chute.transform.rotation);
            }

            // Smokestacks off the route (scenery).
            foreach (Vector3 stack in new[] { new Vector3(125f, 0f, 440f), new Vector3(94f, 0f, 498f), new Vector3(126f, 0f, 556f), new Vector3(93f, 0f, 575f) })
            {
                Box("Smokestack", s, new Vector3(stack.x, 0f, stack.z), new Vector3(2.4f, 44f, 2.4f), Mat("FactoryBrick"), false);
                for (int band = 0; band < 3; band++)
                    Box("StackBand", s, new Vector3(stack.x, 17.5f + band * 1.4f, stack.z), new Vector3(2.55f, 0.5f, 2.55f), Mat(band % 2 == 0 ? "CandyRed" : "CandyWhite"), false);
                var smoke = (GameObject)PrefabUtility.InstantiatePrefab(smokePrefab, s);
                smoke.transform.position = new Vector3(stack.x, 22.2f, stack.z);
            }
        }

        private static void Chimney(Transform parent, float x0, float x1, float z0, float z1, float topY)
        {
            GameObject chimney = Ground("ChimneyHop", parent, x0, x1, z0, z1, topY, topY + 22f, "Snow", "FactoryBrick");
            Box("ChimneyRim", chimney.transform, new Vector3((x0 + x1) * 0.5f, topY - 0.3f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 + 0.35f, 0.45f, z1 - z0 + 0.35f), Mat("Stone"), false);
        }

        private static void SteamVentAt(Transform parent, Vector3 position, float offset)
        {
            GameObject vent = Instantiate(steamVentPrefab, parent, position);
            Wire(vent.GetComponent<SteamVent>(), ("timeOffset", offset));
        }

        // ------------------------------------------------------------------ scenery outside the playable route

        private static void BuildBackdrop(Transform s)
        {
            Ground("OuterVillageWest", s, -70f, -16f, -70f, 135f, 0f, 2f, "Snow", "Snow");
            Ground("OuterVillageEast", s, 16f, 70f, -70f, 105f, 0f, 2f, "Snow", "Snow");
            Ground("OuterForestWest", s, 40f, 93f, 155f, 300f, 0f, 2f, "Snow", "Snow");
            Ground("OuterForestEast", s, 127f, 180f, 98f, 300f, 0f, 2f, "Snow", "Snow");

            Instantiate(cabinRedPrefab, s, new Vector3(-24f, 0f, 20f), 90f);
            Instantiate(cabinBluePrefab, s, new Vector3(-26f, 0f, 55f), 70f);
            Instantiate(cabinGreenPrefab, s, new Vector3(24f, 0f, 0f), -100f);
            Instantiate(cabinRedPrefab, s, new Vector3(26f, 0f, 60f), -80f);

            for (int i = 0; i < 70; i++)
            {
                float x = -65f + (float)rng.NextDouble() * 46f;
                float z = -60f + (float)rng.NextDouble() * 190f;
                if (Mathf.Abs(x + 25f) < 5f && (Mathf.Abs(z - 20f) < 6f || Mathf.Abs(z - 55f) < 6f)) continue;
                Tree(s, x, 0f, z, 1f, 1.8f);
            }
            for (int i = 0; i < 60; i++)
            {
                float x = 19f + (float)rng.NextDouble() * 48f;
                float z = -60f + (float)rng.NextDouble() * 160f;
                if (Mathf.Abs(x - 25f) < 5f && (Mathf.Abs(z) < 6f || Mathf.Abs(z - 60f) < 6f)) continue;
                Tree(s, x, 0f, z, 1f, 1.8f);
            }
            for (int i = 0; i < 90; i++)
                Tree(s, 45f + (float)rng.NextDouble() * 46f, 0f, 158f + (float)rng.NextDouble() * 140f, 1.2f, 2.2f);
            for (int i = 0; i < 90; i++)
                Tree(s, 129f + (float)rng.NextDouble() * 48f, 0f, 150f + (float)rng.NextDouble() * 148f, 1.2f, 2.2f);

            // Distant snowy mountains
            Vector3[] peaks =
            {
                new Vector3(-120f, -5f, 80f), new Vector3(-90f, -5f, 260f), new Vector3(-60f, -5f, 420f), new Vector3(40f, -5f, 540f),
                new Vector3(170f, -5f, 560f), new Vector3(260f, -5f, 420f), new Vector3(250f, -5f, 220f), new Vector3(200f, -5f, 20f),
                new Vector3(60f, -5f, -140f), new Vector3(-60f, -5f, -150f),
                new Vector3(-30f, -5f, 640f), new Vector3(90f, -5f, 760f), new Vector3(240f, -5f, 680f), new Vector3(-80f, -5f, 520f)
            };
            for (int i = 0; i < peaks.Length; i++)
            {
                float w = 90f + (float)rng.NextDouble() * 70f;
                float h = 70f + (float)rng.NextDouble() * 60f;
                MeshObject("Mountain", s, GetMesh("Cone"), Mat("Rock"), peaks[i], new Vector3(w, h, w), new Vector3(0f, i * 23f, 0f));
                MeshObject("MountainSnow", s, GetMesh("Cone"), Mat("Snow"), peaks[i] + Vector3.up * h * 0.55f, new Vector3(w * 0.46f, h * 0.46f, w * 0.46f), new Vector3(0f, i * 23f + 11f, 0f));
            }
        }

        private static void MarkEnvironmentStatic(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponentInParent<SpinBob>() != null || t.GetComponentInParent<TwinkleLights>() != null) continue;
                if (t.GetComponentInParent<ParticleSystem>() != null || t.GetComponentInParent<RudolphVisuals>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }
    }
}
