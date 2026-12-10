using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace UltraRealism.Editor
{
    public static class Phase6_7_VehiclesAndCharacters
    {
        static Material MakeURPLit(string path, Color col, float smooth, float metal, float clearCoat = 0f)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (clearCoat > 0.01f)
            {
                m.SetFloat("_ClearCoatMask", clearCoat);
                m.SetFloat("_ClearCoatSmoothness", 0.95f);
                m.EnableKeyword("_CLEARCOAT");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        [MenuItem("Tools/UltraRealism/Phase 6 & 7 - Setup Vehicles & Characters")]
        public static string Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Main_Redesign.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main_Redesign.unity", OpenSceneMode.Single);

            // 1. Clean up duplicate old MOTEL sign in Environment_Motel & tone down palm specular
            var palmMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_PalmFoliage.mat");
            if (palmMat != null)
            {
                palmMat.SetColor("_BaseColor", new Color(0.05f, 0.11f, 0.05f));
                palmMat.SetFloat("_Smoothness", 0.10f);
                EditorUtility.SetDirty(palmMat);
            }

            var motel = GameObject.Find("Environment_Motel");
            if (motel != null)
            {
                foreach (Transform t in motel.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "BézierCurve" || t.name.Contains("Neon") || t.name.Contains("MOTEL"))
                    {
                        var mr = t.GetComponent<MeshRenderer>();
                        if (mr != null) mr.enabled = false;
                    }
                }
            }

            // 2. Hero Car: BlackGullwing300SL -> Pale Cream-Yellow (#cfc89a) Clear-Coat + Chrome + Exhaust
            var creamPaint = MakeURPLit("Assets/_UltraRealism/Materials/Mat_GullwingCreamPaint.mat", new Color(0.812f, 0.784f, 0.604f), 0.88f, 0.12f, 1.0f);
            var chromeMat  = MakeURPLit("Assets/_UltraRealism/Materials/Mat_CarChrome.mat", new Color(0.86f, 0.88f, 0.90f), 0.94f, 1.0f);

            var gw = GameObject.Find("BlackGullwing300SL");
            if (gw != null)
            {
                foreach (Transform t in gw.GetComponentsInChildren<Transform>(true))
                {
                    string ln = t.name.ToLowerInvariant();
                    var mr = t.GetComponent<MeshRenderer>();
                    if (mr == null) continue;
                    if (ln.Contains("body") || ln.Contains("door_left") || ln.Contains("door_right"))
                        mr.sharedMaterial = creamPaint;
                    else if (ln.Contains("bumper") || ln.Contains("logo"))
                        mr.sharedMaterial = chromeMat;
                }

                // Car exhaust vapour
                var oldExh = gw.transform.Find("CarExhaustVFX");
                if (oldExh != null) Object.DestroyImmediate(oldExh.gameObject);
                var eGo = new GameObject("CarExhaustVFX");
                eGo.transform.SetParent(gw.transform, false);
                eGo.transform.localPosition = new Vector3(-0.42f, 0.24f, -2.05f);
                var eps = eGo.AddComponent<ParticleSystem>();
                var em = eps.main;
                em.loop = true;
                em.startLifetime = 1.4f;
                em.startSpeed = 0.6f;
                em.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
                em.startColor = new Color(0.80f, 0.85f, 0.92f, 0.16f);
                em.maxParticles = 40;
                var ee = eps.emission;
                ee.rateOverTime = 10f;
                var epsr = eGo.GetComponent<ParticleSystemRenderer>();
                var snowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SnowflakeSoftURP.mat");
                if (epsr != null && snowMat != null) epsr.sharedMaterial = snowMat;
            }

            // 3. Second Car: MotelVintageMercedes -> Dark Navy Glossy (#0e1828) Clear-Coat
            var navyPaint = MakeURPLit("Assets/_UltraRealism/Materials/Mat_SedanNavyPaint.mat", new Color(0.055f, 0.094f, 0.157f), 0.92f, 0.18f, 1.0f);
            var sedan = GameObject.Find("MotelVintageMercedes");
            if (sedan != null)
            {
                sedan.transform.position = new Vector3(-11.2f, 0.08f, 3.6f);
                sedan.transform.rotation = Quaternion.Euler(0f, -72f, 0f);
                foreach (Transform t in sedan.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.ToLowerInvariant().Contains("mb_base"))
                    {
                        var mr = t.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = navyPaint;
                    }
                }
            }

            // 4. Player: Royal-Blue Varsity Jacket (#1a4388) & Frame A Foreground Position
            var varsityMat = MakeURPLit("Assets/_UltraRealism/Materials/Mat_PlayerVarsityBlue.mat", new Color(0.102f, 0.263f, 0.533f), 0.42f, 0.0f);
            var player = GameObject.Find("Player");
            if (player != null)
            {
                player.transform.position = new Vector3(-2.8f, 0.08f, 6.8f);
                player.transform.rotation = Quaternion.Euler(0f, 165f, 0f);
                foreach (var smr in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.gameObject.name.ToLowerInvariant().Contains("upper") || smr.gameObject.name.ToLowerInvariant().Contains("jacket"))
                        smr.sharedMaterial = varsityMat;
                }
            }

            // 5. Porch NPC 1 Phone Glow (warm-cool glow on seated woman)
            var oldPhone = GameObject.Find("NPC1_PhoneGlow");
            if (oldPhone != null) Object.DestroyImmediate(oldPhone);
            var phoneLight = new GameObject("NPC1_PhoneGlow");
            phoneLight.transform.position = new Vector3(1.85f, 1.15f, -2.9f);
            var pl = phoneLight.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.75f, 0.88f, 1.0f);
            pl.intensity = 1.8f;
            pl.range = 2.8f;
            pl.shadows = LightShadows.None;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return "OK: Phase 6 & 7 complete! Gullwing cream clear-coat + exhaust, Navy sedan, Royal-Blue player, Duplicate neon hidden, NPC1 phone glow.";
        }
    }
}
