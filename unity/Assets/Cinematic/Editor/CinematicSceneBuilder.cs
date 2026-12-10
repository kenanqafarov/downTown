using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CinematicVideo;
using DistopiaGames.Stillness;
using DistopiaGames.Stillness.Player;
using DistopiaGames.Stillness.Vehicles;
using DistopiaGames.Stillness.Interaction;
using UltraRealism.CameraSystem;
using UltraRealism.Performance;
using UltraRealism.Weather;

namespace CinematicVideo.Editor
{
    public static class CinematicSceneBuilder
    {
        static float GetMainRoadZ(float wx) => 5.5f + Mathf.Sin(wx * 0.022f) * 14.0f;

        static Material MakeConeMat(string path, Color col)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Generated/tex_ground_mist.png");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f); // Additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3060;
            EditorUtility.SetDirty(m);
            return m;
        }

        [MenuItem("Tools/Cinematic/Build CinematicVideo Scene")]
        public static string Build()
        {
            string srcScene = "Assets/_Project/Scenes/Main_Redesign.unity";
            string dstScene = "Assets/Cinematic/CinematicVideo.unity";
            AssetDatabase.CopyAsset(srcScene, dstScene);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(dstScene, OpenSceneMode.Single);

            void DisableAll<T>() where T : MonoBehaviour
            {
                foreach (var c in GameObject.FindObjectsByType<T>(FindObjectsInactive.Include))
                    c.enabled = false;
            }
            DisableAll<PlayerController>();
            DisableAll<SurvivalPlayerController>();
            DisableAll<VintageCarController>();
            DisableAll<GTACameraController>();
            DisableAll<HorrorHUD>();
            DisableAll<MotelDoorInteractable>();
            DisableAll<CinematicCameraDirector>();
            DisableAll<AdaptivePerformanceGovernor>();
            DisableAll<WeatherManager>();

            // Roadside coordinates on the snowy forest road
            float roadX = -58.0f;
            float roadZ = GetMainRoadZ(roadX); // ~ -7.9m
            Terrain terr = Terrain.activeTerrain;
            float baseY = terr != null ? terr.transform.position.y : 0f;
            float roadY = (terr != null ? terr.SampleHeight(new Vector3(roadX, 0f, roadZ)) : 0f) + baseY;

            // 1. Place Hero Car parked on the snowy roadside shoulder facing +X (east)
            Vector3 carPos = new Vector3(roadX, roadY + 0.06f, roadZ + 0.6f);
            var gw = GameObject.Find("BlackGullwing300SL");
            var player = GameObject.Find("Player");
            if (gw != null)
            {
                gw.transform.position = carPos;
                gw.transform.rotation = Quaternion.Euler(0f, 74f, 0f);
                var rb = gw.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;

                // Bright headlights & taillights ON cutting through the fog
                foreach (var l in gw.GetComponentsInChildren<Light>(true))
                {
                    l.enabled = true;
                    if (l.type == LightType.Spot)
                    {
                        l.intensity = 95f;
                        l.range = 52f;
                        l.spotAngle = 54f;
                    }
                }
                foreach (var r in gw.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name == "LensGlow") r.enabled = true;
                }

                // Subtle volumetric headlight mist cones
                var beamMat = MakeConeMat("Assets/Cinematic/Mat_HeadlightBeamCone.mat", new Color(1.0f, 0.92f, 0.76f, 0.085f));
                for (int i = 0; i < 2; i++)
                {
                    string bName = $"HeadlightCone_{i}";
                    var oldB = gw.transform.Find(bName);
                    if (oldB != null) Object.DestroyImmediate(oldB.gameObject);
                    var cone = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    cone.name = bName;
                    cone.transform.SetParent(gw.transform, false);
                    cone.transform.localPosition = new Vector3(i == 0 ? -0.56f : 0.56f, 0.52f, 5.2f);
                    cone.transform.localRotation = Quaternion.Euler(86f, 0f, 0f);
                    cone.transform.localScale = new Vector3(2.4f, 7.2f, 1f);
                    Object.DestroyImmediate(cone.GetComponent<Collider>());
                    cone.GetComponent<MeshRenderer>().sharedMaterial = beamMat;
                }
            }

