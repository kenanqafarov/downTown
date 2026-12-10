using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DistopiaGames.Stillness.Editor
{
    public static class SoldierPlayerSetup
    {
        private const string FbxPath = "Assets/Models/Soldier.fbx";
        private const string TexturesDir = "Assets/Models/Textures";
        private const string MaterialsDir = "Assets/Models/Materials";
        private const string ControllerPath = "Assets/Models/Animations/SoldierAnimator.controller";
        private const string ScenePath = "Assets/Scenes/StillnessSlice.unity";

        [MenuItem("Distopia Games/Apply Rigged Soldier Player")]
        public static void ApplySoldierFromBatchMode()
        {
            if (!AssetDatabase.IsValidFolder(TexturesDir)) AssetDatabase.CreateFolder("Assets/Models", "Textures");
            if (!AssetDatabase.IsValidFolder(MaterialsDir)) AssetDatabase.CreateFolder("Assets/Models", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Models/Animations")) AssetDatabase.CreateFolder("Assets/Models", "Animations");

            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[SoldierSetup] {FbxPath} not found!");
                return;
            }

            // 1. Configure Generic rig + looping Idle/Walk/Run clips
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

            var clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    string n = clips[i].name.ToLowerInvariant();
                    if (n.Contains("idle") || n.Contains("walk") || n.Contains("run"))
                    {
                        clips[i].loopTime = true;
                    }
                }
                importer.clipAnimations = clips;
            }

            AssetDatabase.WriteImportSettingsIfDirty(FbxPath);
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);

            importer.ExtractTextures(TexturesDir);
            AssetDatabase.Refresh();

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
            {
                if (obj is Material mat)
                {
                    string matPath = $"{MaterialsDir}/Soldier_{mat.name}.mat";
                    var targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (targetMat == null)
                    {
                        string err = AssetDatabase.ExtractAsset(mat, matPath);
                        if (string.IsNullOrEmpty(err)) targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    }
                    if (targetMat != null)
                    {
                        if (urpLit != null && targetMat.shader != urpLit) targetMat.shader = urpLit;
                        EditorUtility.SetDirty(targetMat);
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), targetMat);
                    }
                }
            }

            AssetDatabase.WriteImportSettingsIfDirty(FbxPath);
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);

            // 2. Load actual baked AnimationClips (Idle, Walk, Run)
            var allClips = AssetDatabase.LoadAllAssetsAtPath(FbxPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToList();

            AnimationClip idleClip = allClips.FirstOrDefault(c => c.name == "Character|Idle")
                ?? allClips.FirstOrDefault(c => c.name.StartsWith("Character|") && c.name.ToLowerInvariant().Contains("idle"));
            AnimationClip walkClip = allClips.FirstOrDefault(c => c.name == "Character|Walk")
                ?? allClips.FirstOrDefault(c => c.name.StartsWith("Character|") && c.name.ToLowerInvariant().Contains("walk"));
            AnimationClip runClip = allClips.FirstOrDefault(c => c.name == "Character|Run")
                ?? allClips.FirstOrDefault(c => c.name.StartsWith("Character|") && c.name.ToLowerInvariant().Contains("run"));

            Debug.Log($"[SoldierSetup] Selected clips: Idle={idleClip?.name}, Walk={walkClip?.name}, Run={runClip?.name}");

            // 3. Build SoldierAnimator.controller with real clips
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            var walkState = sm.AddState("Walk");
            walkState.motion = walkClip;
            var runState = sm.AddState("Run");
            runState.motion = runClip;
            sm.defaultState = idleState;

            AddTransition(idleState, walkState, AnimatorConditionMode.Greater, 0.1f);
            AddTransition(walkState, idleState, AnimatorConditionMode.Less, 0.1f);
            AddTransition(walkState, runState, AnimatorConditionMode.Greater, 5.2f);
            AddTransition(runState, walkState, AnimatorConditionMode.Less, 5.2f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            // 4. Swap Player visual in StillnessSlice.unity
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            var soldierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (player == null || soldierPrefab == null)
            {
                Debug.LogError("[SoldierSetup] Missing Player or Soldier prefab.");
                return;
            }

            // Remove old Animator on root so PlayerController finds Visual_Soldier's Animator (which owns the rig)
            var rootAnim = player.GetComponent<Animator>();
            if (rootAnim != null) Object.DestroyImmediate(rootAnim);

            var oldAman = player.transform.Find("Visual_Aman");
            if (oldAman != null) Object.DestroyImmediate(oldAman.gameObject);
            var oldSoldier = player.transform.Find("Visual_Soldier");
            if (oldSoldier != null) Object.DestroyImmediate(oldSoldier.gameObject);

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(soldierPrefab, player.transform);
            visual.name = "Visual_Soldier";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            visual.transform.localScale = Vector3.one;

            var rends = visual.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    visual.transform.localScale = Vector3.one * (1.76f / b.size.y);
                }
                Bounds b2 = rends[0].bounds;
                foreach (var r in rends) b2.Encapsulate(r.bounds);
                visual.transform.localPosition = new Vector3(0f, player.transform.position.y - b2.min.y, 0f);
            }

            foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
            }

            var visAnim = visual.GetComponent<Animator>();
            if (visAnim == null) visAnim = visual.AddComponent<Animator>();
            visAnim.runtimeAnimatorController = controller;
            visAnim.applyRootMotion = false;

            // Wire serialized animator field on PlayerController
            var pc = player.GetComponent<PlayerController>();
            if (pc != null)
            {
                var so = new SerializedObject(pc);
                var prop = so.FindProperty("animator");
                if (prop != null)
                {
                    prop.objectReferenceValue = visAnim;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"[SoldierSetup] Applied rigged Soldier with Idle/Walk/Run! Scale={visual.transform.localScale}, Pos={visual.transform.localPosition}");
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0.15f;
            t.AddCondition(mode, threshold, "Speed");
        }
    }
}
