using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UltraRealism.CameraSystem;
using UltraRealism.Performance;

namespace UltraRealism.Editor
{
    public static class Phase8_9_CameraAndPerf
    {
        [MenuItem("Tools/UltraRealism/Phase 8 & 9 - Setup Cameras, Governor & F3 HUD")]
        public static string Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Main_Redesign.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main_Redesign.unity", OpenSceneMode.Single);

            var oldSys = GameObject.Find("UltraRealism_System");
            if (oldSys != null) Object.DestroyImmediate(oldSys);
            var sys = new GameObject("UltraRealism_System");

            var camDir = sys.AddComponent<CinematicCameraDirector>();
            var vol = GameObject.Find("PostProcessVolume");
            if (vol != null)
            {
                var so = new SerializedObject(camDir);
                so.FindProperty("globalVolume").objectReferenceValue = vol.GetComponent<Volume>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            sys.AddComponent<AdaptivePerformanceGovernor>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return "OK: Phase 8 & 9 complete! CinematicCameraDirector (V / P) & AdaptivePerformanceGovernor (F3 / F6-F9) active.";
        }
    }
}
