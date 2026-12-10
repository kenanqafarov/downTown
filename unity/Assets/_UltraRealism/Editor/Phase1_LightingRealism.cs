using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UltraRealism.Lighting;

namespace UltraRealism.Editor
{
    public static class Phase1_LightingRealism
    {
        [MenuItem("Tools/UltraRealism/Phase 1 - Setup Lighting Realism (URP)")]
        public static string Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Main_Redesign.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main_Redesign.unity", OpenSceneMode.Single);

            // 1. Blue-hour Trilight Ambient (never crushed pure black)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.11f, 0.18f, 0.24f);     // ~#1c2e3d
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.25f, 0.30f); // ~#2e404d
            RenderSettings.ambientGroundColor = new Color(0.043f, 0.078f, 0.106f); // ~#0b141b
            RenderSettings.ambientIntensity = 0.72f;
            RenderSettings.reflectionIntensity = 1.0f;

            // 2. Moon/Sky Directional Key
            var moon = GameObject.Find("MoonLight");
            if (moon == null) moon = new GameObject("MoonLight");
            moon.transform.rotation = Quaternion.Euler(34f, 145f, 0f);
            var dl = moon.GetComponent<Light>();
            if (dl == null) dl = moon.AddComponent<Light>();
            dl.type = LightType.Directional;
            dl.color = new Color(0.435f, 0.549f, 1.0f); // #6f8cff
            dl.intensity = 0.42f;
            dl.shadows = LightShadows.Soft;
            dl.shadowStrength = 0.65f;

            // 3. Dedicated UltraRealism_Lights rig (Porch 2700K, Windows 6500K, Neon, Parking Probe)
            var oldRig = GameObject.Find("UltraRealism_LightingRig");
            if (oldRig != null) Object.DestroyImmediate(oldRig);
            var rig = new GameObject("UltraRealism_LightingRig");

            // Budget Manager
            rig.AddComponent<LightBudgetManager>();

            // Porch 2700K warm tungsten SpotLights (#ffb46b)
            float[] porchX = { -7.5f, -3.5f, 0.5f, 4.5f, 7.2f };
            for (int i = 0; i < porchX.Length; i++)
            {
                var pObj = new GameObject($"PorchPendantSpot_{i + 1}");
                pObj.transform.SetParent(rig.transform, false);
                pObj.transform.position = new Vector3(porchX[i], 2.95f, -2.55f);
                pObj.transform.rotation = Quaternion.Euler(78f, 180f, 0f);
                var sl = pObj.AddComponent<Light>();
                sl.type = LightType.Spot;
                sl.color = new Color(1.0f, 0.706f, 0.420f); // ~2700K #ffb46b
                sl.intensity = 22f;
                sl.range = 10.5f;
                sl.spotAngle = 72f;
                sl.innerSpotAngle = 32f;
                sl.shadows = (i == 1 || i == 2) ? LightShadows.Soft : LightShadows.None;
            }

            // Cold fluorescent 6500K Window Lights (#cfeaff)
            Vector3[] winPos = { new Vector3(-1.2f, 1.95f, -3.55f), new Vector3(2.2f, 1.95f, -3.55f) };
            for (int i = 0; i < winPos.Length; i++)
            {
                var wObj = new GameObject($"WindowFluorescentLight_{i + 1}");
                wObj.transform.SetParent(rig.transform, false);
                wObj.transform.position = winPos[i];
                var wl = wObj.AddComponent<Light>();
                wl.type = LightType.Point;
                wl.color = new Color(0.812f, 0.918f, 1.0f); // ~6500K #cfeaff
                wl.intensity = 10.5f;
                wl.range = 10.0f;
                wl.shadows = LightShadows.None;
            }

            // Red-pink Neon Sign Light (#ff2d55 / #ff4a5c)
            var neonObj = new GameObject("MotelNeon_KeyLight");
            neonObj.transform.SetParent(rig.transform, false);
            neonObj.transform.position = new Vector3(2.8f, 4.35f, -1.65f);
            var nl = neonObj.AddComponent<Light>();
            nl.type = LightType.Point;
            nl.color = new Color(1.0f, 0.176f, 0.333f); // #ff2d55
            nl.intensity = 34f;
            nl.range = 24f;
            nl.shadows = LightShadows.None;

            // Parking lot Reflection Probe (box-projected for wet asphalt & car paint)
            var probeObj = new GameObject("ParkingWetReflectionProbe");
            probeObj.transform.SetParent(rig.transform, false);
            probeObj.transform.position = new Vector3(1.5f, 1.8f, 4.5f);
            var rp = probeObj.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.size = new Vector3(44f, 14f, 28f);
            rp.resolution = 256;
            rp.boxProjection = true;
            rp.intensity = 1.15f;

            // 4. URP Volume Profile (ACES, Bloom, LiftGammaGain, Vignette, FilmGrain, ChromaticAberration, WhiteBalance)
            string volPath = "Assets/_UltraRealism/Volumes/UltraRealism_URP_Volume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, volPath);
            }

            T GetOrAdd<T>() where T : VolumeComponent
            {
                if (!profile.TryGet<T>(out var comp))
                    comp = profile.Add<T>(true);
                return comp;
            }

            var tm = GetOrAdd<Tonemapping>();
            tm.mode.Override(TonemappingMode.ACES);

            var bloom = GetOrAdd<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.58f);
            bloom.scatter.Override(0.74f);
            bloom.tint.Override(new Color(1.0f, 0.90f, 0.92f));

            var ca = GetOrAdd<ColorAdjustments>();
            ca.postExposure.Override(0.20f);
            ca.contrast.Override(14f);
            ca.saturation.Override(-8f);

            var lgg = GetOrAdd<LiftGammaGain>();
            lgg.lift.Override(new Vector4(0.98f, 1.01f, 1.04f, 0.015f)); // lift blacks to blue-teal #07090c
            lgg.gamma.Override(new Vector4(1.0f, 1.0f, 1.0f, 0.0f));
            lgg.gain.Override(new Vector4(1.0f, 1.0f, 1.0f, 0.0f));

            var wb = GetOrAdd<WhiteBalance>();
            wb.temperature.Override(-10f);
            wb.tint.Override(2f);

            var vig = GetOrAdd<Vignette>();
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.45f);

            var fg = GetOrAdd<FilmGrain>();
            fg.type.Override(FilmGrainLookup.Thin1);
            fg.intensity.Override(0.15f);

            var chr = GetOrAdd<ChromaticAberration>();
            chr.intensity.Override(0.045f);

            EditorUtility.SetDirty(profile);

            var volGo = GameObject.Find("PostProcessVolume");
            if (volGo == null)
            {
                volGo = new GameObject("PostProcessVolume");
                var v = volGo.AddComponent<Volume>();
                v.isGlobal = true;
            }
            var vol = volGo.GetComponent<Volume>();
            if (vol != null) vol.sharedProfile = profile;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return "OK: Phase 1 Lighting_Realism (URP) applied! MoonKey, 5x 2700K Porch Spots, 2x 6500K Windows, Neon Key, ReflectionProbe, ACES Volume.";
        }
    }
}
