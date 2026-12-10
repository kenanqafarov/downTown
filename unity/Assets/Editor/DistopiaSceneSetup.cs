using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DistopiaGames.Stillness.Editor
{
    public static class DistopiaSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/StillnessSlice.unity";

        [MenuItem("Distopia Games/Build Vertical Slice Scene")]
        public static void BuildSceneMenu()
        {
            BuildVerticalSliceScene();
        }

        public static void BuildFromBatchMode()
        {
            BuildVerticalSliceScene();
            AssetDatabase.SaveAssets();
        }

        private static void BuildVerticalSliceScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Atmosphere & Fog
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.03f, 0.05f);
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.ambientLight = new Color(0.10f, 0.13f, 0.20f);

            // Moon Directional Light
            var moonGo = new GameObject("MoonLight");
            var moonLight = moonGo.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.intensity = 0.35f;
            moonLight.color = new Color(0.55f, 0.65f, 0.85f);
            moonGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Environment Root (replace/disable when motel FBX is imported)
            var envRoot = new GameObject("Environment_Graybox");
            CreateBox("Ground", envRoot.transform, new Vector3(0f, -0.5f, 0f), new Vector3(52f, 1f, 52f), new Color(0.10f, 0.11f, 0.15f));

            // Perimeter + Alley Walls
            CreateWall("Wall_North", envRoot.transform, new Vector3(0f, 2.25f, -24f), new Vector3(48f, 4.5f, 1.2f));
            CreateWall("Wall_South", envRoot.transform, new Vector3(0f, 2.25f, 24f), new Vector3(48f, 4.5f, 1.2f));
            CreateWall("Wall_West", envRoot.transform, new Vector3(-24f, 2.25f, 0f), new Vector3(1.2f, 4.5f, 48f));
            CreateWall("Wall_East", envRoot.transform, new Vector3(24f, 2.25f, 0f), new Vector3(1.2f, 4.5f, 48f));

            CreateWall("Block_NW", envRoot.transform, new Vector3(-10f, 2f, -10f), new Vector3(6f, 4f, 6f));
            CreateWall("Block_NE", envRoot.transform, new Vector3(10f, 2f, -10f), new Vector3(6f, 4f, 6f));
            CreateWall("Block_SW", envRoot.transform, new Vector3(-10f, 2f, 10f), new Vector3(6f, 4f, 6f));
            CreateWall("Block_SE", envRoot.transform, new Vector3(10f, 2f, 10f), new Vector3(6f, 4f, 6f));
            CreateWall("Block_Center", envRoot.transform, new Vector3(0f, 1.75f, -2f), new Vector3(3.5f, 3.5f, 3.5f));

            // Player
            var playerGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            playerGo.name = "Player";
            playerGo.transform.position = new Vector3(0f, 1.0f, 18f);
            Object.DestroyImmediate(playerGo.GetComponent<CapsuleCollider>());
            var playerCC = playerGo.AddComponent<CharacterController>();
            playerCC.height = 1.8f;
            playerCC.radius = 0.38f;
            var playerCtrl = playerGo.AddComponent<PlayerController>();

            // Flashlight on Player
            var flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(playerGo.transform, false);
            flashGo.transform.localPosition = new Vector3(0f, 0.55f, 0.3f);
            var spot = flashGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 28f;
            spot.spotAngle = 55f;
            spot.intensity = 8f;
            spot.shadows = LightShadows.Soft;
            playerGo.AddComponent<FlashlightController>();

            // Main Camera (GTA Orbit)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            var gtaCam = camGo.AddComponent<GTACameraController>();
            gtaCam.SetTarget(playerGo.transform);

            // Lifeless Mannequins
            Vector3[] enemySpawns =
            {
                new Vector3(-6f, 1f, -6f),
                new Vector3(6f, 1f, -6f),
                new Vector3(-15f, 1f, -14f),
                new Vector3(15f, 1f, -14f),
                new Vector3(0f, 1f, -14f),
                new Vector3(-14f, 1f, 14f),
                new Vector3(14f, 1f, 14f),
            };
            for (int i = 0; i < enemySpawns.Length; i++)
            {
                var enemyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                enemyGo.name = $"LifelessMannequin_{i + 1}";
                enemyGo.transform.position = enemySpawns[i];
                Object.DestroyImmediate(enemyGo.GetComponent<CapsuleCollider>());
                var cc = enemyGo.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.radius = 0.38f;
                enemyGo.AddComponent<LifelessMannequinAI>();
            }

            // 3 Collectible Keys
            Vector3[] keySpawns =
            {
                new Vector3(-18f, 1f, -18f),
                new Vector3(18f, 1f, -18f),
                new Vector3(18f, 1f, 18f),
            };
            for (int i = 0; i < keySpawns.Length; i++)
            {
                var keyGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                keyGo.name = $"Key_{i + 1}";
                keyGo.transform.position = keySpawns[i];
                keyGo.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
                var col = keyGo.GetComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(2.2f, 2.2f, 2.2f);
                keyGo.AddComponent<KeyCollectible>();
            }

            // Exit Gate
            var exitGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            exitGo.name = "ExitGate";
            exitGo.transform.position = new Vector3(0f, 1.5f, -22.5f);
            exitGo.transform.localScale = new Vector3(2.6f, 3.0f, 0.6f);
            exitGo.GetComponent<BoxCollider>().isTrigger = true;
            exitGo.AddComponent<ExitGate>();

            // GameManager + HUD
            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            gmGo.AddComponent<HorrorHUD>();

            // Ensure player reference isn't unused warning
            _ = playerCtrl;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[Distopia] Saved Vertical Slice scene to {ScenePath}");
        }

        private static void CreateWall(string name, Transform parent, Vector3 pos, Vector3 scale)
        {
            CreateBox(name, parent, pos, scale, new Color(0.18f, 0.20f, 0.25f));
        }

        private static void CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                var mat = new Material(renderer.sharedMaterial) { color = color };
                renderer.sharedMaterial = mat;
            }
        }
    }
}
