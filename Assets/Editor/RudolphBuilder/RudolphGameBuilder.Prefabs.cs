using UnityEditor;
using UnityEngine;

namespace RudolphGame.EditorTools
{
    /// <summary>Character models, environment props, collectibles, hazards and particle effect prefabs.</summary>
    public static partial class RudolphGameBuilder
    {
        private static GameObject rudolphPrefab, rudolphDisplayPrefab, santaPrefab, santaDisplayPrefab;
        private static GameObject bellPrefab, pineTreePrefab, christmasTreePrefab, lampPrefab, snowmanPrefab, candyCanePrefab, rockPrefab;
        private static GameObject cabinRedPrefab, cabinBluePrefab, cabinGreenPrefab;
        private static GameObject presentRedPrefab, presentGreenPrefab, presentBluePrefab;
        private static GameObject snowHazardPrefab, sparklePrefab, poofPrefab, confettiPrefab, snowfallPrefab;
        private static GameObject steamPrefab, smokePrefab, thrownPresentPrefab, hammerPrefab, steamVentPrefab, candyHookPrefab;

        private static readonly string[] BulbMaterials = { "BulbRed", "BulbGreen", "BulbGold", "BulbBlue" };

        private static void CreatePrefabs()
        {
            sparklePrefab = SavePrefab(BuildBurst("BellSparkle", "SparkleParticle", 26, 2.5f, 6f, 0.6f, 0.12f, 0.28f, -0.4f), PrefabsFolder + "/Effects/BellSparkle.prefab");
            poofPrefab = SavePrefab(BuildBurst("SnowPoof", "PoofParticle", 36, 2f, 5f, 0.9f, 0.3f, 0.7f, 1f), PrefabsFolder + "/Effects/SnowPoof.prefab");
            confettiPrefab = SavePrefab(BuildConfetti(), PrefabsFolder + "/Effects/Confetti.prefab");
            snowfallPrefab = SavePrefab(BuildSnowfall(), PrefabsFolder + "/Effects/Snowfall.prefab");
            steamPrefab = SavePrefab(BuildSteam("SteamBlast", 90f, 7f, 0.9f, false), PrefabsFolder + "/Effects/SteamBlast.prefab");
            smokePrefab = SavePrefab(BuildSteam("ChimneySmoke", 9f, 2.2f, 3.2f, true), PrefabsFolder + "/Effects/ChimneySmoke.prefab");

            rudolphPrefab = SavePrefab(BuildRudolph(true), PrefabsFolder + "/Characters/Rudolph.prefab");
            rudolphDisplayPrefab = SavePrefab(BuildRudolph(false), PrefabsFolder + "/Characters/RudolphDisplay.prefab");
            santaPrefab = SavePrefab(BuildSanta(true), PrefabsFolder + "/Characters/Santa.prefab");
            santaDisplayPrefab = SavePrefab(BuildSanta(false), PrefabsFolder + "/Characters/SantaDisplay.prefab");

            bellPrefab = SavePrefab(BuildBell(), PrefabsFolder + "/Collectibles/GoldenBell.prefab");

            pineTreePrefab = SavePrefab(BuildPineTree(), PrefabsFolder + "/Environment/PineTree.prefab");
            christmasTreePrefab = SavePrefab(BuildChristmasTree(), PrefabsFolder + "/Environment/ChristmasTree.prefab");
            lampPrefab = SavePrefab(BuildLamp(), PrefabsFolder + "/Environment/StreetLamp.prefab");
            snowmanPrefab = SavePrefab(BuildSnowman(), PrefabsFolder + "/Environment/Snowman.prefab");
            candyCanePrefab = SavePrefab(BuildCandyCane(), PrefabsFolder + "/Environment/CandyCane.prefab");
            rockPrefab = SavePrefab(BuildRock(), PrefabsFolder + "/Environment/Rock.prefab");
            cabinRedPrefab = SavePrefab(BuildCabin("CabinRed"), PrefabsFolder + "/Environment/CabinRed.prefab");
            cabinBluePrefab = SavePrefab(BuildCabin("CabinBlue"), PrefabsFolder + "/Environment/CabinBlue.prefab");
            cabinGreenPrefab = SavePrefab(BuildCabin("CabinGreen"), PrefabsFolder + "/Environment/CabinGreen.prefab");
            presentRedPrefab = SavePrefab(BuildPresent("PresentRed"), PrefabsFolder + "/Obstacles/PresentRed.prefab");
            presentGreenPrefab = SavePrefab(BuildPresent("PresentGreen"), PrefabsFolder + "/Obstacles/PresentGreen.prefab");
            presentBluePrefab = SavePrefab(BuildPresent("PresentBlue"), PrefabsFolder + "/Obstacles/PresentBlue.prefab");
            snowHazardPrefab = SavePrefab(BuildSnowHazard(), PrefabsFolder + "/Obstacles/FallingSnowHazard.prefab");
            thrownPresentPrefab = SavePrefab(BuildThrownPresent(), PrefabsFolder + "/Obstacles/ThrownPresent.prefab");
            candyHookPrefab = SavePrefab(BuildCandyCaneHook(), PrefabsFolder + "/Obstacles/CandyCaneHook.prefab");
            hammerPrefab = SavePrefab(BuildHammer(), PrefabsFolder + "/Obstacles/SwingingHammer.prefab");
            steamVentPrefab = SavePrefab(BuildSteamVent(), PrefabsFolder + "/Obstacles/SteamVent.prefab");
        }

        // ------------------------------------------------------------------ characters