            // 2. Character leaning against the CAMERA-FACING side of the car under the streetlight
            Vector3 charPos = carPos + new Vector3(0.0f, 0.0f, -1.05f);
            if (gw != null && player != null)
            {
                charPos = gw.transform.TransformPoint(new Vector3(1.02f, 0.0f, -0.15f));
                charPos.y = (terr != null ? terr.SampleHeight(charPos) : 0f) + baseY;
                player.SetActive(true);
                player.transform.position = charPos;
                // Back/shoulder leaning against camera-facing door, facing outward toward camera/road
                player.transform.rotation = gw.transform.rotation * Quaternion.Euler(0f, 92f, 0f);
                var lean = player.GetComponent<CarLeanPose>();
                if (lean == null) lean = player.AddComponent<CarLeanPose>();
                lean.ApplyPose(0f);
            }

            // Place 2 hero pine trees behind the car in the mist (matching reference silhouette)
            var oldTrees = GameObject.Find("Cinematic_BackdropTrees");
            if (oldTrees != null) Object.DestroyImmediate(oldTrees);
            var treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/tree.fbx");
            if (treePrefab != null)
            {
                var tRoot = new GameObject("Cinematic_BackdropTrees");
                Vector3[] tPos = { carPos + new Vector3(0.8f, -0.2f, 5.2f), carPos + new Vector3(3.8f, -0.2f, 4.6f) };
                for (int i = 0; i < tPos.Length; i++)
                {
                    var ti = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
                    ti.transform.SetParent(tRoot.transform, false);
                    ti.transform.position = tPos[i];
                    ti.transform.rotation = Quaternion.Euler(0f, i * 65f, 0f);
                    ti.transform.localScale = Vector3.one * (i == 0 ? 1.15f : 1.35f);
                }
            }

            // 3. Tall Roadside Streetlight Pole casting warm cone onto snow, car & character
            var oldPole = GameObject.Find("Cinematic_StreetlightRig");
            if (oldPole != null) Object.DestroyImmediate(oldPole);
            var poleRig = new GameObject("Cinematic_StreetlightRig");

            Vector3 poleBase = carPos + new Vector3(-2.6f, -0.05f, 1.8f);
            var woodMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            woodMat.SetColor("_BaseColor", new Color(0.14f, 0.11f, 0.09f));
            woodMat.SetFloat("_Smoothness", 0.18f);
            AssetDatabase.CreateAsset(woodMat, "Assets/Cinematic/Mat_PoleWood.mat");

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(poleRig.transform, false);
            pole.transform.position = poleBase + Vector3.up * 2.9f;
            pole.transform.rotation = Quaternion.Euler(0f, 0f, -3.5f);
            pole.transform.localScale = new Vector3(0.20f, 3.0f, 0.20f);
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.transform.SetParent(poleRig.transform, false);
            arm.transform.position = poleBase + new Vector3(0.75f, 5.55f, -0.45f);
            arm.transform.rotation = Quaternion.Euler(15f, 25f, 0f);
            arm.transform.localScale = new Vector3(0.12f, 0.12f, 1.6f);
            Object.DestroyImmediate(arm.GetComponent<Collider>());
            arm.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            Vector3 lampPos = poleBase + new Vector3(1.1f, 5.35f, -0.9f);
            var lampSpot = new GameObject("Streetlight_Spot");
            lampSpot.transform.SetParent(poleRig.transform, false);
            lampSpot.transform.position = lampPos;
            lampSpot.transform.LookAt(carPos + Vector3.up * 0.4f);
            var sl = lampSpot.AddComponent<Light>();
            sl.type = LightType.Spot;
            sl.color = new Color(1.0f, 0.82f, 0.56f); // Warm sodium/tungsten like reference
            sl.intensity = 115f;
            sl.range = 24f;
            sl.spotAngle = 68f;
            sl.innerSpotAngle = 32f;
            sl.shadows = LightShadows.Soft;

