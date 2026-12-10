using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RudolphGame.EditorTools
{
    /// <summary>Textures, materials, procedural low-poly meshes and the post-processing profile.</summary>
    public static partial class RudolphGameBuilder
    {
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        private static Texture2D softCircleTexture;
        private static Sprite vignetteSprite;
        private static Sprite whiteSprite;
        private static Sprite roundSprite;
        private static Sprite fadeSprite;
        private static Sprite frameSprite;
        private static Material skyboxMaterial;
        private static VolumeProfile volumeProfile;

        public static Material Mat(string name)
        {
            if (Materials.TryGetValue(name, out Material material)) return material;
            throw new Exception("Material not generated: " + name);
        }

        // ------------------------------------------------------------------ textures

        private static void CreateTextures()
        {
            softCircleTexture = WriteTexture("SoftCircle", 64, 64, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                float a = Mathf.Clamp01(1f - d);
                return new Color(1f, 1f, 1f, a * a);
            }, false);

            WriteTexture("Vignette", 256, 256, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 1.42f;
                float a = Mathf.SmoothStep(0.45f, 1f, d);
                return new Color(1f, 1f, 1f, a);
            }, true);
            vignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexturesFolder + "/Vignette.png");

            WriteTexture("White", 8, 8, (u, v) => Color.white, true);
            whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexturesFolder + "/White.png");

            // Horizontal fade (opaque on the left, transparent on the right) for the menu backdrop band.
            WriteTexture("FadeRight", 256, 4, (u, v) => new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0.45f, 1f, u)), true);
            fadeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexturesFolder + "/FadeRight.png");

            // 9-sliced rounded panel (filled) and a matching 3px frame drawn on top of it.
            const int size = 64;
            var border = new Vector4(20f, 20f, 20f, 20f);
            WriteTexture("PanelRound", size, size, (u, v) =>
            {
                float d = RoundedRectDistance(u * size, v * size, size, 14f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }, true, border);
            roundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexturesFolder + "/PanelRound.png");

            WriteTexture("PanelFrame", size, size, (u, v) =>
            {
                float d = RoundedRectDistance(u * size, v * size, size, 14f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + 3.5f));
            }, true, border);
            frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexturesFolder + "/PanelFrame.png");
        }

        /// <summary>Signed distance (pixels) to a size x size rounded rectangle with the given corner radius.</summary>
        private static float RoundedRectDistance(float x, float y, float size, float radius)
        {
            float half = size * 0.5f;
            float qx = Mathf.Abs(x - half) - (half - radius);
            float qy = Mathf.Abs(y - half) - (half - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static Texture2D WriteTexture(string name, int width, int height, Func<float, float, Color> pixel, bool sprite, Vector4 spriteBorder = default)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    texture.SetPixel(x, y, pixel((x + 0.5f) / width, (y + 0.5f) / height));
            texture.Apply();
            string path = $"{TexturesFolder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
            if (sprite) importer.spriteBorder = spriteBorder;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ materials

        private static void CreateMaterials()
        {
            Materials.Clear();

            // Terrain & environment
            Lit("Snow", new Color(0.9f, 0.92f, 0.97f), 0.18f);
            Lit("SnowBank", new Color(0.78f, 0.83f, 0.94f), 0.1f);
            Lit("DeepSnow", new Color(0.86f, 0.92f, 1f), 0.02f);
            Lit("Ice", new Color(0.55f, 0.82f, 0.97f), 0.93f, 0.05f, new Color(0.04f, 0.12f, 0.18f));
            Lit("Water", new Color(0.02f, 0.07f, 0.16f), 0.96f);
            Lit("Abyss", new Color(0.04f, 0.06f, 0.12f), 0.1f);
            Lit("Rock", new Color(0.42f, 0.45f, 0.53f), 0.12f);
            Lit("Stone", new Color(0.55f, 0.55f, 0.6f), 0.1f);
            Lit("Wood", new Color(0.62f, 0.4f, 0.22f), 0.15f);
            Lit("DarkWood", new Color(0.32f, 0.2f, 0.12f), 0.1f);
            Lit("Pine", new Color(0.13f, 0.45f, 0.27f), 0.1f);
            Lit("PineDark", new Color(0.07f, 0.32f, 0.2f), 0.1f);
            Lit("Hay", new Color(0.9f, 0.74f, 0.36f), 0.05f);
            Lit("Metal", new Color(0.16f, 0.17f, 0.2f), 0.5f, 0.6f);

            // Buildings & decorations
            Lit("CabinRed", new Color(0.62f, 0.2f, 0.16f), 0.15f);
            Lit("CabinBlue", new Color(0.24f, 0.38f, 0.58f), 0.15f);
            Lit("CabinGreen", new Color(0.2f, 0.45f, 0.32f), 0.15f);
            Lit("Roof", new Color(0.92f, 0.94f, 0.99f), 0.2f);
            Lit("WindowGlow", new Color(1f, 0.82f, 0.45f), 0.6f, 0f, new Color(2.2f, 1.25f, 0.35f));
            Lit("LampGlow", new Color(1f, 0.85f, 0.5f), 0.5f, 0f, new Color(2.8f, 1.8f, 0.55f));
            Lit("Gold", new Color(1f, 0.76f, 0.2f), 0.8f, 0.7f, new Color(0.55f, 0.36f, 0.04f));
            Lit("BulbRed", new Color(1f, 0.2f, 0.2f), 0.6f, 0f, new Color(2.6f, 0.12f, 0.08f));
            Lit("BulbGreen", new Color(0.3f, 1f, 0.4f), 0.6f, 0f, new Color(0.12f, 2.2f, 0.35f));
            Lit("BulbGold", new Color(1f, 0.85f, 0.3f), 0.6f, 0f, new Color(2.6f, 1.6f, 0.15f));
            Lit("BulbBlue", new Color(0.35f, 0.55f, 1f), 0.6f, 0f, new Color(0.2f, 0.55f, 3f));
            Lit("CandyRed", new Color(0.9f, 0.1f, 0.12f), 0.6f);
            Lit("CandyWhite", new Color(1f, 0.98f, 0.97f), 0.6f);
            Lit("PresentRed", new Color(0.85f, 0.15f, 0.18f), 0.3f);
            Lit("PresentGreen", new Color(0.15f, 0.6f, 0.3f), 0.3f);
            Lit("PresentBlue", new Color(0.2f, 0.4f, 0.85f), 0.3f);
            Lit("Ribbon", new Color(1f, 0.82f, 0.25f), 0.6f, 0.3f);
            Lit("Hazard", new Color(1f, 0.45f, 0.1f), 0.2f, 0f, new Color(2.5f, 0.8f, 0.1f));
            Lit("FlagRed", new Color(0.9f, 0.12f, 0.12f), 0.3f, 0f, new Color(0.8f, 0.05f, 0.05f));
            Lit("FlagGreen", new Color(0.2f, 0.95f, 0.35f), 0.3f, 0f, new Color(0.3f, 2.5f, 0.6f));
            Lit("FinishGlow", new Color(0.4f, 1f, 0.7f), 0.4f, 0f, new Color(1.2f, 4f, 2.4f));
            Lit("Carrot", new Color(1f, 0.5f, 0.1f), 0.3f);
            Lit("Scarf", new Color(0.15f, 0.55f, 0.3f), 0.2f);

            // Elf toy factory
            Lit("FactoryBrick", new Color(0.56f, 0.24f, 0.18f), 0.12f);
            Lit("FactoryTrim", new Color(0.86f, 0.8f, 0.68f), 0.2f);
            Lit("Conveyor", new Color(0.11f, 0.11f, 0.13f), 0.35f);
            Lit("ConveyorStripe", new Color(1f, 0.78f, 0.12f), 0.4f, 0f, new Color(0.5f, 0.32f, 0.02f));
            Lit("VentGlow", new Color(0.25f, 0.25f, 0.27f), 0.4f, 0f, new Color(0.01f, 0.004f, 0f));
            Lit("Banner", new Color(0.78f, 0.1f, 0.13f), 0.25f);

            // Characters
            Lit("Fur", new Color(0.62f, 0.39f, 0.21f), 0.2f);
            Lit("FurLight", new Color(0.86f, 0.72f, 0.54f), 0.2f);
            Lit("Antler", new Color(0.88f, 0.78f, 0.58f), 0.3f);
            Lit("Nose", new Color(0.9f, 0.03f, 0.02f), 0.85f, 0f, new Color(2.2f, 0.04f, 0.02f));
            Lit("Black", new Color(0.05f, 0.05f, 0.06f), 0.6f);
            Lit("White", new Color(0.98f, 0.98f, 0.98f), 0.2f);
            Lit("SantaRed", new Color(0.82f, 0.07f, 0.09f), 0.25f);
            Lit("Skin", new Color(1f, 0.79f, 0.68f), 0.3f);
            Lit("Sack", new Color(0.55f, 0.4f, 0.25f), 0.1f);

            // Particles
            Particle("SnowflakeParticle", new Color(1f, 1f, 1f, 0.9f), false);
            Particle("SparkleParticle", new Color(1f, 0.85f, 0.35f, 1f), true);
            Particle("PoofParticle", new Color(0.95f, 0.97f, 1f, 0.85f), false);
            Particle("ConfettiParticle", Color.white, false);

            // Sky
            string skyPath = MaterialsFolder + "/WinterSky.mat";
            skyboxMaterial = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyboxMaterial == null)
            {
                skyboxMaterial = new Material(skyShader);
                AssetDatabase.CreateAsset(skyboxMaterial, skyPath);
            }
            skyboxMaterial.shader = skyShader;
            skyboxMaterial.SetFloat("_SunSize", 0.045f);
            skyboxMaterial.SetFloat("_SunSizeConvergence", 4f);
            skyboxMaterial.SetFloat("_AtmosphereThickness", 1.0f);
            skyboxMaterial.SetColor("_SkyTint", new Color(0.5f, 0.56f, 0.82f));
            skyboxMaterial.SetColor("_GroundColor", new Color(0.7f, 0.72f, 0.82f));
            skyboxMaterial.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(skyboxMaterial);
        }

        private static Material Lit(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new Exception("URP Lit shader not found. Is URP the active pipeline?");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            Materials[name] = material;
            return material;
        }

        private static Material Particle(string name, Color color, bool additive)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) throw new Exception("URP particle shader not found.");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", softCircleTexture);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            Materials[name] = material;
            return material;
        }

        // ------------------------------------------------------------------ post-processing

        private static void CreateVolumeProfile()
        {
            string path = SettingsFolder + "/RudolphPostProcess.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(volumeProfile, path);

            var bloom = volumeProfile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.85f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.85f));

            var tonemapping = volumeProfile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var colors = volumeProfile.Add<ColorAdjustments>(true);
            colors.saturation.Override(18f);
            colors.contrast.Override(10f);
            colors.postExposure.Override(0.25f);

            var vignette = volumeProfile.Add<Vignette>(true);
            vignette.intensity.Override(0.26f);
            vignette.smoothness.Override(0.45f);

            foreach (VolumeComponent component in volumeProfile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, volumeProfile);
            }
            EditorUtility.SetDirty(volumeProfile);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ meshes

        private static void CreateMeshes()
        {
            Meshes.Clear();
            Meshes["Cone"] = SaveMesh(Lathe("Cone", new[] { new Vector2(0.5f, 0f), new Vector2(0f, 1f) }, 10), "Cone");
            Meshes["Bell"] = SaveMesh(Lathe("Bell", new[]
            {
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0.06f), new Vector2(0.4f, 0.16f), new Vector2(0.33f, 0.36f),
                new Vector2(0.3f, 0.6f), new Vector2(0.25f, 0.8f), new Vector2(0.14f, 0.92f), new Vector2(0f, 0.96f)
            }, 14), "Bell");
            Meshes["Prism"] = SaveMesh(Prism(), "Prism");
            Meshes["Rock"] = SaveMesh(Rock(), "Rock");
            Meshes["Star"] = SaveMesh(Star(), "Star");
        }

        public static Mesh GetMesh(string name) => Meshes[name];

        private static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{MeshesFolder}/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = name;
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Builds a flat-shaded mesh from a triangle list, orienting every face away from <paramref name="inside"/>.</summary>
        private static Mesh FlatMesh(string name, List<Vector3> triangles, Func<Vector3, Vector3> outwardAt)
        {
            var vertices = new List<Vector3>(triangles.Count);
            var normals = new List<Vector3>(triangles.Count);
            var indices = new List<int>(triangles.Count);
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-10f) continue;
                Vector3 centroid = (a + b + c) / 3f;
                if (Vector3.Dot(normal, outwardAt(centroid)) < 0f)
                {
                    (b, c) = (c, b);
                    normal = -normal;
                }
                normal.Normalize();
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                normals.Add(normal); normals.Add(normal); normals.Add(normal);
                indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Revolves a (radius, height) profile around the Y axis. Closed at the bottom.</summary>
        private static Mesh Lathe(string name, Vector2[] profile, int segments)
        {
            var triangles = new List<Vector3>();
            for (int s = 0; s < segments; s++)
            {
                float a0 = s * Mathf.PI * 2f / segments;
                float a1 = (s + 1) * Mathf.PI * 2f / segments;
                for (int p = 0; p < profile.Length - 1; p++)
                {
                    Vector3 p00 = Ring(profile[p], a0), p01 = Ring(profile[p], a1);
                    Vector3 p10 = Ring(profile[p + 1], a0), p11 = Ring(profile[p + 1], a1);
                    triangles.Add(p00); triangles.Add(p10); triangles.Add(p11);
                    triangles.Add(p00); triangles.Add(p11); triangles.Add(p01);
                }
                // bottom cap
                Vector3 centre = new Vector3(0f, profile[0].y, 0f);
                triangles.Add(centre); triangles.Add(Ring(profile[0], a0)); triangles.Add(Ring(profile[0], a1));
            }
            float bottom = profile[0].y;
            return FlatMesh(name, triangles, c =>
            {
                if (Mathf.Abs(c.y - bottom) < 0.0001f && new Vector2(c.x, c.z).magnitude < profile[0].x * 0.9f) return Vector3.down;
                return new Vector3(c.x, 0f, c.z);
            });
        }

        private static Vector3 Ring(Vector2 profilePoint, float angle) =>
            new Vector3(Mathf.Cos(angle) * profilePoint.x, profilePoint.y, Mathf.Sin(angle) * profilePoint.x);

        /// <summary>Triangular prism (roof): triangle in XY with base at y=0, extruded along Z from -0.5 to 0.5.</summary>
        private static Mesh Prism()
        {
            Vector3 a = new Vector3(-0.5f, 0f, -0.5f), b = new Vector3(0.5f, 0f, -0.5f), c = new Vector3(0f, 1f, -0.5f);
            Vector3 a2 = a + Vector3.forward, b2 = b + Vector3.forward, c2 = c + Vector3.forward;
            var t = new List<Vector3>
            {
                a, b, c, a2, c2, b2,
                a, a2, b2, a, b2, b,
                a, c, c2, a, c2, a2,
                b, b2, c2, b, c2, c
            };
            Vector3 centre = new Vector3(0f, 0.33f, 0f);
            return FlatMesh("Prism", t, p => p - centre);
        }

        /// <summary>Five-pointed star in the XY plane (outer radius 0.5) with faceted front/back apexes.</summary>
        private static Mesh Star()
        {
            var rim = new Vector3[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 0.5f : 0.21f;
                rim[i] = new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f);
            }
            Vector3 front = new Vector3(0f, 0f, 0.16f), back = new Vector3(0f, 0f, -0.16f);
            var t = new List<Vector3>();
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = rim[i], b = rim[(i + 1) % 10];
                t.Add(front); t.Add(a); t.Add(b);
                t.Add(back); t.Add(b); t.Add(a);
            }
            return FlatMesh("Star", t, p => p);
        }

        /// <summary>Low-poly rock: subdivided octahedron with deterministic jitter.</summary>
        private static Mesh Rock()
        {
            var rng = new System.Random(77);
            var jitter = new Dictionary<Vector3Int, Vector3>();
            Vector3 J(Vector3 v)
            {
                var key = Vector3Int.RoundToInt(v * 1000f);
                if (!jitter.TryGetValue(key, out Vector3 j))
                {
                    float s = 0.8f + (float)rng.NextDouble() * 0.35f;
                    j = v.normalized * 0.5f * s;
                    jitter[key] = j;
                }
                return j;
            }

            Vector3[] o = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            int[,] faces = { { 0, 2, 4 }, { 4, 2, 1 }, { 1, 2, 5 }, { 5, 2, 0 }, { 0, 4, 3 }, { 4, 1, 3 }, { 1, 5, 3 }, { 5, 0, 3 } };
            var triangles = new List<Vector3>();
            for (int f = 0; f < 8; f++)
            {
                Vector3 a = o[faces[f, 0]], b = o[faces[f, 1]], c = o[faces[f, 2]];
                Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                Vector3[][] sub = { new[] { a, ab, ca }, new[] { ab, b, bc }, new[] { ca, bc, c }, new[] { ab, bc, ca } };
                foreach (Vector3[] tri in sub)
                {
                    triangles.Add(J(tri[0]));
                    triangles.Add(J(tri[1]));
                    triangles.Add(J(tri[2]));
                }
            }
            return FlatMesh("Rock", triangles, p => p);
        }
    }
}
