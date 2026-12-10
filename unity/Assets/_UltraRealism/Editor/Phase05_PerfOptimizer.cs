using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UltraRealism.Editor
{
    public static class Phase05_PerfOptimizer
    {
        private static Mesh BuildDecimatedLOD1(Mesh src, int gridDivisions = 14)
        {
            if (src == null || !src.isReadable) return null;
            Vector3[] verts = src.vertices;
            Vector3[] norms = src.normals;
            Vector2[] uvs = src.uv;
            int[] tris = src.triangles;
            if (verts == null || tris == null || tris.Length < 3000) return null;

            Bounds b = src.bounds;
            Vector3 size = b.size;
            float invX = size.x > 1e-5f ? gridDivisions / size.x : 1f;
            float invY = size.y > 1e-5f ? gridDivisions / size.y : 1f;
            float invZ = size.z > 1e-5f ? gridDivisions / size.z : 1f;

            var cellToIdx = new Dictionary<long, int>(verts.Length / 4);
            var newVerts = new List<Vector3>();
            var newNorms = new List<Vector3>();
            var newUvs = new List<Vector2>();
            var oldToNew = new int[verts.Length];

            bool hasNorms = norms != null && norms.Length == verts.Length;
            bool hasUvs = uvs != null && uvs.Length == verts.Length;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 rel = verts[i] - b.min;
                int cx = Mathf.Clamp(Mathf.FloorToInt(rel.x * invX), 0, gridDivisions);
                int cy = Mathf.Clamp(Mathf.FloorToInt(rel.y * invY), 0, gridDivisions);
                int cz = Mathf.Clamp(Mathf.FloorToInt(rel.z * invZ), 0, gridDivisions);
                long key = ((long)cx << 32) | ((long)cy << 16) | (long)cz;

                if (!cellToIdx.TryGetValue(key, out int ni))
                {
                    ni = newVerts.Count;
                    cellToIdx[key] = ni;
                    newVerts.Add(verts[i]);
                    newNorms.Add(hasNorms ? norms[i] : Vector3.up);
                    newUvs.Add(hasUvs ? uvs[i] : Vector2.zero);
                }
                oldToNew[i] = ni;
            }

            var newTris = new List<int>(tris.Length / 4);
            for (int i = 0; i < tris.Length; i += 3)
            {
                int a = oldToNew[tris[i]];
                int c = oldToNew[tris[i + 1]];
                int d = oldToNew[tris[i + 2]];
                if (a != c && c != d && a != d)
                {
                    newTris.Add(a);
                    newTris.Add(c);
                    newTris.Add(d);
                }
            }
            if (newTris.Count < 12) return null;

            Mesh m = new Mesh();
            m.name = src.name + "_LOD1";
            m.indexFormat = newVerts.Count > 65530 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(newVerts);
            m.SetNormals(newNorms);
            m.SetUVs(0, newUvs);
            m.SetTriangles(newTris, 0);
            m.RecalculateBounds();
            return m;
        }

        [MenuItem("Tools/UltraRealism/Phase 0.5 - Optimize Performance Baseline")]
        public static string RunOptimization()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Main_Redesign.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main_Redesign.unity", OpenSceneMode.Single);

            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsMemoryBudget = 1024f;
            QualitySettings.streamingMipmapsMaxLevelReduction = 2;
            QualitySettings.shadowDistance = 55f;
            QualitySettings.lodBias = 0.70f;

            var urpAsset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset != null)
            {
                urpAsset.useSRPBatcher = true;
                urpAsset.shadowDistance = 55f;
                urpAsset.shadowCascadeCount = 2;
                EditorUtility.SetDirty(urpAsset);
            }

            var terr = Terrain.activeTerrain;
            if (terr != null)
            {
                terr.treeBillboardDistance = 24f;
                terr.treeMaximumFullLODCount = 16;
                terr.detailObjectDistance = 24f;
                terr.heightmapPixelError = 12f;
                terr.treeCrossFadeLength = 5f;
            }

            if (!AssetDatabase.IsValidFolder("Assets/_UltraRealism/Prefabs/LODMeshes"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_UltraRealism/Prefabs"))
                    AssetDatabase.CreateFolder("Assets/_UltraRealism", "Prefabs");
                AssetDatabase.CreateFolder("Assets/_UltraRealism/Prefabs", "LODMeshes");
            }

            int lod1Created = 0;
            int shadowCulled = 0;
            var cachedLod1 = new Dictionary<Mesh, Mesh>();

            foreach (var mf in GameObject.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                int tris = mf.sharedMesh.triangles.Length / 3;
                if (tris < 8000) continue;

                Vector3 sz = mr.bounds.size;
                float maxDim = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));

                // Disable shadow casting on small props & dense plants so shadow pass doesn't 2x triangle count
                if (maxDim < 2.2f || tris > 80000)
                {
                    if (mr.shadowCastingMode != ShadowCastingMode.Off)
                    {
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        shadowCulled++;
                    }
                }

                // Skip LOD1 mesh generation if this GO is already an LOD1 child
                if (mf.gameObject.name.EndsWith("_LOD1_Proxy")) continue;

                var lg = mf.GetComponent<LODGroup>();
                if (lg == null) lg = mf.gameObject.AddComponent<LODGroup>();

                if (maxDim < 0.35f)
                {
                    // Micro-props (Walkman parts > 100k tris): cull past ~3.5m
                    lg.SetLODs(new LOD[] { new LOD(0.08f, new Renderer[] { mr }) });
                }
                else
                {
                    // Generate or reuse non-destructive LOD1 decimated mesh for >20k tri meshes
                    Mesh lod1Mesh = null;
                    if (tris >= 20000 && mf.sharedMesh.isReadable)
                    {
                        if (!cachedLod1.TryGetValue(mf.sharedMesh, out lod1Mesh))
                        {
                            lod1Mesh = BuildDecimatedLOD1(mf.sharedMesh, maxDim > 3.0f ? 20 : 12);
                            if (lod1Mesh != null)
                            {
                                string safeName = string.Join("_", mf.sharedMesh.name.Split(Path.GetInvalidFileNameChars()));
                                string assetPath = $"Assets/_UltraRealism/Prefabs/LODMeshes/{safeName}_LOD1.asset";
                                if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) == null)
                                    AssetDatabase.CreateAsset(lod1Mesh, assetPath);
                                else
                                    lod1Mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                                cachedLod1[mf.sharedMesh] = lod1Mesh;
                                lod1Created++;
                            }
                        }
                    }

                    if (lod1Mesh != null)
                    {
                        Transform proxyTr = mf.transform.Find(mf.gameObject.name + "_LOD1_Proxy");
                        GameObject proxy = proxyTr != null ? proxyTr.gameObject : new GameObject(mf.gameObject.name + "_LOD1_Proxy");
                        proxy.transform.SetParent(mf.transform, false);
                        var pmf = proxy.GetComponent<MeshFilter>();
                        if (pmf == null) pmf = proxy.AddComponent<MeshFilter>();
                        pmf.sharedMesh = lod1Mesh;
                        var pmr = proxy.GetComponent<MeshRenderer>();
                        if (pmr == null) pmr = proxy.AddComponent<MeshRenderer>();
                        pmr.sharedMaterials = mr.sharedMaterials;
                        pmr.shadowCastingMode = ShadowCastingMode.Off;

                        lg.SetLODs(new LOD[]
                        {
                            new LOD(0.32f, new Renderer[] { mr }),
                            new LOD(0.025f, new Renderer[] { pmr })
                        });
                    }
                    else
                    {
                        lg.SetLODs(new LOD[] { new LOD(0.03f, new Renderer[] { mr }) });
                    }
                }
                lg.RecalculateBounds();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return $"OK: Phase 0.5 LOD1 pass | LOD1Created={lod1Created}, ShadowCulled={shadowCulled}";
        }
    }
}
