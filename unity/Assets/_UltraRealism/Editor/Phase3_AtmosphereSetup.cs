using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UltraRealism.Atmosphere;

namespace UltraRealism.Editor
{
    public static class Phase3_AtmosphereSetup
    {
        static Material MakeAdditiveMat(string path, Texture2D tex, Color tint)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // Additive
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3050;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        [MenuItem("Tools/UltraRealism/Phase 3 - Setup Atmosphere & Mist")]
        public static string Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Main_Redesign.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main_Redesign.unity", OpenSceneMode.Single);

            // 1. Frame A/B blue-teal fog (#3d5260) dissolving far conifers at ~90-140m
            Color fogCol = new Color(0.239f, 0.322f, 0.376f); // #3d5260
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = 0.042f;

            if (Camera.main != null)
            {
                Camera.main.backgroundColor = new Color(0.18f, 0.24f, 0.29f);
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.farClipPlane = 165f;
            }

            // 2. Atmosphere Root + FogBreather
            var oldAtm = GameObject.Find("UltraRealism_Atmosphere");
            if (oldAtm != null) Object.DestroyImmediate(oldAtm);
            var atmRoot = new GameObject("UltraRealism_Atmosphere");
            atmRoot.AddComponent<FogBreather>();

            var mistTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Generated/tex_ground_mist.png");
            var neonHaloMat = MakeAdditiveMat("Assets/_UltraRealism/Materials/Mat_NeonInScatter.mat", mistTex, new Color(1.0f, 0.18f, 0.33f, 0.22f));
            var shaftMat = MakeAdditiveMat("Assets/_UltraRealism/Materials/Mat_WarmLightShaft.mat", mistTex, new Color(1.0f, 0.72f, 0.42f, 0.085f));

            // 3. Red In-Scatter volume halo around the MOTEL neon sign
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "NeonRedInScatter_Halo";
            halo.transform.SetParent(atmRoot.transform, false);
            halo.transform.position = new Vector3(-4.45f, 4.55f, -2.0f);
            halo.transform.localScale = new Vector3(8.5f, 4.2f, 1f);
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.GetComponent<MeshRenderer>().sharedMaterial = neonHaloMat;

            // 4. Volumetric-style light shaft cards under porch pendant lamps
            float[] porchX = { -7.5f, -3.5f, 0.5f, 4.5f, 7.2f };
            for (int i = 0; i < porchX.Length; i++)
            {
                var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
                card.name = $"PorchLightShaft_{i + 1}";
                card.transform.SetParent(atmRoot.transform, false);
                card.transform.position = new Vector3(porchX[i], 2.15f, -2.55f);
                card.transform.localScale = new Vector3(2.4f, 2.2f, 1f);
                Object.DestroyImmediate(card.GetComponent<Collider>());
                card.GetComponent<MeshRenderer>().sharedMaterial = shaftMat;
            }

            // 5. Light-catching mist near sign & porch
            var mistPsGo = new GameObject("LightCatchingMist_VFX");
            mistPsGo.transform.SetParent(atmRoot.transform, false);
            mistPsGo.transform.position = new Vector3(1.5f, 2.2f, 0.5f);
            var ps = mistPsGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(3.5f, 7.5f);
            main.startColor = new Color(0.65f, 0.78f, 0.86f, 0.08f);
            main.maxParticles = 90;
            var emit = ps.emission;
            emit.rateOverTime = 10f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(32f, 3.2f, 14f);
            var psr = mistPsGo.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_GroundMistURP.mat");
            }

            // Tune existing GroundMistSystem to match blue-teal fog
            var gms = GameObject.Find("GroundMistSystem");
            if (gms != null)
            {
                var gps = gms.GetComponent<ParticleSystem>();
                if (gps != null)
                {
                    var gmMain = gps.main;
                    gmMain.startColor = new Color(0.45f, 0.58f, 0.66f, 0.09f);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return "OK: Phase 3 Atmosphere complete! Blue-teal fog (#3d5260), FogBreather, NeonInScatter, 5x PorchLightShafts, LightCatchingMist_VFX.";
        }
    }
}
