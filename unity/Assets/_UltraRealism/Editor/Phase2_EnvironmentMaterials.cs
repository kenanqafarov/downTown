using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UltraRealism.Atmosphere;

namespace UltraRealism.Editor
{
    public static class Phase2_EnvironmentMaterials
    {
        static Texture2D GenerateLapSidingTexture(string path, bool isNormal)
        {
            int w = 512, h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true, isNormal);
            int planks = 8;
            float plankH = h / (float)planks;
            for (int y = 0; y < h; y++)
            {
                int plankIdx = Mathf.FloorToInt(y / plankH);
                float localY = (y % plankH) / plankH;
                float bevel = (localY < 0.08f) ? 1f : 0f;
                float heightFade = Mathf.Clamp01(y / (float)h);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float grain = Mathf.PerlinNoise(u * 18f + plankIdx * 7.1f, y * 0.08f);
                    float stain = Mathf.PerlinNoise(u * 9f, y * 0.02f);
                    if (isNormal)
                    {
                        float ny = bevel > 0.5f ? 0.2f : 0.5f + (grain - 0.5f) * 0.12f;
                        float nx = 0.5f + (Mathf.PerlinNoise(u * 35f, y * 0.15f) - 0.5f) * 0.1f;
                        tex.SetPixel(x, y, new Color(nx, ny, 1f, 1f));
                    }
                    else
                    {
                        // Weathered cream paint + peeling grey wood + wet darkening at base
                        float peel = Mathf.PerlinNoise(u * 6.5f + plankIdx * 3.3f, localY * 4.5f);
                        Color cream = new Color(0.76f, 0.72f, 0.62f) * (0.90f + 0.18f * grain);
                        Color wood = new Color(0.32f, 0.30f, 0.27f);
                        Color c = peel > 0.72f ? wood : cream;
                        c *= Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01(heightFade * 2.5f)); // wet base
                        c *= Mathf.Lerp(0.86f, 1.0f, stain); // vertical rain stains
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.mipmapEnabled = true;
                ti.streamingMipmaps = true;
                ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = !isNormal;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void AddTubeSeg(Transform parent, Vector3 a, Vector3 b, float r, Material mat, List<Renderer> collect = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * 0.5f;
            Vector3 diff = b - a;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, diff.normalized);
            go.transform.localScale = new Vector3(r * 2f, diff.magnitude * 0.5f, r * 2f);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (collect != null) collect.Add(mr);
            }
        }

        [MenuItem("Tools/UltraRealism/Phase 2 - Setup Environment Materials & Neon")]
        public static string Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Main_Redesign.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main_Redesign.unity", OpenSceneMode.Single);

            // 1. Wet Cracked Asphalt Parking Apron in front of Motel
            Shader asphaltShader = Shader.Find("UltraRealism/URP_WetCrackedAsphalt");
            var asphaltMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_WetCrackedAsphalt.mat");
            if (asphaltMat == null)
            {
                asphaltMat = new Material(asphaltShader);
                AssetDatabase.CreateAsset(asphaltMat, "Assets/_UltraRealism/Materials/Mat_WetCrackedAsphalt.mat");
            }
            else
            {
                asphaltMat.shader = asphaltShader;
            }
            asphaltMat.SetVector("_NeonPos", new Vector4(2.8f, 4.5f, -1.6f, 1f));
            EditorUtility.SetDirty(asphaltMat);

            var oldApron = GameObject.Find("UltraRealism_WetAsphaltLot");
            if (oldApron != null) Object.DestroyImmediate(oldApron);
            var apron = GameObject.CreatePrimitive(PrimitiveType.Quad);
            apron.name = "UltraRealism_WetAsphaltLot";
            apron.transform.position = new Vector3(1.0f, 0.045f, 4.8f);
            apron.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            apron.transform.localScale = new Vector3(38f, 15.5f, 1f);
            var acol = apron.GetComponent<Collider>();
            if (acol != null) Object.DestroyImmediate(acol);
            apron.GetComponent<MeshRenderer>().sharedMaterial = asphaltMat;