        private static GameObject BuildRudolph(bool playable)
        {
            var root = new GameObject(playable ? "Rudolph" : "RudolphDisplay");
            Transform model = Empty("Model", root.transform, new Vector3(0f, playable ? -0.05f : 0f, 0f)).transform;
            Transform body = Empty("Body", model, new Vector3(0f, 0.85f, 0f)).transform;

            Prim(PrimitiveType.Capsule, "Torso", body, Vector3.zero, new Vector3(0.62f, 0.56f, 0.62f), Mat("Fur"), new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "Belly", body, new Vector3(0f, -0.1f, 0.02f), new Vector3(0.5f, 0.42f, 0.9f), Mat("FurLight"));
            Prim(PrimitiveType.Cylinder, "Scarf", body, new Vector3(0f, 0.2f, 0.45f), new Vector3(0.42f, 0.07f, 0.42f), Mat("Scarf"), new Vector3(-35f, 0f, 0f));
            Prim(PrimitiveType.Cube, "ScarfTail", body, new Vector3(0.12f, 0.02f, 0.52f), new Vector3(0.1f, 0.3f, 0.04f), Mat("BulbRed"), new Vector3(10f, 0f, 15f));

            Transform head = Empty("Head", body, new Vector3(0f, 0.28f, 0.5f)).transform;
            Prim(PrimitiveType.Capsule, "Neck", head, new Vector3(0f, 0.08f, 0.02f), new Vector3(0.26f, 0.2f, 0.26f), Mat("Fur"), new Vector3(-25f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "Skull", head, new Vector3(0f, 0.32f, 0.12f), new Vector3(0.44f, 0.42f, 0.5f), Mat("Fur"));
            Prim(PrimitiveType.Sphere, "Snout", head, new Vector3(0f, 0.25f, 0.36f), new Vector3(0.3f, 0.25f, 0.32f), Mat("FurLight"));
            GameObject nose = Prim(PrimitiveType.Sphere, "RedNose", head, new Vector3(0f, 0.28f, 0.53f), Vector3.one * 0.18f, Mat("Nose"));
            Prim(PrimitiveType.Sphere, "EyeL", head, new Vector3(-0.13f, 0.42f, 0.31f), Vector3.one * 0.085f, Mat("Black"));
            Prim(PrimitiveType.Sphere, "EyeR", head, new Vector3(0.13f, 0.42f, 0.31f), Vector3.one * 0.085f, Mat("Black"));
            Prim(PrimitiveType.Sphere, "ShineL", head, new Vector3(-0.115f, 0.44f, 0.345f), Vector3.one * 0.03f, Mat("White"));
            Prim(PrimitiveType.Sphere, "ShineR", head, new Vector3(0.145f, 0.44f, 0.345f), Vector3.one * 0.03f, Mat("White"));
            Prim(PrimitiveType.Sphere, "EarL", head, new Vector3(-0.22f, 0.48f, 0.05f), new Vector3(0.08f, 0.17f, 0.06f), Mat("Fur"), new Vector3(0f, 0f, 45f));
            Prim(PrimitiveType.Sphere, "EarR", head, new Vector3(0.22f, 0.48f, 0.05f), new Vector3(0.08f, 0.17f, 0.06f), Mat("Fur"), new Vector3(0f, 0f, -45f));
            for (int side = -1; side <= 1; side += 2)
            {
                string s = side < 0 ? "L" : "R";
                Prim(PrimitiveType.Cylinder, "Antler" + s, head, new Vector3(0.12f * side, 0.62f, 0.05f), new Vector3(0.05f, 0.18f, 0.05f), Mat("Antler"), new Vector3(-10f, 0f, -25f * side));
                Prim(PrimitiveType.Cylinder, "AntlerTine" + s + "1", head, new Vector3(0.22f * side, 0.8f, 0.0f), new Vector3(0.04f, 0.12f, 0.04f), Mat("Antler"), new Vector3(0f, 0f, -60f * side));
                Prim(PrimitiveType.Cylinder, "AntlerTine" + s + "2", head, new Vector3(0.16f * side, 0.84f, 0.13f), new Vector3(0.04f, 0.1f, 0.04f), Mat("Antler"), new Vector3(40f, 0f, -15f * side));
            }

            var lightGo = Empty("NoseLight", nose.transform.parent, nose.transform.localPosition + new Vector3(0f, 0f, 0.15f));
            var noseLight = lightGo.AddComponent<Light>();
            noseLight.type = LightType.Point;
            noseLight.color = new Color(1f, 0.15f, 0.1f);
            noseLight.range = 3.2f;
            noseLight.intensity = 1.2f;
            noseLight.shadows = LightShadows.None;

            Transform tail = Empty("Tail", body, new Vector3(0f, 0.15f, -0.56f)).transform;
            Prim(PrimitiveType.Sphere, "TailTuft", tail, new Vector3(0f, 0.06f, -0.05f), new Vector3(0.16f, 0.2f, 0.14f), Mat("White"));

            Transform[] legs = new Transform[4];
            Vector3[] hips = { new Vector3(-0.17f, -0.1f, 0.34f), new Vector3(0.17f, -0.1f, 0.34f), new Vector3(-0.17f, -0.1f, -0.34f), new Vector3(0.17f, -0.1f, -0.34f) };
            string[] legNames = { "LegFrontLeft", "LegFrontRight", "LegBackLeft", "LegBackRight" };
            for (int i = 0; i < 4; i++)
            {
                legs[i] = Empty(legNames[i], body, hips[i]).transform;
                Prim(PrimitiveType.Cylinder, "Leg", legs[i], new Vector3(0f, -0.33f, 0f), new Vector3(0.13f, 0.33f, 0.13f), Mat("Fur"));
                Prim(PrimitiveType.Cylinder, "Hoof", legs[i], new Vector3(0f, -0.68f, 0f), new Vector3(0.15f, 0.05f, 0.15f), Mat("DarkWood"));
            }

            var visuals = root.AddComponent<RudolphVisuals>();
            Wire(visuals,
                ("modelRoot", model), ("body", body), ("head", head),
                ("legFrontLeft", legs[0]), ("legFrontRight", legs[1]), ("legBackLeft", legs[2]), ("legBackRight", legs[3]),
                ("tail", tail), ("noseLight", noseLight));

            if (playable)
            {
                var controller = root.AddComponent<CharacterController>();
                controller.height = 1.4f;
                controller.radius = 0.42f;
                controller.center = new Vector3(0f, 0.72f, 0f);
                controller.slopeLimit = 50f;
                controller.stepOffset = 0.35f;
                controller.skinWidth = 0.05f;
                controller.minMoveDistance = 0f;
                var rudolph = root.AddComponent<RudolphController>();
                Wire(rudolph, ("visuals", visuals));
                root.tag = "Player";
                SetLayerRecursively(root, PlayerLayer);
            }
            return root;
        }

        private static GameObject BuildSanta(bool playable)
        {
            var root = new GameObject(playable ? "Santa" : "SantaDisplay");
            Transform model = Empty("Model", root.transform).transform;
            Transform body = Empty("Body", model, new Vector3(0f, 1.0f, 0f)).transform;

            Prim(PrimitiveType.Sphere, "Belly", body, new Vector3(0f, 0.15f, 0f), new Vector3(1.0f, 1.05f, 0.9f), Mat("SantaRed"));
            Prim(PrimitiveType.Cube, "CoatTrim", body, new Vector3(0f, 0.12f, 0.43f), new Vector3(0.14f, 0.85f, 0.08f), Mat("White"), new Vector3(-6f, 0f, 0f));
            Prim(PrimitiveType.Cylinder, "Belt", body, new Vector3(0f, -0.02f, 0f), new Vector3(0.98f, 0.08f, 0.88f), Mat("Black"));
            Prim(PrimitiveType.Cube, "Buckle", body, new Vector3(0f, -0.02f, 0.45f), new Vector3(0.22f, 0.17f, 0.05f), Mat("Gold"));
            Prim(PrimitiveType.Cylinder, "HemTrim", body, new Vector3(0f, -0.32f, 0f), new Vector3(0.9f, 0.07f, 0.82f), Mat("White"));
            Prim(PrimitiveType.Sphere, "Sack", body, new Vector3(0f, 0.35f, -0.55f), new Vector3(0.75f, 0.85f, 0.55f), Mat("Sack"), new Vector3(10f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "SackTie", body, new Vector3(0f, 0.8f, -0.62f), new Vector3(0.22f, 0.15f, 0.22f), Mat("Sack"));

            Prim(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 0.85f, 0.02f), Vector3.one * 0.52f, Mat("Skin"));
            Prim(PrimitiveType.Sphere, "Beard", body, new Vector3(0f, 0.68f, 0.13f), new Vector3(0.55f, 0.52f, 0.44f), Mat("White"));
            Prim(PrimitiveType.Capsule, "Moustache", body, new Vector3(0f, 0.8f, 0.26f), new Vector3(0.11f, 0.2f, 0.11f), Mat("White"), new Vector3(0f, 0f, 90f));
            Prim(PrimitiveType.Sphere, "Nose", body, new Vector3(0f, 0.87f, 0.27f), Vector3.one * 0.1f, Mat("Skin"));
            Prim(PrimitiveType.Sphere, "EyeL", body, new Vector3(-0.09f, 0.95f, 0.22f), Vector3.one * 0.06f, Mat("Black"));
            Prim(PrimitiveType.Sphere, "EyeR", body, new Vector3(0.09f, 0.95f, 0.22f), Vector3.one * 0.06f, Mat("Black"));
            Prim(PrimitiveType.Cube, "BrowL", body, new Vector3(-0.1f, 1.02f, 0.22f), new Vector3(0.12f, 0.03f, 0.03f), Mat("White"), new Vector3(0f, 0f, -12f));
            Prim(PrimitiveType.Cube, "BrowR", body, new Vector3(0.1f, 1.02f, 0.22f), new Vector3(0.12f, 0.03f, 0.03f), Mat("White"), new Vector3(0f, 0f, 12f));

            Transform hat = Empty("Hat", body, new Vector3(0f, 1.05f, 0f)).transform;
            Prim(PrimitiveType.Cylinder, "Brim", hat, Vector3.zero, new Vector3(0.56f, 0.06f, 0.56f), Mat("White"));
            MeshObject("HatCone", hat, GetMesh("Cone"), Mat("SantaRed"), new Vector3(0f, 0.03f, 0f), new Vector3(0.5f, 0.6f, 0.5f));
            Prim(PrimitiveType.Sphere, "Pompom", hat, new Vector3(0f, 0.63f, 0f), Vector3.one * 0.16f, Mat("White"));

            Transform[] arms = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                arms[i] = Empty(i == 0 ? "ArmLeft" : "ArmRight", body, new Vector3(0.48f * side, 0.45f, 0f)).transform;
                Prim(PrimitiveType.Capsule, "Sleeve", arms[i], new Vector3(0f, -0.3f, 0f), new Vector3(0.22f, 0.32f, 0.22f), Mat("SantaRed"));
                Prim(PrimitiveType.Cylinder, "Cuff", arms[i], new Vector3(0f, -0.56f, 0f), new Vector3(0.24f, 0.05f, 0.24f), Mat("White"));
                Prim(PrimitiveType.Sphere, "Mitten", arms[i], new Vector3(0f, -0.68f, 0f), Vector3.one * 0.19f, Mat("Black"));
            }

            Transform[] legs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                legs[i] = Empty(i == 0 ? "LegLeft" : "LegRight", model, new Vector3(0.22f * side, 0.66f, 0f)).transform;
                Prim(PrimitiveType.Capsule, "Trousers", legs[i], new Vector3(0f, -0.26f, 0f), new Vector3(0.26f, 0.3f, 0.26f), Mat("SantaRed"));
                Prim(PrimitiveType.Cube, "Boot", legs[i], new Vector3(0f, -0.58f, 0.07f), new Vector3(0.27f, 0.17f, 0.38f), Mat("Black"));
            }

