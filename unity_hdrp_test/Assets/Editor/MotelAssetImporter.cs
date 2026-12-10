using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DistopiaGames.Stillness.Editor
{
    public class MotelAssetImporter : AssetPostprocessor
    {
        private const string TexturesDir = "Assets/Models/Textures";
        private const string MaterialsDir = "Assets/Models/Materials";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Models/")) return;

            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
        }

        public static void ApplyModelsFromBatchMode()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/StillnessSlice.unity", OpenSceneMode.Single);
            ApplyModelsToScene();
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Distopia Games/Apply Models to Scene")]
        public static void ApplyModelsToScene()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" });
            if (guids.Length == 0)
            {
                Debug.LogWarning("[Distopia] No .fbx models found in Assets/Models/.");
                return;
            }

            string targetPath = null;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string lower = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (lower.Contains("project-texture") || lower.Contains("motel") || targetPath == null)
                {
                    targetPath = path;
                    if (lower.Contains("project-texture") || lower.Contains("motel")) break;
                }
            }

            if (string.IsNullOrEmpty(targetPath)) return;

            ExtractAndFixMaterials(targetPath);

            GameObject motelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(targetPath);
            if (motelPrefab == null) return;

            var oldEnv = GameObject.Find("Environment_Graybox");
            if (oldEnv != null) oldEnv.SetActive(false);

            DestroyIfExists("Environment_Motel");
            DestroyIfExists("WorldGround");
            DestroyIfExists("IronFenceBorder");
            DestroyIfExists("SurroundingForest");
            DestroyIfExists("MotelLighting");
            DestroyIfExists("PostProcessVolume");
            DestroyIfExists("SafetyFloor");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(motelPrefab);
            instance.name = "Environment_Motel";

            // Disable FBX cameras, audio listeners, Blender boolean cutters, fog box, and scatter helpers
            foreach (var cam in instance.GetComponentsInChildren<Camera>(true))
            {
                cam.enabled = false;
                cam.gameObject.SetActive(false);
            }
            foreach (var listener in instance.GetComponentsInChildren<AudioListener>(true))
            {
                listener.enabled = false;
            }

            GameObject pineTreeSample = null;
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (
                    n == "fog"
                    || n.Contains("fog_box")
                    || n.Contains("volumetric")
                    || n.Contains("bolean")
                    || n.Contains("boolean")
                    || n.Contains("cutter")
                    || n.StartsWith("scatter_obj")
                )
                {
                    r.enabled = false;
                    r.gameObject.SetActive(false);
                    continue;
                }

                if (pineTreeSample == null && (n.Contains("picea") || n.Contains("pine") || n.Contains("spruce")))
                {
                    pineTreeSample = r.gameObject;
                }
            }

            // Add MeshColliders only to active, real geometry
            foreach (var mf in instance.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.gameObject.activeInHierarchy) continue;
                if (mf.GetComponent<Collider>() == null && mf.sharedMesh != null)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }

            // Square world center around motel & street
            Vector3 worldCenter = new Vector3(-6f, 0f, -1f);
            float fenceHalf = 26f; // 52m x 52m playable square

            BuildWorldGround(worldCenter);
            BuildIronFenceBorder(worldCenter, fenceHalf);
            BuildSurroundingForest(worldCenter, fenceHalf, pineTreeSample);
            BuildCinematicLightingAndVolume(worldCenter);

            // Spawn Player cleanly on the Street facing the Motel (-Z)
            var player = GameObject.Find("Player");
            if (player != null)
            {
                player.transform.position = new Vector3(-2.0f, 0.90f, 5.2f);
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                player.transform.localScale = new Vector3(0.70f, 0.86f, 0.70f);
                var cc = player.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.height = 1.72f;
                    cc.radius = 0.28f;
                }
            }

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.depth = 10f;
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = RenderSettings.fogColor;
                var camData = mainCam.GetComponent<UniversalAdditionalCameraData>()
                    ?? mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
            }

            // Ground keys & exit cleanly (no floating boxes)
            PlaceOnGround("ExitGate", 14.0f, 5.0f, 1.5f);
            PlaceOnGround("Key_1", -16.0f, 4.6f, 0.45f);
            PlaceOnGround("Key_2", -6.7f, -5.5f, 0.45f);
            PlaceOnGround("Key_3", 4.0f, -0.6f, 0.45f);

            // Keep enemies hidden for now as requested
            for (int i = 1; i <= 7; i++)
            {
                var enemy = GameObject.Find($"LifelessMannequin_{i}");
                if (enemy != null) enemy.SetActive(false);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Distopia] Polished scene with {motelPrefab.name}, iron fence, forest ring, and lighting.");
        }

        private static void ExtractAndFixMaterials(string modelAssetPath)
        {
            EnsureFolder("Assets/Models", "Textures");
            EnsureFolder("Assets/Models", "Materials");

            var importer = AssetImporter.GetAtPath(modelAssetPath) as ModelImporter;
            if (importer == null) return;

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
            AssetDatabase.WriteImportSettingsIfDirty(modelAssetPath);
            AssetDatabase.ImportAsset(modelAssetPath, ImportAssetOptions.ForceUpdate);

            bool extractedTex = importer.ExtractTextures(TexturesDir);
            AssetDatabase.Refresh();

            int fixedNormals = FixNormalMapsInFolder(TexturesDir);

            // Build texture lookup map for fallback matching
            var allTextures = new Dictionary<string, Texture2D>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir }))
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex != null)
                {
                    allTextures[Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant()] = tex;
                }
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            int extractedMats = 0;
            int linkedTex = 0;

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(modelAssetPath);
            foreach (Object obj in subAssets)
            {
                if (obj is Material mat)
                {
                    string safeName = SanitizeFileName(mat.name);
                    string matPath = $"{MaterialsDir}/{safeName}.mat";
                    Material targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (targetMat == null)
                    {
                        string err = AssetDatabase.ExtractAsset(mat, matPath);
                        if (string.IsNullOrEmpty(err))
                        {
                            extractedMats++;
                            targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        }
                    }

                    if (targetMat != null)
                    {
                        if (urpLit != null && targetMat.shader != urpLit)
                        {
                            targetMat.shader = urpLit;
                        }

                        if (LinkMatchingTextures(targetMat, allTextures))
                        {
                            linkedTex++;
                        }

                        ConfigureSpecialMaterial(targetMat);
                        EditorUtility.SetDirty(targetMat);
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), targetMat);
                    }
                }
            }

            AssetDatabase.WriteImportSettingsIfDirty(modelAssetPath);
            AssetDatabase.ImportAsset(modelAssetPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Distopia] ExtractTextures={extractedTex}, FixedNormals={fixedNormals}, ExtractedMats={extractedMats}, LinkedTex={linkedTex}");
        }

        private static bool LinkMatchingTextures(Material mat, Dictionary<string, Texture2D> textures)
        {
            bool changed = false;
            string key = mat.name.ToLowerInvariant().Replace(" ", "_");
            string cleanKey = key.Replace("_diffuse", "").Replace("_albedo", "").Replace(".001", "").Replace(".002", "");

            if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null)
            {
                Texture2D match = FindTexture(textures, key, cleanKey, new[] { "diffuse", "albedo", "basecolor", "color", "col" }, false);
                if (match != null)
                {
                    mat.SetTexture("_BaseMap", match);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    changed = true;
                }
            }

            if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") == null)
            {
                Texture2D nrm = FindTexture(textures, key, cleanKey, new[] { "normal", "nrm", "bump", "nor" }, true);
                if (nrm != null)
                {
                    mat.SetTexture("_BumpMap", nrm);
                    mat.EnableKeyword("_NORMALMAP");
                    changed = true;
                }
            }

            return changed;
        }

        private static Texture2D FindTexture(
            Dictionary<string, Texture2D> textures,
            string exactKey,
            string cleanKey,
            string[] suffixes,
            bool requireSuffix
        )
        {
            if (!requireSuffix && textures.TryGetValue(exactKey, out var exact)) return exact;
            foreach (string s in suffixes)
            {
                if (textures.TryGetValue($"{cleanKey}_{s}", out var t)) return t;
            }
            if (cleanKey.Length >= 5)
            {
                foreach (var kv in textures)
                {
                    if (!kv.Key.Contains(cleanKey)) continue;
                    bool isNormal = kv.Key.Contains("normal") || kv.Key.Contains("nrm") || kv.Key.Contains("bump");
                    bool isRough = kv.Key.Contains("rough") || kv.Key.Contains("metal") || kv.Key.Contains("mask") || kv.Key.Contains("ao");
                    if (requireSuffix && isNormal) return kv.Value;
                    if (!requireSuffix && !isNormal && !isRough) return kv.Value;
                }
            }
            return null;
        }

        private static void ConfigureSpecialMaterial(Material mat)
        {
            string n = mat.name.ToLowerInvariant();
            if (n.Contains("neon") || n.Contains("motel") || n == "light" || n.Contains("emiss"))
            {
                mat.EnableKeyword("_EMISSION");
                Color glow = n.Contains("motel") || n.Contains("neon")
                    ? new Color(3.2f, 0.55f, 0.35f)
                    : new Color(2.4f, 1.8f, 1.1f);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", glow);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glow);
            }
            else if (n.Contains("leaf") || n.Contains("needle") || n.Contains("picea") || n.Contains("foliage") || n.Contains("plant"))
            {
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
                if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.35f);
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
                mat.EnableKeyword("_ALPHATEST_ON");
            }
        }

        private static void BuildWorldGround(Vector3 center)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "WorldGround";
            ground.transform.position = new Vector3(center.x, -0.53f, center.z);
            ground.transform.localScale = new Vector3(240f, 1f, 240f);
            var mat = CreateUrpMaterial("WorldGroundMat", new Color(0.06f, 0.065f, 0.075f), 0.1f, 0.25f);
            ground.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildIronFenceBorder(Vector3 center, float half)
        {
            var root = new GameObject("IronFenceBorder");
            var ironMat = CreateUrpMaterial("IronFenceMat", new Color(0.11f, 0.12f, 0.14f), 0.85f, 0.45f);

            float fenceHeight = 2.6f;
            float spacing = 2.6f;

            BuildFenceSide(root.transform, ironMat, new Vector3(center.x - half, 0f, center.z - half), new Vector3(center.x + half, 0f, center.z - half), fenceHeight, spacing, "North");
            BuildFenceSide(root.transform, ironMat, new Vector3(center.x - half, 0f, center.z + half), new Vector3(center.x + half, 0f, center.z + half), fenceHeight, spacing, "South");
            BuildFenceSide(root.transform, ironMat, new Vector3(center.x - half, 0f, center.z - half), new Vector3(center.x - half, 0f, center.z + half), fenceHeight, spacing, "West");
            BuildFenceSide(root.transform, ironMat, new Vector3(center.x + half, 0f, center.z - half), new Vector3(center.x + half, 0f, center.z + half), fenceHeight, spacing, "East");
        }

        private static void BuildFenceSide(Transform parent, Material mat, Vector3 start, Vector3 end, float height, float spacing, string label)
        {
            var side = new GameObject($"Fence_{label}");
            side.transform.SetParent(parent, false);

            Vector3 delta = end - start;
            float length = delta.magnitude;
            Vector3 mid = (start + end) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

            // Solid invisible boundary collider so player cannot escape
            var wallCol = side.AddComponent<BoxCollider>();
            side.transform.position = mid + Vector3.up * 3f;
            side.transform.rotation = rot;
            wallCol.size = new Vector3(0.5f, 6f, length);

            // Top & bottom iron rails
            float[] railHeights = { 0.45f, height * 0.52f, height - 0.15f };
            foreach (float rh in railHeights)
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(rail.GetComponent<Collider>());
                rail.transform.SetParent(side.transform, false);
                rail.transform.localPosition = new Vector3(0f, rh - 3f, 0f);
                rail.transform.localScale = new Vector3(0.08f, 0.08f, length);
                rail.GetComponent<Renderer>().sharedMaterial = mat;
            }

            // Vertical iron posts & pickets
            int count = Mathf.Max(2, Mathf.RoundToInt(length / spacing));
            for (int i = 0; i <= count; i++)
            {
                float z = -length * 0.5f + (i / (float)count) * length;
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(post.GetComponent<Collider>());
                post.transform.SetParent(side.transform, false);
                post.transform.localPosition = new Vector3(0f, height * 0.5f - 3f, z);
                post.transform.localScale = new Vector3(0.14f, height, 0.14f);
                post.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        private static void BuildSurroundingForest(Vector3 center, float fenceHalf, GameObject pineTemplate)
        {
            var root = new GameObject("SurroundingForest");
            var trunkMat = CreateUrpMaterial("ForestTrunkMat", new Color(0.16f, 0.11f, 0.08f), 0f, 0.15f);
            var foliageMat = CreateUrpMaterial("ForestFoliageMat", new Color(0.07f, 0.14f, 0.09f), 0f, 0.2f);

            var rng = new System.Random(42);
            float[] rings = { fenceHalf + 3.5f, fenceHalf + 10.5f, fenceHalf + 18.5f };

            foreach (float r in rings)
            {
                float step = 5.5f;
                for (float t = -r; t <= r; t += step)
                {
                    SpawnTree(root.transform, new Vector3(center.x + t, 0f, center.z - r), pineTemplate, trunkMat, foliageMat, rng);
                    SpawnTree(root.transform, new Vector3(center.x + t, 0f, center.z + r), pineTemplate, trunkMat, foliageMat, rng);
                    SpawnTree(root.transform, new Vector3(center.x - r, 0f, center.z + t), pineTemplate, trunkMat, foliageMat, rng);
                    SpawnTree(root.transform, new Vector3(center.x + r, 0f, center.z + t), pineTemplate, trunkMat, foliageMat, rng);
                }
            }
        }

        private static void SpawnTree(Transform parent, Vector3 pos, GameObject pineTemplate, Material trunkMat, Material foliageMat, System.Random rng)
        {
            float jitterX = (float)(rng.NextDouble() * 3.0 - 1.5);
            float jitterZ = (float)(rng.NextDouble() * 3.0 - 1.5);
            float scale = 0.85f + (float)rng.NextDouble() * 0.55f;
            float yaw = (float)rng.NextDouble() * 360f;

            if (pineTemplate != null)
            {
                var tree = Object.Instantiate(pineTemplate, parent);
                tree.SetActive(true);
                foreach (var c in tree.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                tree.transform.position = new Vector3(pos.x + jitterX, -0.25f, pos.z + jitterZ);
                tree.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                tree.transform.localScale = pineTemplate.transform.lossyScale * scale;
                return;
            }

            var fallback = new GameObject("PineTree");
            fallback.transform.SetParent(parent, false);
            fallback.transform.position = new Vector3(pos.x + jitterX, 0f, pos.z + jitterZ);
            fallback.transform.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(trunk.GetComponent<Collider>());
            trunk.transform.SetParent(fallback.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 2f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 2f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(crown.GetComponent<Collider>());
            crown.transform.SetParent(fallback.transform, false);
            crown.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            crown.transform.localScale = new Vector3(3.2f, 6.0f, 3.2f);
            crown.GetComponent<Renderer>().sharedMaterial = foliageMat;
        }

        private static void BuildCinematicLightingAndVolume(Vector3 center)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.11f);
            RenderSettings.fogDensity = 0.028f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.18f, 0.26f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.11f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.045f, 0.055f);

            var lightRoot = new GameObject("MotelLighting");

            // Red/Orange MOTEL Neon glow above overhang
            AddPointLight(lightRoot.transform, "MotelNeonLight", new Vector3(1.5f, 5.0f, -1.8f), new Color(1.0f, 0.30f, 0.18f), 14f, 18f);

            // Warm porch lights along the motel veranda
            AddPointLight(lightRoot.transform, "PorchLight_1", new Vector3(-5.5f, 2.75f, -2.5f), new Color(1.0f, 0.78f, 0.48f), 6.5f, 12f);
            AddPointLight(lightRoot.transform, "PorchLight_2", new Vector3(-1.0f, 2.75f, -2.5f), new Color(1.0f, 0.78f, 0.48f), 6.5f, 12f);
            AddPointLight(lightRoot.transform, "PorchLight_3", new Vector3(4.0f, 2.75f, -2.5f), new Color(1.0f, 0.78f, 0.48f), 6.5f, 12f);

            // Subtle street fill light so wet asphalt reflects neon & warm light
            AddPointLight(lightRoot.transform, "StreetFillLight", new Vector3(center.x + 4f, 3.5f, 4.5f), new Color(0.45f, 0.55f, 0.75f), 3.0f, 22f);

            // URP Global Post-Processing Volume (Bloom + Vignette + ACES Tonemapping)
            var volGo = new GameObject("PostProcessVolume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.9f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.85f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.7f;

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.32f;

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            EnsureFolder("Assets", "Settings");
            string profilePath = "Assets/Settings/StillnessVolumeProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath) != null)
            {
                AssetDatabase.DeleteAsset(profilePath);
            }
            AssetDatabase.CreateAsset(profile, profilePath);
            volume.sharedProfile = profile;
        }

        private static void AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static Material CreateUrpMaterial(string name, Color color, float metallic, float smoothness)
        {
            EnsureFolder("Assets/Models", "Materials");
            string path = $"{MaterialsDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.SetColor("_BaseColor", color);
                return existing;
            }
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(urpLit);
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static int FixNormalMapsInFolder(string folder)
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                string lower = Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant();
                if (lower.Contains("normal") || lower.Contains("nrm") || lower.Contains("bump") || lower.EndsWith("_nor"))
                {
                    var texImporter = AssetImporter.GetAtPath(texPath) as TextureImporter;
                    if (texImporter != null && texImporter.textureType != TextureImporterType.NormalMap)
                    {
                        texImporter.textureType = TextureImporterType.NormalMap;
                        texImporter.SaveAndReimport();
                        count++;
                    }
                }
            }
            return count;
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return string.IsNullOrWhiteSpace(name) ? "Material" : name;
        }

        private static void PlaceOnGround(string objName, float x, float z, float yOffset)
        {
            var go = GameObject.Find(objName);
            if (go == null) return;
            go.transform.position = new Vector3(x, yOffset, z);
        }
    }
}
