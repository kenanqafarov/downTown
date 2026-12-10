using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UltraRealism.Editor
{
    public static class CarSnowAndMotelInteriorFix
    {
        [MenuItem("Tools/UltraRealism/Fix Car Shimmer & Motel Interior")]
        public static void Run()
        {
            FixCarSpecularAndSnowShimmer();
            FixAndBeautifyMotelInterior();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[CarSnowAndMotelInteriorFix] Fixed car specular/snow shimmer (MSAA 4x + clean car materials) and sealed/decorated motel interior.");
        }

        private static void FixCarSpecularAndSnowShimmer()
        {
            // 1. Upgrade active URP quality to stop sub-pixel specular snow-dot shimmer on cars
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = 0.92f;
                urp.msaaSampleCount = 4;
                EditorUtility.SetDirty(urp);
            }

            // 2. Smooth out noisy high-frequency bump/smoothness on car materials
            string[] carNames = { "BlackGullwing300SL", "MotelVintageMercedes" };
            foreach (var carName in carNames)
            {
                var car = GameObject.Find(carName);
                if (car == null) continue;
                CleanCarMaterials(car);
            }

            var parkedRoot = GameObject.Find("ParkedCars_Additional");
            if (parkedRoot != null) CleanCarMaterials(parkedRoot);
        }

        private static void CleanCarMaterials(GameObject root)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                foreach (var m in mr.sharedMaterials)
                {
                    if (m == null) continue;
                    string mn = m.name.ToLowerInvariant();
                    if (mn.Contains("paint") || mn.Contains("pvc") || mn.Contains("chrome") ||
                        mn.Contains("aluminium") || mn.Contains("pewter") || mn.Contains("flakes") ||
                        mn.Contains("inox") || mn.Contains("blue") || mn.Contains("red"))
                    {
                        if (m.HasProperty("_Smoothness"))
                        {
                            float sm = m.GetFloat("_Smoothness");
                            if (sm > 0.74f) m.SetFloat("_Smoothness", 0.70f);
                        }
                        // Remove noisy high-frequency normal map on painted/plastic car surfaces that causes flickering dots
                        if ((mn.Contains("paint") || mn.Contains("pvc") || mn.Contains("flakes") || mn.Contains("pewter")) &&
                            m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null)
                        {
                            m.SetTexture("_BumpMap", null);
                            m.DisableKeyword("_NORMALMAP");
                        }
                        EditorUtility.SetDirty(m);
                    }
                }
            }
        }

        private static void FixAndBeautifyMotelInterior()
        {
            var old = GameObject.Find("MotelInterior_PolishGroup");
            if (old != null) Object.DestroyImmediate(old);

            var group = new GameObject("MotelInterior_PolishGroup");

            // Materials
            var wallMat = MakeMat("Mat_MotelInteriorWall.mat", new Color(0.54f, 0.49f, 0.41f), 0f, 0.18f);
            var ceilingMat = MakeMat("Mat_MotelInteriorCeiling.mat", new Color(0.42f, 0.38f, 0.33f), 0f, 0.15f);
            var woodMat = MakeMat("Mat_MotelWarmWood.mat", new Color(0.24f, 0.14f, 0.08f), 0.05f, 0.35f);
            var rugMat = MakeMat("Mat_MotelLobbyRug.mat", new Color(0.32f, 0.10f, 0.10f), 0f, 0.10f);
            var leatherMat = MakeMat("Mat_MotelLeatherSofa.mat", new Color(0.18f, 0.11f, 0.08f), 0.05f, 0.42f);
            var brassMat = MakeMat("Mat_MotelBrass.mat", new Color(0.78f, 0.62f, 0.28f), 0.85f, 0.70f);
            var lampShadeMat = MakeMat("Mat_MotelLampShade.mat", new Color(0.95f, 0.84f, 0.62f), 0f, 0.2f,
                new Color(1.0f, 0.75f, 0.40f) * 1.4f);

            // 1. Seal front wall gap (Bolean 2 & windows stop at Y=2.67..2.76, ceiling is at 3.16)
            CreateBox(group.transform, "Motel_FrontHeaderWall", new Vector3(0.50f, 2.98f, -3.78f), new Vector3(16.2f, 0.66f, 0.28f), wallMat);
            // Seal partition walls all the way to ceiling
            CreateBox(group.transform, "Motel_WestPartitionCap", new Vector3(-4.70f, 2.98f, -7.55f), new Vector3(0.16f, 0.66f, 7.60f), wallMat);
            CreateBox(group.transform, "Motel_EastPartitionCap", new Vector3(1.31f, 2.98f, -7.55f), new Vector3(0.16f, 0.66f, 7.60f), wallMat);
            // Seal back & side walls up to ceiling
            CreateBox(group.transform, "Motel_BackHeaderWall", new Vector3(0.50f, 2.98f, -11.30f), new Vector3(16.2f, 0.66f, 0.28f), wallMat);

            // 2. Clean finished interior ceiling & wood floor
            CreateBox(group.transform, "Motel_InteriorCeiling", new Vector3(0.50f, 3.18f, -7.55f), new Vector3(16.0f, 0.08f, 7.50f), ceilingMat);
            CreateBox(group.transform, "Motel_LobbyWoodFloor", new Vector3(-1.70f, 0.08f, -7.55f), new Vector3(5.85f, 0.04f, 7.35f), woodMat);

            // 3. Wood Wainscot & Reception Key Board behind MotelClerk_AMan
            CreateBox(group.transform, "Reception_BackKeyBoard", new Vector3(-2.40f, 1.85f, -11.05f), new Vector3(1.90f, 1.05f, 0.06f), woodMat);
            for (int k = 0; k < 7; k++)
            {
                float kx = -3.05f + k * 0.21f;
                CreateBox(group.transform, $"KeyHook_{k + 1}", new Vector3(kx, 1.95f, -11.00f), new Vector3(0.03f, 0.08f, 0.03f), brassMat);
            }

            // Wall Clock (02:14!)
            var clock = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            clock.name = "Reception_WallClock";
            Object.DestroyImmediate(clock.GetComponent<Collider>());
            clock.transform.SetParent(group.transform, false);
            clock.transform.position = new Vector3(-0.75f, 2.30f, -11.05f);
            clock.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            clock.transform.localScale = new Vector3(0.42f, 0.04f, 0.42f);
            clock.GetComponent<MeshRenderer>().sharedMaterial = brassMat;

            // Warm Desk Lamp on ReceptionCounter
            CreateBox(group.transform, "DeskLamp_Base", new Vector3(-1.65f, 1.14f, -8.85f), new Vector3(0.14f, 0.04f, 0.14f), brassMat);
            CreateBox(group.transform, "DeskLamp_Stem", new Vector3(-1.65f, 1.28f, -8.85f), new Vector3(0.03f, 0.26f, 0.03f), brassMat);
            CreateBox(group.transform, "DeskLamp_Shade", new Vector3(-1.65f, 1.42f, -8.85f), new Vector3(0.24f, 0.14f, 0.24f), lampShadeMat);

            // 4. Cozy Lobby Seating Corner (rug, leather sofa, coffee table, standing lamp)
            CreateBox(group.transform, "Lobby_Rug", new Vector3(-3.35f, 0.105f, -6.10f), new Vector3(2.20f, 0.015f, 1.65f), rugMat);
            // Sofa
            CreateBox(group.transform, "Lobby_SofaSeat", new Vector3(-4.15f, 0.34f, -6.10f), new Vector3(0.78f, 0.34f, 1.75f), leatherMat);
            CreateBox(group.transform, "Lobby_SofaBack", new Vector3(-4.46f, 0.68f, -6.10f), new Vector3(0.18f, 0.52f, 1.75f), leatherMat);
            // Coffee Table
            CreateBox(group.transform, "Lobby_CoffeeTableTop", new Vector3(-3.15f, 0.48f, -6.10f), new Vector3(0.65f, 0.05f, 1.05f), woodMat);
            CreateBox(group.transform, "Lobby_CoffeeTableBase", new Vector3(-3.15f, 0.26f, -6.10f), new Vector3(0.45f, 0.40f, 0.80f), woodMat);
            // Standing Floor Lamp
            CreateBox(group.transform, "FloorLamp_Pole", new Vector3(-4.20f, 0.95f, -4.90f), new Vector3(0.05f, 1.65f, 0.05f), brassMat);
            CreateBox(group.transform, "FloorLamp_Shade", new Vector3(-4.20f, 1.80f, -4.90f), new Vector3(0.32f, 0.26f, 0.32f), lampShadeMat);

            var floorLightGo = new GameObject("Lobby_WarmCornerLight");
            floorLightGo.transform.SetParent(group.transform, false);
            floorLightGo.transform.position = new Vector3(-3.80f, 1.85f, -5.20f);
            var fl = floorLightGo.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1.0f, 0.72f, 0.40f);
            fl.intensity = 2.6f;
            fl.range = 7.5f;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static Material MakeMat(string fileName, Color color, float metallic, float smoothness, Color? emission = null)
        {
            string path = "Assets/_UltraRealism/Materials/" + fileName;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
