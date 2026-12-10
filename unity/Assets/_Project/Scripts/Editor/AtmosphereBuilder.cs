using DistopiaGames.Stillness.Atmosphere;
using DistopiaGames.Stillness.Audio;
using DistopiaGames.Stillness.VFX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DistopiaGames.Stillness.Editor
{
    public static class AtmosphereBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main_Redesign.unity";

        [MenuItem("Distopia Games/Redesign/Phase 4 - Build Atmosphere & Lighting")]
        public static void BuildAtmospherePhase4()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            SetupBlueHourFogAndLighting();
            SetupPracticalLightsAndHalos();
            SetupPostProcessing();
            Setup3LayerSnowAndBreath();
            SetupWetAsphaltReflectionProbe();
            SetupAudioAndFootprints();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Phase4] Atmosphere, lighting, 3-layer snow, breath vapor, footprints, and procedural audio complete.");
        }

        private static void SetupBlueHourFogAndLighting()
        {
            Color fogCol = new Color(0.065f, 0.088f, 0.125f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = 0.026f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.11f, 0.15f, 0.24f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.09f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.035f, 0.05f);

            var moon = GameObject.Find("MoonLight")?.GetComponent<Light>();
            if (moon != null)
            {
                moon.color = new Color(0.55f, 0.70f, 0.95f);
                moon.intensity = 0.24f;
                moon.shadows = LightShadows.Soft;
            }

            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = fogCol;
                cam.farClipPlane = 85f;
            }
        }

        private static void SetupPracticalLightsAndHalos()
        {
            var neon = GameObject.Find("MotelNeonLight");
            if (neon != null)
            {
                var l = neon.GetComponent<Light>();
                l.color = new Color(1.0f, 0.20f, 0.12f);
                l.intensity = 4.2f;
                l.range = 20f;
                if (neon.GetComponent<FlickeringLight>() == null) neon.AddComponent<FlickeringLight>();
                AttachLightHalo(neon.transform, new Color(1f, 0.22f, 0.14f, 0.28f), 4.5f);
            }

            for (int i = 1; i <= 3; i++)
            {
                var porch = GameObject.Find($"PorchLight_{i}");
                if (porch != null)
                {
                    var l = porch.GetComponent<Light>();
                    l.color = new Color(1.0f, 0.72f, 0.40f);
                    l.intensity = 2.0f;
                    l.range = 12f;
                    AttachLightHalo(porch.transform, new Color(1f, 0.76f, 0.42f, 0.22f), 2.2f);
                    if (i == 3 && porch.GetComponent<FlickeringLight>() == null)
                    {
                        porch.AddComponent<FlickeringLight>();
                    }
                }
            }
        }

        private static void AttachLightHalo(Transform parent, Color tint, float scale)
        {
            var old = parent.Find("LightHalo");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.name = "LightHalo";
            halo.transform.SetParent(parent, false);
            halo.transform.localScale = Vector3.one * scale;

            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            var mat = new Material(pShader);
            var softTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AutoTextures/SnowflakeSoft.png");
            if (softTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", softTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3100;
            halo.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void SetupPostProcessing()
        {
            string profilePath = "Assets/_Project/Settings/RedesignVolumeProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath) != null)
            {
                AssetDatabase.DeleteAsset(profilePath);
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.15f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.55f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.72f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.36f;

            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.overrideState = true; grain.intensity.value = 0.22f;

            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.overrideState = true; ca.intensity.value = 0.08f;

            var caColor = profile.Add<ColorAdjustments>(true);
            caColor.saturation.overrideState = true; caColor.saturation.value = -16f;
            caColor.colorFilter.overrideState = true; caColor.colorFilter.value = new Color(0.88f, 0.94f, 1.0f);

            AssetDatabase.CreateAsset(profile, profilePath);

            var volGo = GameObject.Find("PostProcessVolume");
            if (volGo != null)
            {
                volGo.GetComponent<Volume>().sharedProfile = profile;
            }
        }

        private static void Setup3LayerSnowAndBreath()
        {
            var cam = Camera.main;
            if (cam == null) return;

            var snowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AutoTextures/SnowParticleMat.mat");
            ConfigureSnowLayer(cam.transform, "SnowfallSystem", 0.06f, 0.12f, 2.2f, 120f, 350, 14f, snowMat);
            ConfigureSnowLayer(cam.transform, "Snow_MidLayer", 0.04f, 0.08f, 1.7f, 140f, 400, 26f, snowMat);
            ConfigureSnowLayer(cam.transform, "Snow_FarLayer", 0.025f, 0.05f, 1.3f, 160f, 450, 42f, snowMat);

            // Cold breath vapor on Player mouth
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var oldBreath = player.transform.Find("BreathVapor");
                if (oldBreath != null) Object.DestroyImmediate(oldBreath.gameObject);
                var breath = new GameObject("BreathVapor");
                breath.transform.SetParent(player.transform, false);
                breath.transform.localPosition = new Vector3(0f, 1.56f, 0.16f);
                var ps = breath.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = 1.1f;
                main.startSpeed = 0.45f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                main.startColor = new Color(0.90f, 0.94f, 1.0f, 0.16f);
                main.maxParticles = 24;
                var em = ps.emission;
                em.rateOverTime = 5f;
                if (snowMat != null) breath.GetComponent<ParticleSystemRenderer>().sharedMaterial = snowMat;
            }
        }

        private static void ConfigureSnowLayer(
            Transform parent, string name, float minSize, float maxSize,
            float speed, float rate, int maxP, float boxWidth, Material mat)
        {
            var existing = parent.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 7f, boxWidth * 0.4f);

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 5.5f;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new Color(0.94f, 0.97f, 1f, 0.68f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxP;

            var em = ps.emission;
            em.rateOverTime = rate;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(boxWidth, 1f, boxWidth);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.55f;
            noise.frequency = 0.65f;

            if (mat != null) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        }

        private static void SetupWetAsphaltReflectionProbe()
        {
            var old = GameObject.Find("MotelReflectionProbe");
            if (old != null) Object.DestroyImmediate(old);

            var go = new GameObject("MotelReflectionProbe");
            go.transform.position = new Vector3(-6f, 2.2f, 4.5f);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = new Vector3(48f, 12f, 24f);
            probe.resolution = 256;
        }

        private static void SetupAudioAndFootprints()
        {
            var oldSys = GameObject.Find("AtmosphereSystems");
            if (oldSys != null) Object.DestroyImmediate(oldSys);

            var root = new GameObject("AtmosphereSystems");
            root.AddComponent<ProceduralHorrorAudio>();
            var fpSys = root.AddComponent<SnowFootprintSystem>();

            var fpMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AutoTextures/SnowParticleMat.mat");
            if (fpMat != null)
            {
                var so = new SerializedObject(fpSys);
                var prop = so.FindProperty("footprintMaterial");
                if (prop != null) { prop.objectReferenceValue = fpMat; so.ApplyModifiedPropertiesWithoutUndo(); }
            }

            // Reverb zones (forest vs motel porch)
            var forestRev = new GameObject("Reverb_Forest").AddComponent<AudioReverbZone>();
            forestRev.transform.SetParent(root.transform, false);
            forestRev.reverbPreset = AudioReverbPreset.Forest;
            forestRev.minDistance = 40f;
            forestRev.maxDistance = 180f;
        }
    }
}