            var visuals = root.AddComponent<SantaVisuals>();
            Wire(visuals, ("modelRoot", model), ("body", body), ("legLeft", legs[0]), ("legRight", legs[1]),
                ("armLeft", arms[0]), ("armRight", arms[1]), ("hat", hat));

            if (playable)
            {
                var chaser = root.AddComponent<SantaChaser>();
                Wire(chaser, ("visuals", visuals), ("throwHand", arms[1].Find("Mitten")));
            }
            return root;
        }

        // ------------------------------------------------------------------ collectibles & effects

        private static GameObject BuildBell()
        {
            var root = new GameObject("GoldenBell");
            var collider = root.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.radius = 0.8f;
            Transform visual = Empty("Visual", root.transform).transform;
            MeshObject("BellBody", visual, GetMesh("Bell"), Mat("Gold"), new Vector3(0f, -0.3f, 0f), new Vector3(0.6f, 0.62f, 0.6f));
            Prim(PrimitiveType.Sphere, "Clapper", visual, new Vector3(0f, -0.32f, 0f), Vector3.one * 0.16f, Mat("Gold"));
            Prim(PrimitiveType.Sphere, "Knob", visual, new Vector3(0f, 0.3f, 0f), Vector3.one * 0.1f, Mat("Gold"));
            Prim(PrimitiveType.Sphere, "BowL", visual, new Vector3(-0.1f, 0.3f, 0f), new Vector3(0.14f, 0.09f, 0.06f), Mat("BulbRed"), new Vector3(0f, 0f, 20f));
            Prim(PrimitiveType.Sphere, "BowR", visual, new Vector3(0.1f, 0.3f, 0f), new Vector3(0.14f, 0.09f, 0.06f), Mat("BulbRed"), new Vector3(0f, 0f, -20f));
            var collectible = root.AddComponent<Collectible>();
            Wire(collectible, ("visual", visual), ("collectEffectPrefab", sparklePrefab));
            return root;
        }

