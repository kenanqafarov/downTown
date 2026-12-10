using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistopiaGames.Stillness.Editor
{
    public static class PerformanceOptimizer
    {
        [MenuItem("Distopia Games/Optimize Scene (Fast)")]
        public static void OptimizeSceneFast()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/StillnessSlice.unity", OpenSceneMode.Single);

            // 1. Import decimated tree.fbx + tall Picea abies and build dense winter forest + yard trees
            var oldForest = GameObject.Find("SurroundingForest");
            if (oldForest != null) Object.DestroyImmediate(oldForest);
            GameObject bushTree = LoadAndPrepTreeFbx();
            GameObject tallPine = FindRealPineInMotel();
            BuildDenseWinterForest(new Vector3(-6f, 0f, -1f), 26f, tallPine, bushTree);

            // 1b. Add winter snowfall particle system & RuntimePerfConfig
            AddSnowfallToCamera();
            EnsureRuntimePerfConfig();

            // 2. Optimize Environment_Motel colliders & shadows (skip MeshCollider on foliage/high-poly props)
            var motel = GameObject.Find("Environment_Motel");
            int removedMeshCols = 0;
            int replacedWithBox = 0;
            int disabledShadows = 0;

            if (motel != null)
            {
                foreach (var r in motel.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    string n = r.gameObject.name.ToLowerInvariant();
                    bool isFoliage = n.Contains("picea") || n.Contains("dracaena") || n.Contains("brahea")
                        || n.Contains("chamaedorea") || n.Contains("leaf") || n.Contains("plant")
                        || n.Contains("grass") || n.Contains("bush") || n.Contains("tree");

                    var mc = r.GetComponent<MeshCollider>();
                    var mf = r.GetComponent<MeshFilter>();
                    int verts = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.vertexCount : 0;

                    if (isFoliage)
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        disabledShadows++;
                        if (mc != null)
                        {
                            Object.DestroyImmediate(mc);
                            removedMeshCols++;
                        }
                    }
                    else if (mc != null && verts > 6000)
                    {
                        // Replace ultra-heavy MeshCollider with cheap BoxCollider
                        Object.DestroyImmediate(mc);
                        r.gameObject.AddComponent<BoxCollider>();
                        replacedWithBox++;
                    }
                    else if (r.bounds.size.magnitude < 1.2f)
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        disabledShadows++;
                    }
                }
            }

            // 3. Cull distant geometry past winter fog & optimize URP asset
            var cam = Camera.main;
            if (cam != null)
            {
                cam.farClipPlane = 65f;
                cam.backgroundColor = new Color(0.11f, 0.14f, 0.18f);
            }
            if (GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = 35f;
                urp.msaaSampleCount = 1;
                urp.renderScale = 0.9f;
                EditorUtility.SetDirty(urp);
            }

            // 4. Cap extracted textures to 1024px & Compressed for fast builds and low VRAM
            int compressedTex = 0;
            if (AssetDatabase.IsValidFolder("Assets/Models/Textures"))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Models/Textures" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti != null && (ti.maxTextureSize > 1024 || ti.textureCompression == TextureImporterCompression.Uncompressed))
                    {
                        ti.maxTextureSize = 1024;
                        ti.textureCompression = TextureImporterCompression.Compressed;
                        ti.mipmapEnabled = true;
                        ti.SaveAndReimport();
                        compressedTex++;
                    }
                }
            }

            // 5. Link missing Quixel/asphalt textures to Street, Pavement, Ground, and WorldGround
            FixAsphaltAndGroundTextures();

            // 6. Tone down lights & Bloom for moody, non-glaring horror look
            ToneDownLightingAndBloom();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            Debug.Log($"[PerfOpt] Done! RemovedFoliageMeshCols={removedMeshCols}, ReplacedHeavyColsWithBox={replacedWithBox}, DisabledSmallShadows={disabledShadows}, CompressedTextures={compressedTex}");
        }

        private static void FixAsphaltAndGroundTextures()
        {
            var vcblAlb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Textures/vcblbchga_4K_Albedo.jpg");
            var vcblNrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Textures/vcblbchga_4K_Normal_LOD0.jpg");
            var vdkAlb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Textures/vdkiejjga_4K_Albedo.jpg");
            var vdkNrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Textures/vdkiejjga_4K_Normal_LOD0.jpg");
            var vh3Alb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Textures/vh3ndge_4K_Albedo.jpg");
            var vh3Nrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Textures/vh3ndge_4K_Normal.jpg");

            // Pair any material in Assets/Models/Materials that has a Quixel Normal map but missing _BaseMap
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Models/Materials" }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null || !mat.HasProperty("_BaseMap")) continue;
                var bump = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                if (mat.GetTexture("_BaseMap") == null && bump != null)
                {
                    string bName = bump.name.ToLowerInvariant();
                    if (bName.Contains("vcblbchga") && vcblAlb != null) AssignPBR(mat, vcblAlb, vcblNrm, 0.55f);
                    else if (bName.Contains("vdkiejjga") && vdkAlb != null) AssignPBR(mat, vdkAlb, vdkNrm, 0.55f);
                    else if (bName.Contains("vh3ndge") && vh3Alb != null) AssignPBR(mat, vh3Alb, vh3Nrm, 0.55f);
                    else if ((bName.Contains("umslfbsg") || bName.Contains("garage_floor")) && vcblAlb != null)
                    {
                        AssignPBR(mat, vcblAlb, bump as Texture2D, 0.6f);
                    }
                }
            }

            // Explicitly ensure Street, Pavement, ground, sidewalk, and WorldGround have textured asphalt/concrete
            var streetAlb = vcblAlb != null ? vcblAlb : vdkAlb;
            var streetNrm = vcblNrm != null ? vcblNrm : vdkNrm;
            string[] groundNames = { "Street", "ground", "Pavement", "sidewalk", "Plane.014", "WorldGround" };
            foreach (string gName in groundNames)
            {
                var go = GameObject.Find(gName);
                if (go == null) continue;
                var rend = go.GetComponent<Renderer>();
                if (rend == null || rend.sharedMaterial == null) continue;
                var mat = rend.sharedMaterial;
                Debug.Log($"[Asphalt] {gName} uses mat={mat.name}, baseMap={(mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap")?.name : "none")}");

                if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null && streetAlb != null)
                {
                    if (gName == "Pavement" || gName == "sidewalk")
                    {
                        AssignPBR(mat, vh3Alb != null ? vh3Alb : streetAlb, vh3Nrm != null ? vh3Nrm : streetNrm, 0.45f);
                    }
                    else
                    {
                        AssignPBR(mat, streetAlb, streetNrm, 0.62f);
                    }
                }
                if (gName == "Street" && streetAlb != null)
                {
                    AssignPBR(mat, streetAlb, streetNrm, 0.72f);
                    mat.mainTextureScale = new Vector2(12f, 2.5f);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.32f, 0.34f, 0.38f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.25f);
                }
                else if (gName == "WorldGround")
                {
                    // Winter snow-covered ground
                    if (streetAlb != null)
                    {
                        AssignPBR(mat, streetAlb, streetNrm, 0.25f);
                        mat.mainTextureScale = new Vector2(40f, 40f);
                    }
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.66f, 0.71f, 0.78f));
                }
            }
        }

        private static void ToneDownLightingAndBloom()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.11f, 0.14f, 0.18f);
            RenderSettings.fogDensity = 0.025f;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.19f, 0.25f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.12f, 0.16f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.07f, 0.09f);

            var moon = GameObject.Find("MoonLight")?.GetComponent<Light>();
            if (moon != null) moon.intensity = 0.18f;

            var neon = GameObject.Find("MotelNeonLight")?.GetComponent<Light>();
            if (neon != null) neon.intensity = 3.2f;

            for (int i = 1; i <= 3; i++)
            {
                var porch = GameObject.Find($"PorchLight_{i}")?.GetComponent<Light>();
                if (porch != null) porch.intensity = 1.6f;
            }

            var fill = GameObject.Find("StreetFillLight")?.GetComponent<Light>();
            if (fill != null) fill.intensity = 0.5f;

            // Cap any bright lights imported inside Environment_Motel
            var motel = GameObject.Find("Environment_Motel");
            if (motel != null)
            {
                foreach (var l in motel.GetComponentsInChildren<Light>(true))
                {
                    l.intensity = Mathf.Min(l.intensity * 0.35f, 2.2f);
                }
            }

            // Soften Bloom so lights don't blow out
            var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Settings/StillnessVolumeProfile.asset");
            if (profile != null && profile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var bloom))
            {
                bloom.threshold.value = 1.35f;
                bloom.intensity.value = 0.32f;
                EditorUtility.SetDirty(profile);
            }
        }

        private static void AssignPBR(Material mat, Texture2D albedo, Texture2D normal, float smoothness)
        {
            mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
        }

        private static GameObject LoadAndPrepTreeFbx()
        {
            const string treePath = "Assets/Models/tree.fbx";
            var importer = AssetImporter.GetAtPath(treePath) as ModelImporter;
            if (importer == null) return null;

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
            AssetDatabase.WriteImportSettingsIfDirty(treePath);
            AssetDatabase.ImportAsset(treePath, ImportAssetOptions.ForceUpdate);

            importer.ExtractTextures("Assets/Models/Textures");
            AssetDatabase.Refresh();

            // Fix any new normal maps
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Models/Textures" }))
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                string lower = System.IO.Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant();
                if (lower.Contains("normal") || lower.Contains("nrm") || lower.Contains("bump") || lower.EndsWith("_nor"))
                {
                    var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.SaveAndReimport();
                    }
                }
            }

            if (!AssetDatabase.IsValidFolder("Assets/Models/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/Models", "Materials");
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(treePath))
            {
                if (obj is Material mat)
                {
                    string matPath = $"Assets/Models/Materials/Tree_{mat.name}.mat";
                    var targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (targetMat == null)
                    {
                        string err = AssetDatabase.ExtractAsset(mat, matPath);
                        if (string.IsNullOrEmpty(err))
                        {
                            targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        }
                    }
                    if (targetMat != null)
                    {
                        if (urpLit != null && targetMat.shader != urpLit) targetMat.shader = urpLit;
                        targetMat.enableInstancing = true;
                        targetMat.DisableKeyword("_EMISSION");
                        if (targetMat.HasProperty("_EmissionColor")) targetMat.SetColor("_EmissionColor", Color.black);
                        string mn = targetMat.name.ToLowerInvariant();
                        if (mn.Contains("trunk") || mn.Contains("bark"))
                        {
                            if (targetMat.HasProperty("_BaseColor")) targetMat.SetColor("_BaseColor", new Color(0.32f, 0.23f, 0.17f));
                            if (targetMat.HasProperty("_Smoothness")) targetMat.SetFloat("_Smoothness", 0.15f);
                        }
                        else if (mn.Contains("leaf") || mn.Contains("needle") || mn.Contains("foliage") || mn.Contains("branch") || mn.Contains("pine"))
                        {
                            if (targetMat.HasProperty("_BaseColor")) targetMat.SetColor("_BaseColor", new Color(0.22f, 0.36f, 0.24f));
                            if (targetMat.HasProperty("_Smoothness")) targetMat.SetFloat("_Smoothness", 0.20f);
                            if (targetMat.HasProperty("_AlphaClip")) targetMat.SetFloat("_AlphaClip", 1f);
                            if (targetMat.HasProperty("_Cutoff")) targetMat.SetFloat("_Cutoff", 0.35f);
                            if (targetMat.HasProperty("_Cull")) targetMat.SetFloat("_Cull", 0f);
                            targetMat.EnableKeyword("_ALPHATEST_ON");
                        }
                        EditorUtility.SetDirty(targetMat);
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), targetMat);
                    }
                }
            }

            AssetDatabase.WriteImportSettingsIfDirty(treePath);
            AssetDatabase.ImportAsset(treePath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(treePath);
            Debug.Log($"[TreeFBX] Loaded {treePath}: {(prefab != null ? "OK" : "NULL")}");
            return prefab;
        }

        private static void HideBlenderTreesInMotel()
        {
            var motel = GameObject.Find("Environment_Motel");
            if (motel == null) return;
            int hidden = 0;
            foreach (var r in motel.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("picea") || n.Contains("pine") || n.Contains("spruce"))
                {
                    r.gameObject.SetActive(false);
                    hidden++;
                }
            }
            Debug.Log($"[PerfOpt] Hidden Blender trees in Environment_Motel: {hidden}");
        }

        private static GameObject FindRealPineInMotel()
        {
            var motel = GameObject.Find("Environment_Motel");
            if (motel == null) return null;
            foreach (var r in motel.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("picea") || n.Contains("pine") || n.Contains("spruce"))
                {
                    foreach (var mat in r.sharedMaterials)
                    {
                        if (mat == null) continue;
                        mat.enableInstancing = true;
                        mat.DisableKeyword("_EMISSION");
                        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
                    }
                    return r.gameObject;
                }
            }
            return null;
        }

        private static void BuildDenseWinterForest(Vector3 center, float fenceHalf, GameObject tallPine, GameObject bushTree)
        {
            var root = new GameObject("SurroundingForest");
            var rng = new System.Random(42);

            // 1. Dense tall pine + bush rings outside the fence
            float[] rings = { fenceHalf + 3.5f, fenceHalf + 10.0f };
            foreach (float r in rings)
            {
                float step = 5.5f;
                for (float t = -r; t <= r; t += step)
                {
                    SpawnForestItem(root.transform, new Vector3(center.x + t, 0f, center.z - r), tallPine, bushTree, rng, 0.7f);
                    SpawnForestItem(root.transform, new Vector3(center.x + t, 0f, center.z + r), tallPine, bushTree, rng, 0.7f);
                    if (Mathf.Abs(t) < r - 1f)
                    {
                        SpawnForestItem(root.transform, new Vector3(center.x - r, 0f, center.z + t), tallPine, bushTree, rng, 0.7f);
                        SpawnForestItem(root.transform, new Vector3(center.x + r, 0f, center.z + t), tallPine, bushTree, rng, 0.7f);
                    }
                }
            }

            // 2. Fill the wide open snowy yard to the right & behind the motel (inside fence) with tall pines + bushes
            for (float x = 7.5f; x <= 18.5f; x += 4.2f)
            {
                for (float z = -21.0f; z <= -2.0f; z += 4.5f)
                {
                    SpawnForestItem(root.transform, new Vector3(x, 0f, z), tallPine, bushTree, rng, 0.65f);
                }
            }
            for (float x = -22.0f; x <= 6.0f; x += 4.8f)
            {
                for (float z = -22.5f; z <= -14.5f; z += 4.5f)
                {
                    SpawnForestItem(root.transform, new Vector3(x, 0f, z), tallPine, bushTree, rng, 0.75f);
                }
            }
        }

        private static void SpawnForestItem(Transform parent, Vector3 pos, GameObject tallPine, GameObject bushTree, System.Random rng, double tallChance)
        {
            bool useTall = tallPine != null && (bushTree == null || rng.NextDouble() < tallChance);
            GameObject template = useTall ? tallPine : bushTree;
            if (template == null) return;

            float jx = (float)(rng.NextDouble() * 2.4 - 1.2);
            float jz = (float)(rng.NextDouble() * 2.4 - 1.2);
            float scaleMult = 0.80f + (float)rng.NextDouble() * 0.50f;
            float yaw = (float)rng.NextDouble() * 360f;

            var tree = Object.Instantiate(template, parent);
            tree.SetActive(true);
            tree.isStatic = true;
            foreach (var c in tree.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in tree.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;

            float targetHeight = useTall ? 13.5f : 5.5f;
            var rends = tree.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    tree.transform.localScale *= (targetHeight / b.size.y) * scaleMult;
                }
            }

            tree.transform.position = new Vector3(pos.x + jx, -0.15f, pos.z + jz);
            tree.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static void AddSnowfallToCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var existing = cam.transform.Find("SnowfallSystem");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var snowGo = new GameObject("SnowfallSystem");
            snowGo.transform.SetParent(cam.transform, false);
            snowGo.transform.localPosition = new Vector3(0f, 7f, 10f);

            var ps = snowGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 4.5f;
            main.startSpeed = 2.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new Color(0.92f, 0.95f, 1.0f, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 450;

            var emission = ps.emission;
            emission.rateOverTime = 130f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 1f, 28f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            vel.y = new ParticleSystem.MinMaxCurve(-2.8f, -1.8f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

            var psRenderer = snowGo.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (particleShader != null)
            {
                var snowMat = new Material(particleShader);
                snowMat.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1f, 0.85f));
                psRenderer.sharedMaterial = snowMat;
            }
        }

        private static void EnsureRuntimePerfConfig()
        {
            var gm = GameObject.Find("GameManager");
            if (gm != null && gm.GetComponent<RuntimePerfConfig>() == null)
            {
                gm.AddComponent<RuntimePerfConfig>();
            }
        }
    }
}
