using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DistopiaGames.Stillness.Editor
{
    public static class CharacterImportSetup
    {
        private const string FbxPath = "Assets/Models/aman.fbx";
        private const string TexturesDir = "Assets/Models/Textures";
        private const string MaterialsDir = "Assets/Models/Materials";
        private const string AnimDir = "Assets/Models/Animations";
        private const string PrefabsDir = "Assets/Models/Prefabs";
        private const string ControllerPath = "Assets/Models/Animations/AmanAnimator.controller";
        private const string PrefabPath = "Assets/Models/Prefabs/aman.prefab";
        private const string ScenePath = "Assets/Scenes/StillnessSlice.unity";

        [MenuItem("Distopia Games/Setup Aman Character (Full)")]
        public static void RunFullSetup()
        {
            EnsureFolder("Assets/Models", "Textures");
            EnsureFolder("Assets/Models", "Materials");
            EnsureFolder("Assets/Models", "Animations");
            EnsureFolder("Assets/Models", "Prefabs");

            ConfigureFbxImport();
            FixCharacterTexturesAndMaterials();
            var controller = CreateOrUpdateAnimatorController();
            var prefab = CreateOrUpdatePrefab(controller);
            UpdatePlayerInScene(controller);

            AssetDatabase.SaveAssets();
            Debug.Log($"[CharSetup] Full character integration complete. Prefab={prefab != null}, Controller={controller != null}");
        }

        private static void ConfigureFbxImport()
        {
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[CharSetup] ModelImporter not found for {FbxPath}");
                return;
            }

            // Generic rig for Auto-Rig Pro skeleton (avoids broken Humanoid T-pose remapping)
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.useFileScale = true;
            importer.isReadable = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.materialSearch = ModelImporterMaterialSearch.Everywhere;

            AssetDatabase.WriteImportSettingsIfDirty(FbxPath);
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
        }

        private static void FixCharacterTexturesAndMaterials()
        {
            int srgbFixed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string lower = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                bool isNormal = lower.Contains("normal") || lower.Contains("nrm") || lower.Contains("bump") || lower.EndsWith("_nor");
                bool isDataMap = isNormal || lower.Contains("metallic") || lower.Contains("rough") || lower.Contains("occlusion") || lower.Contains("ao") || lower.Contains("mask");

                bool dirty = false;
                if (isNormal && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    dirty = true;
                }
                if (isDataMap && ti.sRGBTexture)
                {
                    ti.sRGBTexture = false;
                    dirty = true;
                }
                else if (!isDataMap && !ti.sRGBTexture)
                {
                    ti.sRGBTexture = true;
                    dirty = true;
                }

                if (dirty)
                {
                    ti.SaveAndReimport();
                    srgbFixed++;
                }
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var bodyMetallic = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Metallic_tex_farmer man final___Metallic.jpg");

            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialsDir }))
            {
                string matPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(matPath).StartsWith("Aman_")) continue;

                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) continue;

                if (urpLit != null && mat.shader != urpLit) mat.shader = urpLit;

                string n = mat.name.ToLowerInvariant();
                if (n.Contains("body") && !n.Contains("upper") && !n.Contains("lower"))
                {
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.80f, 0.62f, 0.52f));
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.28f);
                    if (bodyMetallic != null && mat.HasProperty("_MetallicGlossMap"))
                    {
                        mat.SetTexture("_MetallicGlossMap", bodyMetallic);
                    }
                }
                else if (n.Contains("hair") || n.Contains("beard"))
                {
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.11f, 0.08f, 0.06f));
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.22f);
                }

                EditorUtility.SetDirty(mat);
            }

            Debug.Log($"[CharSetup] Fixed sRGB/Normal on {srgbFixed} textures and updated Aman_* URP materials.");
        }

        private static AnimatorController CreateOrUpdateAnimatorController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing;

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

            var sm = controller.layers[0].stateMachine;
            var idle = sm.AddState("Idle");
            var walk = sm.AddState("Walk");
            var run = sm.AddState("Run");
            var jump = sm.AddState("Jump");
            sm.defaultState = idle;

            var idleToWalk = idle.AddTransition(walk);
            idleToWalk.hasExitTime = false;
            idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            var walkToIdle = walk.AddTransition(idle);
            walkToIdle.hasExitTime = false;
            walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            var walkToRun = walk.AddTransition(run);
            walkToRun.hasExitTime = false;
            walkToRun.AddCondition(AnimatorConditionMode.Greater, 5.2f, "Speed");

            var runToWalk = run.AddTransition(walk);
            runToWalk.hasExitTime = false;
            runToWalk.AddCondition(AnimatorConditionMode.Less, 5.2f, "Speed");

            var anyToJump = sm.AddAnyStateTransition(jump);
            anyToJump.hasExitTime = false;
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            var jumpToIdle = jump.AddTransition(idle);
            jumpToIdle.hasExitTime = false;
            jumpToIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static GameObject CreateOrUpdatePrefab(AnimatorController controller)
        {
            var amanFbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (amanFbx == null) return null;

            var root = new GameObject("aman");
            root.tag = "Player";

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.74f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.88f, 0f);

            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;

            root.AddComponent<PlayerController>();
            root.AddComponent<FlashlightController>();

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(amanFbx, root.transform);
            visual.name = "Visual_Aman";
            NormalizeVisual(visual, root.transform.position.y);
            visual.AddComponent<ProceduralCharacterAnimator>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void UpdatePlayerInScene(AnimatorController controller)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            if (player == null) return;

            player.tag = "Player";
            var anim = player.GetComponent<Animator>();
            if (anim == null) anim = player.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;

            var visual = player.transform.Find("Visual_Aman");
            if (visual != null)
            {
                foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = true;
                }
                if (visual.GetComponent<ProceduralCharacterAnimator>() == null)
                {
                    visual.gameObject.AddComponent<ProceduralCharacterAnimator>();
                }
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void NormalizeVisual(GameObject visual, float rootY)
        {
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            var rends = visual.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    visual.transform.localScale = Vector3.one * (1.74f / b.size.y);
                }
                Bounds b2 = rends[0].bounds;
                foreach (var r in rends) b2.Encapsulate(r.bounds);
                visual.transform.localPosition = new Vector3(0f, rootY - b2.min.y, 0f);
            }

            foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