        private static GameObject BuildBurst(string name, string material, int count, float minSpeed, float maxSpeed, float lifetime,
            float minSize, float maxSize, float gravity)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = name != "SnowPoof";
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count * 2;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Mat(material);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return go;
        }

        private static GameObject BuildConfetti()
        {
            GameObject go = BuildBurst("Confetti", "ConfettiParticle", 160, 7f, 14f, 3.5f, 0.15f, 0.3f, 0.8f);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.2f, 0.2f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.33f),
                        new GradientColorKey(new Color(0.2f, 0.9f, 0.4f), 0.66f), new GradientColorKey(new Color(0.3f, 0.6f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 30f;
            shape.radius = 0.5f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            return go;
        }

        private static GameObject BuildSnowfall()
        {
            var go = new GameObject("Snowfall");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = 9f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4000;
            var emission = ps.emission;
            emission.rateOverTime = 380f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(80f, 1f, 80f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            velocity.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.4f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.3f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Mat("SnowflakeParticle");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.AddComponent<FollowTargetXZ>();
            return go;
        }

        // ------------------------------------------------------------------ environment props

        private static GameObject BuildPineTree()
        {
            var root = new GameObject("PineTree");
            Prim(PrimitiveType.Cylinder, "Trunk", root.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.38f, 0.6f, 0.38f), Mat("DarkWood"));
            MeshObject("Foliage1", root.transform, GetMesh("Cone"), Mat("PineDark"), new Vector3(0f, 0.9f, 0f), new Vector3(2.7f, 2.2f, 2.7f));
            MeshObject("Foliage2", root.transform, GetMesh("Cone"), Mat("Pine"), new Vector3(0f, 2.0f, 0f), new Vector3(2.1f, 1.9f, 2.1f), new Vector3(0f, 18f, 0f));
            MeshObject("Foliage3", root.transform, GetMesh("Cone"), Mat("Pine"), new Vector3(0f, 3.0f, 0f), new Vector3(1.45f, 1.6f, 1.45f), new Vector3(0f, 36f, 0f));
            MeshObject("SnowCap", root.transform, GetMesh("Cone"), Mat("Snow"), new Vector3(0f, 3.75f, 0f), new Vector3(0.78f, 0.9f, 0.78f), new Vector3(0f, 9f, 0f));
            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1.5f, 0f);
            collider.radius = 0.55f;
            collider.height = 3f;
            SetLayerRecursively(root, DecorLayer);
            return root;
        }

        private static GameObject BuildChristmasTree()
        {
            var root = new GameObject("ChristmasTree");
            Prim(PrimitiveType.Cylinder, "Trunk", root.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.9f, 0.8f, 0.9f), Mat("DarkWood"));
            float[] heights = { 1.2f, 3.0f, 4.6f, 6.1f, 7.4f };
            float[] radii = { 6.0f, 4.9f, 3.9f, 2.9f, 1.9f };
            for (int i = 0; i < heights.Length; i++)
                MeshObject("Tier" + i, root.transform, GetMesh("Cone"), Mat(i % 2 == 0 ? "PineDark" : "Pine"),
                    new Vector3(0f, heights[i], 0f), new Vector3(radii[i], 2.6f, radii[i]), new Vector3(0f, i * 17f, 0f));

            Transform lights = Empty("Ornaments", root.transform).transform;
            var rng = new System.Random(5);
            for (int i = 0; i < heights.Length; i++)
            {
                int count = 10 - i * 2 + 3;
                for (int k = 0; k < count; k++)
                {
                    float angle = (k + (float)rng.NextDouble() * 0.4f) / count * Mathf.PI * 2f;
                    float r = radii[i] * 0.5f * 0.75f;
                    Vector3 p = new Vector3(Mathf.Cos(angle) * r, heights[i] + 0.65f, Mathf.Sin(angle) * r);
                    Prim(PrimitiveType.Sphere, "Ornament", lights, p, Vector3.one * 0.34f, Mat(BulbMaterials[(i + k) % 4]));
                }
            }
            lights.gameObject.AddComponent<TwinkleLights>();

            GameObject star = MeshObject("Star", root.transform, GetMesh("Star"), Mat("BulbGold"), new Vector3(0f, 10.45f, 0f), Vector3.one * 1.9f);
            Wire(star.AddComponent<SpinBob>(), ("bobHeight", 0f));
            var starLight = Empty("StarLight", root.transform, new Vector3(0f, 10.3f, 0f)).AddComponent<Light>();
            starLight.type = LightType.Point;
            starLight.color = new Color(1f, 0.85f, 0.4f);
            starLight.range = 14f;
            starLight.intensity = 3f;

            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 4f, 0f);
            collider.radius = 2.4f;
            collider.height = 8f;
            return root;
        }

        private static GameObject BuildLamp()
        {
            var root = new GameObject("StreetLamp");
            Prim(PrimitiveType.Cylinder, "Post", root.transform, new Vector3(0f, 1.6f, 0f), new Vector3(0.14f, 1.6f, 0.14f), Mat("Metal"));
            Prim(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.35f, 0.15f, 0.35f), Mat("Metal"));
            Prim(PrimitiveType.Cube, "Lantern", root.transform, new Vector3(0f, 3.35f, 0f), new Vector3(0.42f, 0.55f, 0.42f), Mat("LampGlow"));
            MeshObject("Cap", root.transform, GetMesh("Cone"), Mat("Metal"), new Vector3(0f, 3.62f, 0f), new Vector3(0.7f, 0.4f, 0.7f));
            Prim(PrimitiveType.Sphere, "SnowCap", root.transform, new Vector3(0f, 3.9f, 0f), new Vector3(0.3f, 0.12f, 0.3f), Mat("Snow"));
            Prim(PrimitiveType.Cube, "Bow", root.transform, new Vector3(0f, 2.6f, 0.1f), new Vector3(0.3f, 0.22f, 0.06f), Mat("BulbRed"));
            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1.8f, 0f);
            collider.radius = 0.2f;
            collider.height = 3.6f;
            SetLayerRecursively(root, DecorLayer);
            return root;
        }

        private static GameObject BuildSnowman()
        {
            var root = new GameObject("Snowman");
            Prim(PrimitiveType.Sphere, "Base", root.transform, new Vector3(0f, 0.55f, 0f), Vector3.one * 1.2f, Mat("Snow"));
            Prim(PrimitiveType.Sphere, "Middle", root.transform, new Vector3(0f, 1.4f, 0f), Vector3.one * 0.88f, Mat("Snow"));
            Prim(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 2.05f, 0f), Vector3.one * 0.62f, Mat("Snow"));
            MeshObject("Carrot", root.transform, GetMesh("Cone"), Mat("Carrot"), new Vector3(0f, 2.05f, 0.28f), new Vector3(0.1f, 0.35f, 0.1f), new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "EyeL", root.transform, new Vector3(-0.11f, 2.15f, 0.27f), Vector3.one * 0.07f, Mat("Black"));
            Prim(PrimitiveType.Sphere, "EyeR", root.transform, new Vector3(0.11f, 2.15f, 0.27f), Vector3.one * 0.07f, Mat("Black"));
            Prim(PrimitiveType.Cylinder, "HatBrim", root.transform, new Vector3(0f, 2.33f, 0f), new Vector3(0.55f, 0.03f, 0.55f), Mat("Black"));
            Prim(PrimitiveType.Cylinder, "HatTop", root.transform, new Vector3(0f, 2.55f, 0f), new Vector3(0.36f, 0.22f, 0.36f), Mat("Black"));
            Prim(PrimitiveType.Cylinder, "Scarf", root.transform, new Vector3(0f, 1.78f, 0f), new Vector3(0.62f, 0.07f, 0.62f), Mat("BulbRed"));
            Prim(PrimitiveType.Sphere, "Button1", root.transform, new Vector3(0f, 1.5f, 0.42f), Vector3.one * 0.08f, Mat("Black"));
            Prim(PrimitiveType.Sphere, "Button2", root.transform, new Vector3(0f, 1.28f, 0.43f), Vector3.one * 0.08f, Mat("Black"));
            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1.15f, 0f);
            collider.radius = 0.6f;
            collider.height = 2.4f;
            SetLayerRecursively(root, DecorLayer);
            return root;
        }

        private static GameObject BuildCandyCane()
        {
            var root = new GameObject("CandyCane");
            for (int i = 0; i < 8; i++)
                Prim(PrimitiveType.Cylinder, "Stripe" + i, root.transform, new Vector3(0f, 0.15f + i * 0.3f, 0f), new Vector3(0.22f, 0.15f, 0.22f),
                    Mat(i % 2 == 0 ? "CandyRed" : "CandyWhite"));
            for (int i = 0; i < 5; i++)
            {
                float a = i / 4f * Mathf.PI;
                Vector3 p = new Vector3(0.28f - Mathf.Cos(a) * 0.28f, 2.4f + Mathf.Sin(a) * 0.3f, 0f);
                Prim(PrimitiveType.Sphere, "Hook" + i, root.transform, p, Vector3.one * 0.24f, Mat(i % 2 == 0 ? "CandyRed" : "CandyWhite"));
            }
            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1.3f, 0f);
            collider.radius = 0.13f;
            collider.height = 2.6f;
            SetLayerRecursively(root, DecorLayer);
            return root;
        }

        private static GameObject BuildRock()
        {
            var root = new GameObject("Rock");
            GameObject visual = MeshObject("RockMesh", root.transform, GetMesh("Rock"), Mat("Rock"), new Vector3(0f, 0.35f, 0f), new Vector3(1.8f, 1.2f, 1.5f));
            MeshObject("SnowTop", root.transform, GetMesh("Rock"), Mat("Snow"), new Vector3(0f, 0.72f, 0f), new Vector3(1.4f, 0.45f, 1.15f), new Vector3(0f, 40f, 0f));
            var collider = visual.AddComponent<MeshCollider>();
            collider.sharedMesh = GetMesh("Rock");
            collider.convex = true;
            return root;
        }

        private static GameObject BuildCabin(string wallMaterial)
        {
            var root = new GameObject(wallMaterial.Replace("Cabin", "Cabin_"));
            Prim(PrimitiveType.Cube, "Walls", root.transform, new Vector3(0f, 1.6f, 0f), new Vector3(6f, 3.2f, 5f), Mat(wallMaterial), default, true);
            Prim(PrimitiveType.Cube, "Foundation", root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(6.3f, 0.3f, 5.3f), Mat("Stone"));
            MeshObject("Roof", root.transform, GetMesh("Prism"), Mat("Roof"), new Vector3(0f, 3.15f, 0f), new Vector3(7f, 2.1f, 5.9f), new Vector3(0f, 90f, 0f));
            Prim(PrimitiveType.Cube, "Door", root.transform, new Vector3(0f, 1.0f, 2.52f), new Vector3(1.15f, 2f, 0.06f), Mat("DarkWood"));
            Prim(PrimitiveType.Cylinder, "Wreath", root.transform, new Vector3(0f, 1.6f, 2.58f), new Vector3(0.55f, 0.03f, 0.55f), Mat("Pine"), new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Cube, "WindowL", root.transform, new Vector3(-1.9f, 1.7f, 2.52f), new Vector3(1f, 0.85f, 0.06f), Mat("WindowGlow"));
            Prim(PrimitiveType.Cube, "WindowR", root.transform, new Vector3(1.9f, 1.7f, 2.52f), new Vector3(1f, 0.85f, 0.06f), Mat("WindowGlow"));
            Prim(PrimitiveType.Cube, "WindowSide", root.transform, new Vector3(3.02f, 1.7f, 0f), new Vector3(0.06f, 0.85f, 1.1f), Mat("WindowGlow"));
            Prim(PrimitiveType.Cube, "WindowSide2", root.transform, new Vector3(-3.02f, 1.7f, 0f), new Vector3(0.06f, 0.85f, 1.1f), Mat("WindowGlow"));
            Prim(PrimitiveType.Cube, "Chimney", root.transform, new Vector3(1.8f, 4.4f, -1.1f), new Vector3(0.65f, 1.6f, 0.65f), Mat("Stone"));
            Prim(PrimitiveType.Cube, "ChimneySnow", root.transform, new Vector3(1.8f, 5.24f, -1.1f), new Vector3(0.75f, 0.12f, 0.75f), Mat("Snow"));

            Transform garland = Empty("Garland", root.transform).transform;
            for (int i = 0; i < 11; i++)
            {
                float x = -3.2f + i * 0.64f;
                float sag = Mathf.Sin(i / 10f * Mathf.PI) * 0.15f;
                Prim(PrimitiveType.Sphere, "Bulb" + i, garland, new Vector3(x, 3.05f - sag, 2.75f), Vector3.one * 0.17f, Mat(BulbMaterials[i % 4]));
            }
            garland.gameObject.AddComponent<TwinkleLights>();
            return root;
        }

        private static GameObject BuildPresent(string material)
        {
            var root = new GameObject(material.Replace("Present", "Present_"));
            Prim(PrimitiveType.Cube, "Box", root.transform, new Vector3(0f, 0.5f, 0f), Vector3.one, Mat(material), default, true);
            Prim(PrimitiveType.Cube, "RibbonA", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.02f, 1.02f, 0.16f), Mat("Ribbon"));
            Prim(PrimitiveType.Cube, "RibbonB", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.16f, 1.02f, 1.02f), Mat("Ribbon"));
            Prim(PrimitiveType.Sphere, "BowL", root.transform, new Vector3(-0.13f, 1.05f, 0f), new Vector3(0.25f, 0.14f, 0.14f), Mat("Ribbon"), new Vector3(0f, 0f, 25f));
            Prim(PrimitiveType.Sphere, "BowR", root.transform, new Vector3(0.13f, 1.05f, 0f), new Vector3(0.25f, 0.14f, 0.14f), Mat("Ribbon"), new Vector3(0f, 0f, -25f));
            return root;
        }

        /// <summary>Upward puffs of steam/smoke: a looping emitter (chimney smoke) or one played on demand (vent blast).</summary>
        private static GameObject BuildSteam(string name, float rate, float speed, float lifetime, bool playOnAwake)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.prewarm = playOnAwake;
            main.playOnAwake = playOnAwake;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed);
            main.startSize = playOnAwake ? new ParticleSystem.MinMaxCurve(0.8f, 1.5f) : new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startColor = playOnAwake ? new Color(0.75f, 0.75f, 0.8f, 0.55f) : new Color(1f, 1f, 1f, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            main.gravityModifier = -0.05f;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = playOnAwake ? 8f : 12f;
            shape.radius = playOnAwake ? 0.4f : 0.45f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(fade);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Mat("PoofParticle");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        /// <summary>Present Santa lobs at Rudolph: the root sits at the landing spot (warning ring), the projectile flies to it.</summary>
        private static GameObject BuildThrownPresent()
        {
            var root = new GameObject("ThrownPresent");
            Transform projectile = Empty("Projectile", root.transform, new Vector3(0f, 0.4f, 0f)).transform;
            Prim(PrimitiveType.Cube, "Box", projectile, Vector3.zero, Vector3.one * 0.6f, Mat("PresentGreen"));
            Prim(PrimitiveType.Cube, "RibbonA", projectile, Vector3.zero, new Vector3(0.62f, 0.62f, 0.1f), Mat("Ribbon"));
            Prim(PrimitiveType.Cube, "RibbonB", projectile, Vector3.zero, new Vector3(0.1f, 0.62f, 0.62f), Mat("Ribbon"));
            Prim(PrimitiveType.Sphere, "Bow", projectile, new Vector3(0f, 0.34f, 0f), new Vector3(0.26f, 0.12f, 0.14f), Mat("BulbRed"));
            GameObject ring = Prim(PrimitiveType.Cylinder, "WarningRing", root.transform, new Vector3(0f, 0.06f, 0f), new Vector3(3.2f, 0.015f, 3.2f), Mat("FlagRed"));
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var poof = (GameObject)PrefabUtility.InstantiatePrefab(poofPrefab, root.transform);
            poof.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var poofMain = poof.GetComponent<ParticleSystem>().main;
            var gift = new Gradient();
            gift.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.3f, 0.3f), 0f), new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0.5f), new GradientColorKey(new Color(0.4f, 1f, 0.5f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            poofMain.startColor = new ParticleSystem.MinMaxGradient(gift) { mode = ParticleSystemGradientMode.RandomColor };
            Wire(root.AddComponent<ThrownPresent>(), ("projectile", projectile), ("warningRing", ring.transform),
                ("impactEffect", poof.GetComponent<ParticleSystem>()), ("impactRadius", 1.6f));
            SetLayerRecursively(root, 2); // Ignore Raycast: never blocks the camera or Santa's landing probes
            return root;
        }

        /// <summary>
        /// Santa's candy-cane hook: a small striped cane (pointing along +Z, curl at the front), a rope stretched
        /// back to Santa's hand, and a flat red warning strip on the ground. <see cref="CandyCaneHook"/> positions all three.
        /// </summary>
        private static GameObject BuildCandyCaneHook()
        {
            var root = new GameObject("CandyCaneHook");
            Transform head = Empty("Head", root.transform).transform;
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Cylinder, "Stripe" + i, head, new Vector3(0f, 0f, -0.6f + i * 0.18f), new Vector3(0.13f, 0.09f, 0.13f),
                    Mat(i % 2 == 0 ? "CandyRed" : "CandyWhite"), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Deg2Rad * (-90f + i * 48f);
                Vector3 p = new Vector3(0f, 0.17f + Mathf.Sin(a) * 0.17f, 0.3f + Mathf.Cos(a) * 0.17f);
                Prim(PrimitiveType.Sphere, "Curl" + i, head, p, Vector3.one * 0.15f, Mat(i % 2 == 0 ? "CandyRed" : "CandyWhite"));
            }
            GameObject rope = Prim(PrimitiveType.Cube, "Rope", root.transform, Vector3.zero, new Vector3(0.045f, 0.045f, 1f), Mat("CandyRed"));
            rope.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObject line = Prim(PrimitiveType.Cube, "WarningLine", root.transform, Vector3.zero, new Vector3(0.9f, 0.02f, 1f), Mat("FlagRed"));
            line.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Wire(root.AddComponent<CandyCaneHook>(), ("head", head), ("rope", rope.transform), ("warningLine", line.transform));
            SetLayerRecursively(root, 2); // Ignore Raycast: never blocks the camera or Santa's probes
            return root;
        }

        /// <summary>Gantry with a giant candy-cane toy hammer swinging across a 2.4 m catwalk (head ~1.4 m above the walkway).</summary>
        private static GameObject BuildHammer()
        {
            var root = new GameObject("SwingingHammer");
            const float pivotHeight = 7f;
            for (int side = -1; side <= 1; side += 2)
                Prim(PrimitiveType.Cylinder, "GantryPost", root.transform, new Vector3(3.6f * side, (pivotHeight - 30f) * 0.5f, 0f), new Vector3(0.35f, (pivotHeight + 30f) * 0.5f, 0.35f), Mat("Metal"));
            Prim(PrimitiveType.Cube, "GantryBeam", root.transform, new Vector3(0f, pivotHeight + 0.2f, 0f), new Vector3(7.6f, 0.4f, 0.5f), Mat("Metal"));
            Prim(PrimitiveType.Cube, "GantrySnow", root.transform, new Vector3(0f, pivotHeight + 0.45f, 0f), new Vector3(7.4f, 0.1f, 0.45f), Mat("Snow"));
            Prim(PrimitiveType.Cylinder, "Axle", root.transform, new Vector3(0f, pivotHeight, 0f), new Vector3(0.3f, 0.35f, 0.3f), Mat("Gold"), new Vector3(90f, 0f, 0f));

            Transform pivot = Empty("Pivot", root.transform, new Vector3(0f, pivotHeight, 0f)).transform;
            const float armLength = 5.6f;
            for (int i = 0; i < 9; i++)
                Prim(PrimitiveType.Cylinder, "Stripe" + i, pivot, new Vector3(0f, -0.3f - i * 0.56f, 0f), new Vector3(0.24f, 0.28f, 0.24f), Mat(i % 2 == 0 ? "CandyRed" : "CandyWhite"));
            Transform head = Empty("Head", pivot, new Vector3(0f, -armLength, 0f)).transform;
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Cylinder, "HeadStripe" + i, head, new Vector3(-0.96f + i * 0.48f, 0f, 0f), new Vector3(1.25f, 0.24f, 1.25f),
                    Mat(i % 2 == 0 ? "CandyRed" : "CandyWhite"), new Vector3(0f, 0f, 90f));
            Prim(PrimitiveType.Sphere, "CapL", head, new Vector3(-1.2f, 0f, 0f), new Vector3(0.5f, 1.1f, 1.1f), Mat("Gold"));
            Prim(PrimitiveType.Sphere, "CapR", head, new Vector3(1.2f, 0f, 0f), new Vector3(0.5f, 1.1f, 1.1f), Mat("Gold"));

            Wire(root.AddComponent<SwingingHammer>(), ("pivot", pivot), ("head", head), ("hitRadius", 1.0f));
            SetLayerRecursively(root, DecorLayer);
            return root;
        }

        private static GameObject BuildSteamVent()
        {
            var root = new GameObject("SteamVent");
            Prim(PrimitiveType.Cylinder, "Rim", root.transform, new Vector3(0f, 0.06f, 0f), new Vector3(2.3f, 0.06f, 2.3f), Mat("Metal"));
            GameObject glow = Prim(PrimitiveType.Cylinder, "Grate", root.transform, new Vector3(0f, 0.09f, 0f), new Vector3(1.8f, 0.05f, 1.8f), Mat("VentGlow"));
            for (int i = -2; i <= 2; i++)
                Prim(PrimitiveType.Cube, "Bar", root.transform, new Vector3(i * 0.32f, 0.15f, 0f), new Vector3(0.07f, 0.05f, 1.6f), Mat("Metal"));
            var steam = (GameObject)PrefabUtility.InstantiatePrefab(steamPrefab, root.transform);
            steam.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            Wire(root.AddComponent<SteamVent>(), ("warningGlow", glow.GetComponent<Renderer>()), ("steamEffect", steam.GetComponent<ParticleSystem>()));
            SetLayerRecursively(root, DecorLayer);
            return root;
        }

        private static GameObject BuildSnowHazard()
        {
            var root = new GameObject("FallingSnowHazard");
            const float dropHeight = 6.5f;

            Transform tree = Empty("OverhangTree", root.transform, new Vector3(-3.4f, 0f, 0f)).transform;
            Prim(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0f, 3.6f, 0f), new Vector3(0.5f, 3.6f, 0.5f), Mat("DarkWood"), default, true);
            MeshObject("Foliage1", tree, GetMesh("Cone"), Mat("PineDark"), new Vector3(0f, 3.5f, 0f), new Vector3(3.2f, 3f, 3.2f));
            MeshObject("Foliage2", tree, GetMesh("Cone"), Mat("Pine"), new Vector3(0f, 5.5f, 0f), new Vector3(2.4f, 2.6f, 2.4f));
            MeshObject("SnowCap", tree, GetMesh("Cone"), Mat("Snow"), new Vector3(0f, 7.4f, 0f), new Vector3(1.1f, 1.2f, 1.1f));
            Prim(PrimitiveType.Cylinder, "Branch", root.transform, new Vector3(-1.6f, dropHeight + 0.55f, 0f), new Vector3(0.22f, 1.9f, 0.22f), Mat("DarkWood"), new Vector3(0f, 0f, 90f));
            MeshObject("BranchNeedles", root.transform, GetMesh("Cone"), Mat("Pine"), new Vector3(0f, dropHeight + 0.4f, 0f), new Vector3(2.2f, 0.9f, 2.2f));
            SetLayerRecursively(tree.gameObject, DecorLayer);

            GameObject clump = Prim(PrimitiveType.Sphere, "SnowClump", root.transform, new Vector3(0f, dropHeight, 0f), new Vector3(1.5f, 1.05f, 1.5f), Mat("Snow"));
            GameObject ring = Prim(PrimitiveType.Cylinder, "WarningRing", root.transform, new Vector3(0f, 0.06f, 0f), new Vector3(3.4f, 0.015f, 3.4f), Mat("Hazard"));
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var poof = (GameObject)PrefabUtility.InstantiatePrefab(poofPrefab, root.transform);
            poof.transform.localPosition = new Vector3(0f, 0.5f, 0f);

            var hazard = root.AddComponent<FallingSnowHazard>();
            Wire(hazard, ("snowClump", clump.transform), ("warningRing", ring.transform), ("impactEffect", poof.GetComponent<ParticleSystem>()),
                ("dropHeight", dropHeight), ("impactRadius", 1.7f));
            return root;
        }
    }
}
