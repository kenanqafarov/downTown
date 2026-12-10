using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UltraRealism.Weather;

namespace UltraRealism.Editor
{
    public static class Phase4_5_WeatherAndSnow
    {
        static WeatherProfileSO MakeProfile(string name, WeatherState st, float fogD, Color fogC, float exp, float wet, float rain, float snowAmt, float snowInt, float fric)
        {
            string path = $"Assets/_UltraRealism/Settings/Weather_{name}.asset";
            var p = AssetDatabase.LoadAssetAtPath<WeatherProfileSO>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<WeatherProfileSO>();
                AssetDatabase.CreateAsset(p, path);
            }
            p.state = st;
            p.fogDensity = fogD;
            p.fogColor = fogC;
            p.exposureBias = exp;
            p.wetness = wet;
            p.rainIntensity = rain;
            p.snowAmount = snowAmt;
            p.snowIntensity = snowInt;
            p.surfaceFrictionScale = fric;
            EditorUtility.SetDirty(p);
            return p;
        }

        static ParticleSystem MakeRainLayer(Transform parent, string name, float speed, float sizeX, float sizeY, float alpha, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.6f;
            main.startSpeed = speed;
            main.startSize3D = true;
            main.startSizeX = sizeX;
            main.startSizeY = sizeY;
            main.startSizeZ = sizeX;
            main.startColor = new Color(0.75f, 0.85f, 0.95f, alpha);
            main.maxParticles = 3500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emit = ps.emission;
            emit.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 2f, 26f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = 1.6f;
            vel.y = -speed;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null && mat != null)
            {
                psr.sharedMaterial = mat;
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.lengthScale = 4.5f;
            }
            return ps;
        }

        [MenuItem("Tools/UltraRealism/Phase 4 & 5 - Setup Weather, Rain & Snow")]
        public static string Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Main_Redesign.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main_Redesign.unity", OpenSceneMode.Single);

            Color fogBlue = new Color(0.239f, 0.322f, 0.376f);
            var pFog       = MakeProfile("Fog",       WeatherState.Fog,       0.042f, fogBlue,                          0.20f, 0.65f, 0.00f, 0.00f, 0.00f, 0.70f);
            var pLightRain = MakeProfile("LightRain", WeatherState.LightRain, 0.048f, fogBlue * 0.95f,                  0.15f, 0.85f, 0.45f, 0.00f, 0.00f, 0.60f);
            var pHeavyRain = MakeProfile("HeavyRain", WeatherState.HeavyRain, 0.058f, fogBlue * 0.85f,                  0.10f, 1.00f, 1.00f, 0.00f, 0.00f, 0.50f);
            var pLightSnow = MakeProfile("LightSnow", WeatherState.LightSnow, 0.052f, new Color(0.28f, 0.36f, 0.43f),   0.05f, 0.25f, 0.00f, 0.55f, 0.55f, 0.35f);
            var pSnowstorm = MakeProfile("Snowstorm", WeatherState.Snowstorm, 0.075f, new Color(0.32f, 0.40f, 0.48f),  -0.05f, 0.05f, 0.00f, 1.00f, 1.00f, 0.20f);

            var oldWm = GameObject.Find("UltraRealism_WeatherManager");
            if (oldWm != null) Object.DestroyImmediate(oldWm);
            var wmGo = new GameObject("UltraRealism_WeatherManager");

            var snowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SnowflakeSoftURP.mat");
            var rainNear = MakeRainLayer(wmGo.transform, "Rain_Near", 14f, 0.018f, 0.28f, 0.35f, snowMat);
            var rainMid  = MakeRainLayer(wmGo.transform, "Rain_Mid",  12f, 0.014f, 0.22f, 0.22f, snowMat);

            var wm = wmGo.AddComponent<WeatherManager>();
            wmGo.AddComponent<SnowDeformationTracker>();

            var so = new SerializedObject(wm);
            var pArr = so.FindProperty("profiles");
            pArr.arraySize = 5;
            pArr.GetArrayElementAtIndex(0).objectReferenceValue = pFog;
            pArr.GetArrayElementAtIndex(1).objectReferenceValue = pLightRain;
            pArr.GetArrayElementAtIndex(2).objectReferenceValue = pHeavyRain;
            pArr.GetArrayElementAtIndex(3).objectReferenceValue = pLightSnow;
            pArr.GetArrayElementAtIndex(4).objectReferenceValue = pSnowstorm;
            so.FindProperty("rainNear").objectReferenceValue = rainNear;
            so.FindProperty("rainMid").objectReferenceValue = rainMid;
            var snowFall = GameObject.Find("SnowfallSystem");
            if (snowFall != null) so.FindProperty("snowSystem").objectReferenceValue = snowFall.GetComponent<ParticleSystem>();
            var vol = GameObject.Find("PostProcessVolume");
            if (vol != null) so.FindProperty("globalVolume").objectReferenceValue = vol.GetComponent<Volume>();
            so.ApplyModifiedPropertiesWithoutUndo();

            // Cold breath vapour on Player
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var oldBreath = player.transform.Find("ColdBreathVFX");
                if (oldBreath != null) Object.DestroyImmediate(oldBreath.gameObject);
                var bGo = new GameObject("ColdBreathVFX");
                bGo.transform.SetParent(player.transform, false);
                bGo.transform.localPosition = new Vector3(0f, 1.56f, 0.20f);
                var bps = bGo.AddComponent<ParticleSystem>();
                var bm = bps.main;
                bm.loop = true;
                bm.startLifetime = 1.1f;
                bm.startSpeed = 0.45f;
                bm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
                bm.startColor = new Color(0.85f, 0.90f, 0.96f, 0.14f);
                bm.maxParticles = 24;
                var be = bps.emission;
                be.rateOverTime = 4f;
                var bpsr = bGo.GetComponent<ParticleSystemRenderer>();
                if (bpsr != null && snowMat != null) bpsr.sharedMaterial = snowMat;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return "OK: Phase 4 & 5 complete! WeatherManager (1-5 keys), 5 profiles, Rain_Near/Mid, SnowDeformationTracker, ColdBreathVFX.";
        }
    }
}