            var bulbMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            bulbMat.SetColor("_BaseColor", new Color(1.0f, 0.85f, 0.62f) * 5.0f);
            AssetDatabase.CreateAsset(bulbMat, "Assets/Cinematic/Mat_StreetlightBulb.mat");
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.transform.SetParent(lampSpot.transform, false);
            bulb.transform.localScale = new Vector3(0.28f, 0.16f, 0.28f);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.GetComponent<MeshRenderer>().sharedMaterial = bulbMat;

            // Volumetric-style streetlight mist cone (matches reference top-left cone!)
            var poleConeMat = MakeConeMat("Assets/Cinematic/Mat_StreetlightCone.mat", new Color(1.0f, 0.86f, 0.64f, 0.13f));
            var poleCone = GameObject.CreatePrimitive(PrimitiveType.Quad);
            poleCone.name = "Streetlight_MistCone";
            poleCone.transform.SetParent(poleRig.transform, false);
            poleCone.transform.position = Vector3.Lerp(lampPos, carPos + Vector3.up * 1.2f, 0.45f);
            poleCone.transform.LookAt(carPos + new Vector3(0f, 1.0f, -8f));
            poleCone.transform.localScale = new Vector3(4.8f, 5.8f, 1f);
            Object.DestroyImmediate(poleCone.GetComponent<Collider>());
            poleCone.GetComponent<MeshRenderer>().sharedMaterial = poleConeMat;

