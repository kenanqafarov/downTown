using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DistopiaGames.Stillness.Editor
{
    public static class CoolManPlayerSetup
    {
        private const string CoolManPath = "Assets/Models/cool_man.fbx";
        private const string SoldierPath = "Assets/Models/Soldier.fbx";
        private const string TexturesDir = "Assets/Models/Textures";
        private const string MaterialsDir = "Assets/Models/Materials";
        private const string ControllerPath = "Assets/Models/Animations/CoolManAnimator.controller";
        private const string ScenePath = "Assets/Scenes/StillnessSlice.unity";

        [MenuItem("Distopia Games/Apply Cool Man Player")]
        public static void ApplyCoolManFromBatchMode()
        {
            if (!AssetDatabase.IsValidFolder(TexturesDir)) AssetDatabase.CreateFolder("Assets/Models", "Textures");
            if (!AssetDatabase.IsValidFolder(MaterialsDir)) AssetDatabase.CreateFolder("Assets/Models", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Models/Animations")) AssetDatabase.CreateFolder("Assets/Models", "Animations");

            // 1. Configure cool_man.fbx as Humanoid + loop walking/Pose + extract textures/materials
            var importer = AssetImporter.GetAtPath(CoolManPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[CoolManSetup] {CoolManPath} not found!");
                return;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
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
                    if (n.Contains("walking") || n.Contains("pose") || n.Contains("idle") || n.Contains("run"))
                    {
                        clips[i].loopTime = true;
                    }
                }
                importer.clipAnimations = clips;
            }

            AssetDatabase.WriteImportSettingsIfDirty(CoolManPath);
            AssetDatabase.ImportAsset(CoolManPath, ImportAssetOptions.ForceUpdate);

            // Also explicitly assign textures to all already-extracted CoolMan_*.mat files (after ForceUpdate)
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialsDir }))
            {
                string matPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(matPath).StartsWith("CoolMan_")) continue;
                var targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (targetMat != null)
                {
                    if (urpLit != null && targetMat.shader != urpLit) targetMat.shader = urpLit;
                    AssignCoolManTexture(targetMat);
                    EditorUtility.SetDirty(targetMat);
                }
            }
            AssetDatabase.SaveAssets();

            importer.ExtractTextures(TexturesDir);
            AssetDatabase.Refresh();

            // Fix Normal Maps
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir }))
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                string lower = Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant();
                if (lower.Contains("normal") || lower.Contains("nrm") || lower.Contains("bump") || lower.EndsWith("_nor"))
                {
                    var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                    if (ti != null && (ti.textureType != TextureImporterType.NormalMap || ti.sRGBTexture))
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.sRGBTexture = false;
                        ti.SaveAndReimport();
                    }
                }
            }

            int extractedMats = 0;
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(CoolManPath))
            {
                if (obj is Material mat)
                {
                    string safe = mat.name;
                    foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
                    string matPath = $"{MaterialsDir}/CoolMan_{safe}.mat";
                    var targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (targetMat == null)
                    {
                        string err = AssetDatabase.ExtractAsset(mat, matPath);
                        if (string.IsNullOrEmpty(err))
                        {
                            extractedMats++;
                            targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        }
                    }
                    if (targetMat != null)
                    {
                        if (urpLit != null && targetMat.shader != urpLit) targetMat.shader = urpLit;
                        AssignCoolManTexture(targetMat);
                        EditorUtility.SetDirty(targetMat);
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), targetMat);
                    }
                }
            }

            AssetDatabase.WriteImportSettingsIfDirty(CoolManPath);
            AssetDatabase.ImportAsset(CoolManPath, ImportAssetOptions.ForceUpdate);

            // Also explicitly assign textures to all already-extracted CoolMan_*.mat files (after ForceUpdate)
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialsDir }))
            {
                string matPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(matPath).StartsWith("CoolMan_")) continue;
                var targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (targetMat != null)
                {
                    if (urpLit != null && targetMat.shader != urpLit) targetMat.shader = urpLit;
                    AssignCoolManTexture(targetMat);
                    EditorUtility.SetDirty(targetMat);
                }
            }
            AssetDatabase.SaveAssets();

            // 2. Also ensure Soldier.fbx is Humanoid so its Idle & Run clips retarget onto CoolMan
            var soldierImporter = AssetImporter.GetAtPath(SoldierPath) as ModelImporter;
            if (soldierImporter != null && soldierImporter.animationType != ModelImporterAnimationType.Human)
            {
                soldierImporter.animationType = ModelImporterAnimationType.Human;
                soldierImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                AssetDatabase.WriteImportSettingsIfDirty(SoldierPath);
                AssetDatabase.ImportAsset(SoldierPath, ImportAssetOptions.ForceUpdate);
            }

            // 3. Gather AnimationClips
            var coolClips = AssetDatabase.LoadAllAssetsAtPath(CoolManPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToList();

            var soldierClips = AssetDatabase.LoadAllAssetsAtPath(SoldierPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToList();

            AnimationClip walkClip = coolClips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("walking"))
                ?? soldierClips.FirstOrDefault(c => c.name == "Character|Walk");
            AnimationClip idleClip = soldierClips.FirstOrDefault(c => c.name == "Character|Idle")
                ?? coolClips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("pose"));
            AnimationClip runClip = soldierClips.FirstOrDefault(c => c.name == "Character|Run")
                ?? walkClip;

            Debug.Log($"[CoolManSetup] Clips: Idle={idleClip?.name}, Walk={walkClip?.name}, Run={runClip?.name}, ExtractedMats={extractedMats}");

            // 4. Create CoolManAnimator.controller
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
            if (runClip == walkClip) runState.speed = 1.65f;
            sm.defaultState = idleState;

            AddTransition(idleState, walkState, AnimatorConditionMode.Greater, 0.1f);
            AddTransition(walkState, idleState, AnimatorConditionMode.Less, 0.1f);
            AddTransition(walkState, runState, AnimatorConditionMode.Greater, 5.2f);
            AddTransition(runState, walkState, AnimatorConditionMode.Less, 5.2f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            // 5. Swap Player visual in StillnessSlice.unity
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            var coolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoolManPath);
            if (player == null || coolPrefab == null)
            {
                Debug.LogError("[CoolManSetup] Missing Player or cool_man prefab.");
                return;
            }

            var rootAnim = player.GetComponent<Animator>();
            if (rootAnim != null) Object.DestroyImmediate(rootAnim);

            foreach (string oldName in new[] { "Visual_Aman", "Visual_Soldier", "Visual_CoolMan" })
            {
                var old = player.transform.Find(oldName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(coolPrefab, player.transform);
            visual.name = "Visual_CoolMan";
            // cool_man.glb is already ~1.75m tall with feet at local y=0
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            player.transform.position = new Vector3(-2.0f, 0.05f, 5.2f);

            foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
            }

            var visAnim = visual.GetComponent<Animator>();
            if (visAnim == null) visAnim = visual.AddComponent<Animator>();
            visAnim.runtimeAnimatorController = controller;
            visAnim.applyRootMotion = false;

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

            Debug.Log($"[CoolManSetup] Applied CoolMan! Scale={visual.transform.localScale}, Pos={visual.transform.localPosition}");
        }

        private static void AssignCoolManTexture(Material mat)
        {
            string n = mat.name.ToLowerInvariant();
            string texName = null;
            if (n.Contains("skin")) texName = "CoolMan_Image_0.png";
            else if (n.Contains("teeth")) texName = "CoolMan_Image_1.png";
            else if (n.Contains("body")) texName = "CoolMan_Image_2.png";
            else if (n.Contains("bottom")) texName = "CoolMan_Image_4.png";
            else if (n.Contains("footwear")) texName = "CoolMan_Image_5.png";
            else if (n.Contains("top")) texName = "CoolMan_Image_6.png";
            else if (n.Contains("hair")) texName = "CoolMan_Image_7.png";
            else if (n.Contains("glasses")) texName = "CoolMan_Image_8.png";
            else if (n.Contains("eye")) texName = "CoolMan_Image_9.png";

            if (texName == null) return;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{texName}");
            if (tex != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", n.Contains("glasses") ? 0.85f : 0.30f);
            }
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
