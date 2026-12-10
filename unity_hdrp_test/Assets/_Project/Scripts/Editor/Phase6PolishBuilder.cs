using System.Collections.Generic;
using DistopiaGames.Stillness.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DistopiaGames.Stillness.Editor
{
    public static class Phase6PolishBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main_Redesign.unity";

        [MenuItem("Distopia Games/Redesign/Phase 6 - Optimize & Polish")]
        public static void ApplyPhase6Polish()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1. Enable SRP Batcher & tune URP defaults
            GraphicsSettings.useScriptableRenderPipelineBatching = true;
            QualitySettings.lodBias = 1.2f;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = 65f;
                urp.msaaSampleCount = 1;
                urp.renderScale = 0.95f;
                urp.maxAdditionalLightsCount = 6;
                EditorUtility.SetDirty(urp);
            }

            // 2. Enable GPU Instancing on all _Project PBR materials
            int instancedMats = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Materials" }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat != null && !mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                    instancedMats++;
                }
            }

            // 3. Cap transparent snow particle overdraw
            CapSnowParticles("SnowfallSystem", 240, 90f);
            CapSnowParticles("Snow_MidLayer", 300, 110f);
            CapSnowParticles("Snow_FarLayer", 360, 120f);

            // 4. Add LightProbeGroup around Motel Hub & street
            var oldProbes = GameObject.Find("MotelLightProbes");
            if (oldProbes != null) Object.DestroyImmediate(oldProbes);
            var probeGo = new GameObject("MotelLightProbes");
            var lpg = probeGo.AddComponent<LightProbeGroup>();
            var positions = new List<Vector3>();
            for (float x = -18f; x <= 14f; x += 8f)
                for (float z = -8f; z <= 10f; z += 6f)
                    for (float y = 0.6f; y <= 3.6f; y += 3.0f)
                        positions.Add(new Vector3(x, y, z));
            lpg.probePositions = positions.ToArray();

            // 5. Ensure QualityTierManager is on GameManager
            var gm = GameObject.Find("GameManager");
            if (gm != null && gm.GetComponent<QualityTierManager>() == null)
            {
                gm.AddComponent<QualityTierManager>();
            }

            // 6. Add Main_Redesign.unity to Build Settings as active scene
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/Scenes/StillnessSlice.unity", true),
            };

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Phase6] SRPBatcher=True, InstancedMats={instancedMats}, LightProbes={positions.Count}, BuildScenes updated.");
        }

        private static void CapSnowParticles(string name, int maxParticles, float rate)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) return;
            var main = ps.main;
            main.maxParticles = maxParticles;
            var em = ps.emission;
            em.rateOverTime = rate;
        }
    }
}