            // 4. Fine, small realistic falling snow (tiny flakes, NO giant balls!)
            foreach (var ps in GameObject.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include))
            {
                if (ps.gameObject.name.ToLowerInvariant().Contains("snow"))
                    ps.gameObject.SetActive(false);
            }

            var oldFine = GameObject.Find("Cinematic_FineSnow");
            if (oldFine != null) Object.DestroyImmediate(oldFine);
            var fineGo = new GameObject("Cinematic_FineSnow");
            fineGo.transform.position = carPos + new Vector3(0f, 7.5f, 0f);
            var fps = fineGo.AddComponent<ParticleSystem>();
            var fMain = fps.main;
            fMain.loop = true;
            fMain.prewarm = true;
            fMain.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.0f);
            fMain.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.036f); // FINE small flakes!
            fMain.startColor = new Color(0.92f, 0.95f, 0.99f, 0.72f);
            fMain.maxParticles = 2400;
            fMain.simulationSpace = ParticleSystemSimulationSpace.World;
            var fEmit = fps.emission;
            fEmit.rateOverTime = 380f;
            var fShape = fps.shape;
            fShape.shapeType = ParticleSystemShapeType.Box;
            fShape.scale = new Vector3(24f, 2.0f, 24f);
            var fVel = fps.velocityOverLifetime;
            fVel.enabled = true;
            fVel.x = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            fVel.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.4f);
            fVel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var fNoise = fps.noise;
            fNoise.enabled = true;
            fNoise.strength = 0.55f;
            fNoise.frequency = 0.55f;
            var fPsr = fineGo.GetComponent<ParticleSystemRenderer>();
            fPsr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SnowflakeSoftURP.mat");

            // 5. Dense misty night fog & atmosphere
            Color fogCol = new Color(0.11f, 0.135f, 0.165f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = 0.056f;
            RenderSettings.ambientIntensity = 0.45f;
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = fogCol;
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.farClipPlane = 85f;
            }

            // 6. Hyper-realistic Filmic Volume Profile
            string gradePath = "Assets/Cinematic/CinematicGradeProfile.asset";
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(gradePath);
            if (prof == null) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, gradePath); }
            T AddOrGet<T>() where T : VolumeComponent => prof.TryGet<T>(out var c) ? c : prof.Add<T>(true);

            AddOrGet<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = AddOrGet<Bloom>();
            bloom.threshold.Override(1.05f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.78f);
            var ca = AddOrGet<ColorAdjustments>();
            ca.postExposure.Override(0.28f); ca.contrast.Override(16f); ca.saturation.Override(-12f);
            var lgg = AddOrGet<LiftGammaGain>();
            lgg.lift.Override(new Vector4(0.95f, 0.99f, 1.03f, 0.0f));
            lgg.gain.Override(new Vector4(1.05f, 1.00f, 0.93f, 0.0f));
            var dof = AddOrGet<DepthOfField>();
            dof.mode.Override(DepthOfFieldMode.Bokeh); dof.aperture.Override(2.4f); dof.focalLength.Override(50f);
            AddOrGet<MotionBlur>().intensity.Override(0.40f);
            AddOrGet<Vignette>().intensity.Override(0.30f);
            AddOrGet<FilmGrain>().intensity.Override(0.18f);
            AddOrGet<ChromaticAberration>().intensity.Override(0.04f);
            EditorUtility.SetDirty(prof);
            var vol = GameObject.Find("PostProcessVolume")?.GetComponent<Volume>();
            if (vol != null) vol.sharedProfile = prof;

            // 7. 7 Side-Observer Cinematic Shots looking at the car & character under the streetlight in the mist
            var oldDir = GameObject.Find("CinematicDirector");
            if (oldDir != null) Object.DestroyImmediate(oldDir);
            var dirGo = new GameObject("CinematicDirector");
            var dir = dirGo.AddComponent<CinematicDirectorAndRecorder>();

            // Single static locked wide camera from afar (matching reference photo)
            dir.shots = new ShotSpec[]
            {
                new ShotSpec {
                    name = "shot_static", durationSec = 14.40f, fov = 54f, focusDistance = 13.5f,
                    startPos = carPos + new Vector3(-1.4f, 1.85f, -13.2f),
                    endPos   = carPos + new Vector3(-1.4f, 1.85f, -13.2f),
                    startLook = carPos + new Vector3(-0.4f, 1.95f, 0.2f),
                    endLook   = carPos + new Vector3(-0.4f, 1.95f, 0.2f)
                }
            };

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return "OK: Snowy roadside streetlight CinematicVideo.unity built!";
        }

        public static void BuildAndRenderBatch()
        {
            Build();
            var cam = Camera.main;
            var dir = GameObject.Find("CinematicDirector")?.GetComponent<CinematicDirectorAndRecorder>();
            if (cam == null || dir == null || dir.shots == null) return;

            var lean = GameObject.Find("Player")?.GetComponent<CarLeanPose>();
            var fineSnow = GameObject.Find("Cinematic_FineSnow")?.GetComponent<ParticleSystem>();
            var exhaust = GameObject.Find("CarExhaustVFX")?.GetComponent<ParticleSystem>();
            if (fineSnow != null) { fineSnow.Simulate(3.0f, true, true); }

            int width = 1080, height = 1920, fps = 30;
            float dt = 1f / fps;
            string baseOut = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Cinematic/renders"));
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var vol = GameObject.Find("PostProcessVolume")?.GetComponent<Volume>();
            DepthOfField dof = null;
            if (vol != null && vol.sharedProfile != null) vol.sharedProfile.TryGet(out dof);

            float elapsed = 0f;
            for (int s = 0; s < dir.shots.Length; s++)
            {
                ShotSpec shot = dir.shots[s];
                string shotDir = System.IO.Path.Combine(baseOut, shot.name);
                System.IO.Directory.CreateDirectory(shotDir);
                int totalFrames = Mathf.Max(1, Mathf.RoundToInt(shot.durationSec * fps));
                cam.fieldOfView = shot.fov;
                if (dof != null) { dof.active = true; dof.focusDistance.Override(shot.focusDistance); }

                for (int f = 0; f < totalFrames; f++)
                {
                    elapsed += dt;
                    if (lean != null) lean.ApplyPose(elapsed);
                    if (fineSnow != null) fineSnow.Simulate(dt, true, false);
                    if (exhaust != null) exhaust.Simulate(dt, true, false);

                    float u = totalFrames > 1 ? (float)f / (totalFrames - 1) : 0f;
                    float eased = Mathf.SmoothStep(0f, 1f, u);
                    Vector3 p = Vector3.Lerp(shot.startPos, shot.endPos, eased);
                    Vector3 look = Vector3.Lerp(shot.startLook, shot.endLook, eased);
                    cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation((look - p).normalized, Vector3.up));

                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(shotDir, $"frame_{f:0000}.png"), tex.EncodeToPNG());
                    RenderTexture.active = prev;
                    cam.targetTexture = null;
                }
                Debug.Log($"[CinematicBatch] Rendered {shot.name} ({totalFrames} frames)");
            }

            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