            // 2. Weathered Cream Lap Siding material
            var sidingAlb = GenerateLapSidingTexture("Assets/_UltraRealism/Textures/tex_lap_siding_albedo.png", false);
            var sidingNrm = GenerateLapSidingTexture("Assets/_UltraRealism/Textures/tex_lap_siding_normal.png", true);
            var sidingMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_MotelWeatheredSiding.mat");
            if (sidingMat == null)
            {
                sidingMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(sidingMat, "Assets/_UltraRealism/Materials/Mat_MotelWeatheredSiding.mat");
            }
            sidingMat.SetTexture("_BaseMap", sidingAlb);
            sidingMat.SetTexture("_BumpMap", sidingNrm);
            sidingMat.EnableKeyword("_NORMALMAP");
            sidingMat.SetFloat("_Smoothness", 0.36f);
            sidingMat.SetTextureScale("_BaseMap", new Vector2(6f, 2f));
            EditorUtility.SetDirty(sidingMat);

            // Apply weathered siding, frosted windows, and dark-green palm foliage
            var palmMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_PalmFoliage.mat");
            if (palmMat == null)
            {
                palmMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                palmMat.SetColor("_BaseColor", new Color(0.08f, 0.14f, 0.08f));
                palmMat.SetFloat("_Smoothness", 0.42f);
                AssetDatabase.CreateAsset(palmMat, "Assets/_UltraRealism/Materials/Mat_PalmFoliage.mat");
            }

            var motel = GameObject.Find("Environment_Motel");
            if (motel != null)
            {
                foreach (Transform t in motel.GetComponentsInChildren<Transform>(true))
                {
                    string ln = t.name.ToLowerInvariant();
                    if (ln.Contains("palm") || ln.Contains("livistona") || ln.Contains("dracaena"))
                    {
                        var mr = t.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = palmMat;
                    }
                    if (t.name == "Cube.011" || t.name == "Cube.027")
                    {
                        var mr = t.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = sidingMat;
                    }
                    if (t.name == "Cube.023")
                    {
                        // Frosted cold-white window glow
                        var winMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_FrostedWindow.mat");
                        if (winMat == null)
                        {
                            winMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                            winMat.SetColor("_BaseColor", new Color(0.76f, 0.88f, 0.96f, 0.85f));
                            winMat.EnableKeyword("_EMISSION");
                            winMat.SetColor("_EmissionColor", new Color(0.81f, 0.92f, 1.0f) * 1.4f);
                            winMat.SetFloat("_Smoothness", 0.88f);
                            AssetDatabase.CreateAsset(winMat, "Assets/_UltraRealism/Materials/Mat_FrostedWindow.mat");
                        }
                        var mr = t.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = winMat;
                    }
                }
            }

            // 3. Real 3D Tube-Geometry "MOTEL" Neon Sign + Rusted Lattice Frame + Flicker
            var oldNeon = GameObject.Find("UltraRealism_MotelNeonSign");
            if (oldNeon != null) Object.DestroyImmediate(oldNeon);
            var neonRoot = new GameObject("UltraRealism_MotelNeonSign");
            neonRoot.transform.position = new Vector3(-4.45f, 4.55f, -2.15f);
            neonRoot.transform.rotation = Quaternion.Euler(0f, 180f, -1.6f);

            var rustMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_RustedLattice.mat");
            if (rustMat == null)
            {
                rustMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                rustMat.SetColor("_BaseColor", new Color(0.18f, 0.11f, 0.09f));
                rustMat.SetFloat("_Metallic", 0.65f);
                rustMat.SetFloat("_Smoothness", 0.30f);
                AssetDatabase.CreateAsset(rustMat, "Assets/_UltraRealism/Materials/Mat_RustedLattice.mat");
            }

            var neonTubeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_NeonTubeRed.mat");
            if (neonTubeMat == null)
            {
                neonTubeMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                neonTubeMat.SetColor("_BaseColor", new Color(1.0f, 0.29f, 0.36f) * 4.5f);
                AssetDatabase.CreateAsset(neonTubeMat, "Assets/_UltraRealism/Materials/Mat_NeonTubeRed.mat");
            }

            // Rusted steel lattice frame + diagonal truss on left
            AddTubeSeg(neonRoot.transform, new Vector3(-2.3f, -0.55f, 0.1f), new Vector3(2.3f, -0.55f, 0.1f), 0.025f, rustMat);
            AddTubeSeg(neonRoot.transform, new Vector3(-2.3f,  0.55f, 0.1f), new Vector3(2.3f,  0.55f, 0.1f), 0.025f, rustMat);
            for (float fx = -2.1f; fx <= 2.15f; fx += 0.85f)
                AddTubeSeg(neonRoot.transform, new Vector3(fx, -0.55f, 0.1f), new Vector3(fx, 0.55f, 0.1f), 0.02f, rustMat);
            AddTubeSeg(neonRoot.transform, new Vector3(-2.3f, -0.55f, 0.1f), new Vector3(-1.45f, 0.55f, 0.1f), 0.02f, rustMat);

