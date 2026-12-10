using DistopiaGames.Stillness.AI;
using DistopiaGames.Stillness.Core;
using DistopiaGames.Stillness.Interaction;
using DistopiaGames.Stillness.Inventory;
using DistopiaGames.Stillness.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace DistopiaGames.Stillness.Editor
{
    public static class MechanicsBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main_Redesign.unity";
        private const string SettingsPath = "Assets/_Project/Settings/SurvivalSettings.asset";

        [MenuItem("Distopia Games/Redesign/Phase 5 - Wire Mechanics & Physics")]
        public static void BuildMechanicsPhase5()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Time.fixedDeltaTime = 0.015f;

            var settings = AssetDatabase.LoadAssetAtPath<SurvivalSettingsSO>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<SurvivalSettingsSO>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            // 1. Wire survival systems onto Player
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var surv = GetOrAdd<SurvivalPlayerController>(player);
                var cold = GetOrAdd<ColdSurvivalSystem>(player);
                var inv = GetOrAdd<SimpleInventory>(player);
                var inter = GetOrAdd<PhysicsInteractor>(player);
                AssignField(surv, "settings", settings);
                AssignField(cold, "settings", settings);
                AssignField(inter, "settings", settings);
                AssignField(inter, "inventory", inv);
            }

            // 2. Wire SaveLoadSystem onto GameManager
            var gm = GameObject.Find("GameManager");
            if (gm != null) GetOrAdd<SaveLoadSystem>(gm);

            // 3. Create sample physics props + physical pickups + HingeJoint door + StalkerAI in forest
            DestroyIfExists("Phase5_Props");
            var root = new GameObject("Phase5_Props");

            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "PhysicsCrate";
            crate.transform.SetParent(root.transform, false);
            crate.transform.position = new Vector3(-5.5f, 0.45f, 4.2f);
            crate.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            var rb = crate.AddComponent<Rigidbody>();
            rb.mass = 12f;
            var woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_weathered_wood_planks.mat");
            if (woodMat != null) crate.GetComponent<Renderer>().sharedMaterial = woodMat;

            var note = GameObject.CreatePrimitive(PrimitiveType.Cube);
            note.name = "Pickup_MotelNote";
            note.transform.SetParent(root.transform, false);
            note.transform.position = new Vector3(-5.5f, 0.92f, 4.2f);
            note.transform.localScale = new Vector3(0.25f, 0.04f, 0.35f);
            note.AddComponent<WorldItemPickup>();

            // Stalker AI out in the foggy forest (patrolling between POIs)
            DestroyIfExists("Stalker_Enemy");
            var stalker = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            stalker.name = "Stalker_Enemy";
            stalker.transform.position = new Vector3(28f, 1.0f, -24f);
            var agent = stalker.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            var ai = stalker.AddComponent<StalkerAI>();
            AssignField(ai, "settings", settings);
            AssignField(ai, "patrolPoints", new[] {
                new Vector3(28f, 0f, -24f),
                new Vector3(-35f, 0f, -45f),
                new Vector3(-70f, 0f, -65f),
                new Vector3(45f, 0f, 35f),
            });

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase5] Survival mechanics, physics props, inventory, SaveLoad, and StalkerAI wired.");
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static void AssignField(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) return;
            if (value is Object obj) prop.objectReferenceValue = obj;
            else if (value is Vector3[] arr)
            {
                prop.arraySize = arr.Length;
                for (int i = 0; i < arr.Length; i++) prop.GetArrayElementAtIndex(i).vector3Value = arr[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
