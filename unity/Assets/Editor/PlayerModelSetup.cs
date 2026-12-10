using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DistopiaGames.Stillness.Editor
{
    public static class PlayerModelSetup
    {
        private const string AmanPath = "Assets/Models/aman.fbx";
        private const string TexturesDir = "Assets/Models/Textures";
        private const string MaterialsDir = "Assets/Models/Materials";

        [MenuItem("Distopia Games/Apply Aman Player Model")]
        public static void ApplyAmanFromBatchMode()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/StillnessSlice.unity", OpenSceneMode.Single);
            ApplyAmanToPlayer();
            var activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            AssetDatabase.SaveAssets();
        }

        public static void ApplyAmanToPlayer()
        {
            var importer = AssetImporter.GetAtPath(AmanPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[PlayerSetup] {AmanPath} not found!");
                return;
            }

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
            AssetDatabase.WriteImportSettingsIfDirty(AmanPath);
            AssetDatabase.ImportAsset(AmanPath, ImportAssetOptions.ForceUpdate);

            if (!AssetDatabase.IsValidFolder(TexturesDir)) AssetDatabase.CreateFolder("Assets/Models", "Textures");
            if (!AssetDatabase.IsValidFolder(MaterialsDir)) AssetDatabase.CreateFolder("Assets/Models", "Materials");

            importer.ExtractTextures(TexturesDir);
            AssetDatabase.Refresh();

            // Fix any normal maps extracted from aman.fbx
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir }))
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                string lower = Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant();
                if (lower.Contains("normal") || lower.Contains("nrm") || lower.Contains("bump") || lower.EndsWith("_nor"))
                {
                    var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.SaveAndReimport();
                    }
                }
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            int extractedMats = 0;
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(AmanPath))
            {
                if (obj is Material mat)
                {
                    string safe = mat.name;
                    foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
                    string matPath = $"{MaterialsDir}/Aman_{safe}.mat";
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
                        EditorUtility.SetDirty(targetMat);
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), targetMat);
                    }
                }
            }

            AssetDatabase.WriteImportSettingsIfDirty(AmanPath);
            AssetDatabase.ImportAsset(AmanPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();

            var amanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AmanPath);
            var player = GameObject.Find("Player");
            if (amanPrefab == null || player == null)
            {
                Debug.LogError("[PlayerSetup] Missing amanPrefab or Player GameObject.");
                return;
            }

            // Remove capsule visual on Player root, keep CharacterController + PlayerController + FlashlightController
            var capRenderer = player.GetComponent<MeshRenderer>();
            if (capRenderer != null) Object.DestroyImmediate(capRenderer);
            var capFilter = player.GetComponent<MeshFilter>();
            if (capFilter != null) Object.DestroyImmediate(capFilter);

            var oldVisual = player.transform.Find("Visual_Aman");
            if (oldVisual != null) Object.DestroyImmediate(oldVisual.gameObject);

            // Reset Player root scale to (1,1,1) and configure CharacterController cleanly
            player.transform.localScale = Vector3.one;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.height = 1.74f;
                cc.radius = 0.28f;
                cc.center = new Vector3(0f, 0.88f, 0f);
            }
            player.transform.position = new Vector3(-2.0f, 0.05f, 5.2f);

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(amanPrefab, player.transform);
            visual.name = "Visual_Aman";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            // Normalize height to 1.74m and align feet to local y = 0
            var rends = visual.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    float scale = 1.74f / b.size.y;
                    visual.transform.localScale = Vector3.one * scale;
                }
                Bounds b2 = rends[0].bounds;
                foreach (var r in rends) b2.Encapsulate(r.bounds);
                float feetOffset = player.transform.position.y - b2.min.y;
                visual.transform.localPosition = new Vector3(0f, feetOffset, 0f);
            }

            // Reposition Flashlight to chest/hand height
            var flash = player.transform.Find("Flashlight");
            if (flash != null)
            {
                flash.localPosition = new Vector3(0.18f, 1.32f, 0.25f);
            }

            if (visual.GetComponent<ProceduralCharacterAnimator>() == null)
            {
                visual.AddComponent<ProceduralCharacterAnimator>();
            }

            EditorUtility.SetDirty(player);
            Debug.Log($"[PlayerSetup] Applied aman.fbx (ExtractedMats={extractedMats}) scale={visual.transform.localScale} pos={visual.transform.localPosition}");
        }
    }
}
