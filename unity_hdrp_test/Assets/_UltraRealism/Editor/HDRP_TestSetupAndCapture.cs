using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace UltraRealism.Editor
{
    public static class HDRP_TestSetupAndCapture
    {
        static void CaptureCamera(Camera cam, Vector3 pos, Vector3 target, float fov, string outPath)
        {
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation((target - pos).normalized, Vector3.up));
            cam.fieldOfView = fov;
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGBHalf);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        public static void RunBatch()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main_Redesign.unity", OpenSceneMode.Single);

            // 1. Create & assign HDRenderPipelineAsset
            string hdrpPath = "Assets/_UltraRealism/Settings/HDRP_TestAsset.asset";
            var hdrpAsset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(hdrpPath);
            if (hdrpAsset == null)
            {
                hdrpAsset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(hdrpAsset, hdrpPath);
            }
            GraphicsSettings.defaultRenderPipeline = hdrpAsset;
            QualitySettings.renderPipeline = hdrpAsset;

            // 2. Convert URP/Lit & URP/Unlit materials to HDRP/Lit & HDRP/Unlit
            Shader hdrpLit = Shader.Find("HDRP/Lit");
            Shader hdrpUnlit = Shader.Find("HDRP/Unlit");
            Shader hdrpTerrain = Shader.Find("HDRP/TerrainLit");

            int converted = 0;
            var seenMats = new HashSet<Material>();
            foreach (var r in GameObject.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seenMats.Add(m)) continue;
                    string sn = m.shader != null ? m.shader.name : "";
                    if (sn.Contains("Universal Render Pipeline/Lit") && hdrpLit != null)
                    {
                        Texture baseMap = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                        Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                        Texture bumpMap = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                        float smooth = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.4f;
                        float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
                        Color emitCol = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;

                        m.shader = hdrpLit;
                        if (baseMap != null) m.SetTexture("_BaseColorMap", baseMap);
                        m.SetColor("_BaseColor", baseCol);
                        if (bumpMap != null) { m.SetTexture("_NormalMap", bumpMap); m.EnableKeyword("_NORMALMAP"); }
                        m.SetFloat("_Smoothness", smooth);
                        m.SetFloat("_Metallic", metal);
                        if (emitCol.maxColorComponent > 0.01f)
                        {
                            m.EnableKeyword("_EMISSION");
                            m.SetColor("_EmissiveColor", emitCol * 400f);
                        }
                        EditorUtility.SetDirty(m);
                        converted++;
                    }
                    else if (sn.Contains("Universal Render Pipeline/Unlit") && hdrpUnlit != null)
                    {
                        Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                        m.shader = hdrpUnlit;
                        m.SetColor("_UnlitColor", baseCol * 60f);
                        EditorUtility.SetDirty(m);
                        converted++;
                    }
                }
            }

            // Wet cracked asphalt replacement in HDRP (high smoothness puddle look)
            var apron = GameObject.Find("UltraRealism_WetAsphaltLot");
            if (apron != null && hdrpLit != null)
            {
                var mr = apron.GetComponent<MeshRenderer>();
                var wetMat = new Material(hdrpLit);
                wetMat.SetColor("_BaseColor", new Color(0.055f, 0.062f, 0.072f));
                wetMat.SetFloat("_Smoothness", 0.90f);
                wetMat.SetFloat("_Metallic", 0.08f);
                AssetDatabase.CreateAsset(wetMat, "Assets/_UltraRealism/Materials/HDRP_WetAsphaltTest.mat");
                mr.sharedMaterial = wetMat;
            }

            if (Terrain.activeTerrain != null && hdrpTerrain != null)
            {
                var tMat = new Material(hdrpTerrain);
                AssetDatabase.CreateAsset(tMat, "Assets/_UltraRealism/Materials/HDRP_TerrainTest.mat");
                Terrain.activeTerrain.materialTemplate = tMat;
            }

            // 3. Configure HDRP Physical Lights
            foreach (var l in GameObject.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                var hd = l.GetComponent<HDAdditionalLightData>();
                if (hd == null) hd = l.gameObject.AddComponent<HDAdditionalLightData>();
                if (l.type == LightType.Directional)
                {
                    hd.intensity = 5.0f; // lux
                    hd.volumetricDimmer = 1.0f;
                }
                else if (l.gameObject.name.Contains("Neon"))
                {
                    hd.intensity = 6500f; // lumen
                    hd.volumetricDimmer = 4.0f;
                }
                else if (l.gameObject.name.Contains("Porch"))
                {
                    hd.intensity = 950f; // lumen
                    hd.volumetricDimmer = 2.5f;
                }
                else if (l.gameObject.name.Contains("Window"))
                {
                    hd.intensity = 3000f;
                }
            }

            // 4. HDRP Global Volume (Volumetric Fog + SSR + Fixed Exposure + ACES + Bloom)
            var volGo = GameObject.Find("PostProcessVolume");
            if (volGo == null) volGo = new GameObject("PostProcessVolume");
            var vol = volGo.GetComponent<Volume>();
            if (vol == null) vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;

            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, "Assets/_UltraRealism/Volumes/HDRP_TestVolume.asset");

            var fog = prof.Add<Fog>(true);
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(true);
            fog.meanFreePath.Override(42f);
            fog.anisotropy.Override(0.62f);
            fog.albedo.Override(new Color(0.24f, 0.32f, 0.38f));
            fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.tint.Override(new Color(0.24f, 0.32f, 0.38f));
            fog.maximumHeight.Override(28f);

            var sky = prof.Add<VisualEnvironment>(true);
            sky.skyType.Override((int)SkyType.Gradient);
            var gradSky = prof.Add<GradientSky>(true);
            gradSky.top.Override(new Color(0.02f, 0.04f, 0.07f));
            gradSky.middle.Override(new Color(0.06f, 0.10f, 0.14f));
            gradSky.bottom.Override(new Color(0.03f, 0.05f, 0.07f));

            var exp = prof.Add<Exposure>(true);
            exp.mode.Override(ExposureMode.Fixed);
            exp.fixedExposure.Override(6.5f);

            var ssr = prof.Add<ScreenSpaceReflection>(true);
            ssr.enabled.Override(true);

            var tm = prof.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            var bloom = prof.Add<Bloom>(true);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.45f);

            EditorUtility.SetDirty(prof);
            vol.sharedProfile = prof;

            // Camera HDAdditionalCameraData
            var cam = Camera.main;
            if (cam != null)
            {
                if (cam.GetComponent<HDAdditionalCameraData>() == null)
                    cam.gameObject.AddComponent<HDAdditionalCameraData>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            // 5. Capture Frame A & Frame B + Measure Frame Time
            if (cam != null)
            {
                string capDir = Path.GetFullPath(Path.Combine(Application.dataPath, "_UltraRealism/Captures"));
                Directory.CreateDirectory(capDir);
                CaptureCamera(cam, new Vector3(-3.2f, 1.85f, 11.2f), new Vector3(1.2f, 1.55f, -2.5f), 42f, Path.Combine(capDir, "FrameA_HDRP.png"));
                CaptureCamera(cam, new Vector3(1.8f, 0.95f, 5.4f), new Vector3(4.1f, 1.45f, -2.0f), 34f, Path.Combine(capDir, "FrameB_HDRP.png"));

                cam.transform.SetPositionAndRotation(new Vector3(-3.2f, 1.85f, 11.2f), Quaternion.LookRotation((new Vector3(1.2f, 1.55f, -2.5f) - new Vector3(-3.2f, 1.85f, 11.2f)).normalized));
                cam.Render();
                var sw = new Stopwatch();
                double total = 0;
                for (int i = 0; i < 20; i++)
                {
                    sw.Restart();
                    cam.Render();
                    sw.Stop();
                    total += sw.Elapsed.TotalMilliseconds;
                }
                double avgMs = total / 20.0;
                UnityEngine.Debug.Log($"[HDRP_TEST_RESULT] ConvertedMats={converted}, avgMs={avgMs:F2} ({1000.0/avgMs:F1} FPS), drawCalls={UnityStats.drawCalls}, setPass={UnityStats.setPassCalls}, tris={UnityStats.triangles:N0}, gfxMemMB={UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver()/(1024f*1024f):F1}");
            }
        }
    }
}