            // Tube letters M - O - T - E - L
            var dimTubes = new List<Renderer>();
            // M
            AddTubeSeg(neonRoot.transform, new Vector3(-1.9f, -0.4f, 0f), new Vector3(-1.9f, 0.4f, 0f), 0.032f, neonTubeMat);
            AddTubeSeg(neonRoot.transform, new Vector3(-1.9f, 0.4f, 0f), new Vector3(-1.6f, 0.0f, 0f), 0.032f, neonTubeMat);
            AddTubeSeg(neonRoot.transform, new Vector3(-1.6f, 0.0f, 0f), new Vector3(-1.3f, 0.4f, 0f), 0.032f, neonTubeMat);
            AddTubeSeg(neonRoot.transform, new Vector3(-1.3f, 0.4f, 0f), new Vector3(-1.3f, -0.4f, 0f), 0.032f, neonTubeMat);
            // O
            AddTubeSeg(neonRoot.transform, new Vector3(-0.95f, -0.4f, 0f), new Vector3(-0.95f, 0.4f, 0f), 0.032f, neonTubeMat);
            AddTubeSeg(neonRoot.transform, new Vector3(-0.95f,  0.4f, 0f), new Vector3(-0.45f, 0.4f, 0f), 0.032f, neonTubeMat);
            AddTubeSeg(neonRoot.transform, new Vector3(-0.45f,  0.4f, 0f), new Vector3(-0.45f, -0.4f, 0f), 0.032f, neonTubeMat);
            AddTubeSeg(neonRoot.transform, new Vector3(-0.45f, -0.4f, 0f), new Vector3(-0.95f, -0.4f, 0f), 0.032f, neonTubeMat);
            // T
            AddTubeSeg(neonRoot.transform, new Vector3(-0.15f,  0.4f, 0f), new Vector3(0.45f, 0.4f, 0f), 0.032f, neonTubeMat);
            AddTubeSeg(neonRoot.transform, new Vector3( 0.15f, -0.4f, 0f), new Vector3(0.15f, 0.4f, 0f), 0.032f, neonTubeMat);
            // E (subtle dimmer buzz)
            AddTubeSeg(neonRoot.transform, new Vector3(0.75f, -0.4f, 0f), new Vector3(0.75f, 0.4f, 0f), 0.032f, neonTubeMat, dimTubes);
            AddTubeSeg(neonRoot.transform, new Vector3(0.75f,  0.4f, 0f), new Vector3(1.20f, 0.4f, 0f), 0.032f, neonTubeMat, dimTubes);
            AddTubeSeg(neonRoot.transform, new Vector3(0.75f,  0.0f, 0f), new Vector3(1.12f, 0.0f, 0f), 0.032f, neonTubeMat, dimTubes);
            AddTubeSeg(neonRoot.transform, new Vector3(0.75f, -0.4f, 0f), new Vector3(1.20f, -0.4f, 0f), 0.032f, neonTubeMat, dimTubes);
            // L (subtle dimmer buzz)
            AddTubeSeg(neonRoot.transform, new Vector3(1.50f, -0.4f, 0f), new Vector3(1.50f, 0.4f, 0f), 0.032f, neonTubeMat, dimTubes);
            AddTubeSeg(neonRoot.transform, new Vector3(1.50f, -0.4f, 0f), new Vector3(1.95f, -0.4f, 0f), 0.032f, neonTubeMat, dimTubes);

            var flicker = neonRoot.AddComponent<NeonSignFlicker>();
            var fso = new SerializedObject(flicker);
            var neonKey = GameObject.Find("MotelNeon_KeyLight");
            if (neonKey != null) fso.FindProperty("neonLight").objectReferenceValue = neonKey.GetComponent<Light>();
            var dArr = fso.FindProperty("dimTubeRenderers");
            dArr.arraySize = dimTubes.Count;
            for (int i = 0; i < dimTubes.Count; i++) dArr.GetArrayElementAtIndex(i).objectReferenceValue = dimTubes[i];
            fso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return "OK: Phase 2 complete! WetCrackedAsphaltLot, WeatheredLapSiding, FrostedWindow, 3D Tube MOTEL Neon + Lattice + Flicker.";
        }
    }
}
