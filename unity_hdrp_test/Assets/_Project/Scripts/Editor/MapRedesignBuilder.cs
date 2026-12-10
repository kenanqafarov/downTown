using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace DistopiaGames.Stillness.Editor
{
    public static class MapRedesignBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main_Redesign.unity";
        private const float MapSize = 400f;
        private const float MaxHeight = 36f;

        [MenuItem("Distopia Games/Redesign/Phase 3 - Build 400x400m Map")]
        public static void BuildMapPhase3()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Disable old small-box world elements so 400x400 Terrain takes over
            DisableIfExists("WorldGround");
            DisableIfExists("IronFenceBorder");
            DisableIfExists("SurroundingForest");
            DisableIfExists("SafetyFloor");

            DestroyIfExists("WorldTerrain");
            DestroyIfExists("FrozenCreek");
            DestroyIfExists("MotelHubProps");
            DestroyIfExists("Map_POIs");
            DestroyIfExists("NavMesh_Holder");

            var terrainData = CreateTerrainData();
            var terrainGo = Terrain.CreateTerrainGameObject(terrainData);
            terrainGo.name = "WorldTerrain";
            terrainGo.transform.position = new Vector3(-MapSize * 0.5f, 0f, -MapSize * 0.5f);
            terrainGo.isStatic = true;

            var terrain = terrainGo.GetComponent<Terrain>();
            terrain.treeDistance = 140f;
            terrain.treeBillboardDistance = 70f;
            terrain.treeCrossFadeLength = 15f;
            terrain.treeMaximumFullLODCount = 45;
            terrain.detailObjectDistance = 50f;
            terrain.heightmapPixelError = 8f;

            // Populate dense pine forest using LODGroup prefabs
            PopulateForest(terrain, terrainData);

            // Frozen creek water/ice plane
            BuildFrozenCreek();

            // Motel Hub extra props (gas pump, dumpster, phone booth, shed, guard rails, water tower)
            BuildMotelHubProps(terrain);

            // 7 Original POIs connected around the 400x400m world
            BuildPointsOfInterest(terrain);

            // Bake runtime NavMesh across the walkable world
            BakeNavMesh(terrainData);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Phase3] Built 400x400m Terrain, dense LOD forest, Motel Hub props, 7 POIs, and NavMesh.");
        }

        private static TerrainData CreateTerrainData()
        {
            const int res = 257;
            var td = new TerrainData
            {
                heightmapResolution = res,
                size = new Vector3(MapSize, MaxHeight, MapSize),
                alphamapResolution = 256,
            };

            float[,] heights = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float wx = (x / (float)(res - 1) - 0.5f) * MapSize;
                    float wz = (z / (float)(res - 1) - 0.5f) * MapSize;

                    // Base rolling hills
                    float n = Mathf.PerlinNoise((wx + 500f) * 0.012f, (wz + 500f) * 0.012f) * 0.25f
                            + Mathf.PerlinNoise((wx + 120f) * 0.03f, (wz + 120f) * 0.03f) * 0.08f;

                    // Flatten central Motel Hub + main road
                    float hubDist = Mathf.Max(Mathf.Abs(wx + 4f), Mathf.Abs(wz - 2f));
                    float hubBlend = Mathf.InverseLerp(26f, 52f, hubDist);

                    // Winding road center X(z) = -8 + sin(z * 0.025) * 18 for z > 4
                    float roadCenterX = -8f + Mathf.Sin(wz * 0.025f) * 18f;
                    float roadDist = wz > 4f ? Mathf.Abs(wx - roadCenterX) : 999f;
                    float roadFlatten = Mathf.InverseLerp(6f, 16f, roadDist);

                    float h = n * hubBlend * roadFlatten;

                    // Carve gentle frozen creek bed along east/south (x ~ 65 + sin(z*0.03)*14)
                    float creekX = 68f + Mathf.Sin(wz * 0.03f) * 14f;
                    float creekDist = Mathf.Abs(wx - creekX);
                    if (creekDist < 10f && hubDist > 34f)
                    {
                        float dip = (1f - creekDist / 10f) * 0.06f;
                        h = Mathf.Max(0.01f, h + 0.07f - dip);
                    }
                    else
                    {
                        h += 0.07f; // baseline at ~2.52m? Wait: keep baseline at 0.0 so Motel stays at y=0!
                    }

                    // Keep Motel Hub & Road at y = 0.0, outer hills rise naturally up to 24m as natural barriers
                    float edgeDist = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz));
                    float ridge = Mathf.InverseLerp(155f, 198f, edgeDist);
                    float finalY = (n * hubBlend * roadFlatten) * 0.45f + ridge * ridge * 0.65f;

                    if (creekDist < 9f && hubDist > 34f && edgeDist < 165f)
                    {
                        finalY = Mathf.Max(-0.03f, finalY - (1f - creekDist / 9f) * 0.04f);
                    }

                    heights[z, x] = Mathf.Clamp01(finalY);
                }
            }
            td.SetHeights(0, 0, heights);

            // 5 TerrainLayers using Phase 2 generated PBR textures
            string[] layerSpecs = { "snow", "packed_snow", "wet_asphalt", "frozen_mud", "concrete" };
            var layers = new TerrainLayer[layerSpecs.Length];
            for (int i = 0; i < layerSpecs.Length; i++)
            {
                string s = layerSpecs[i];
                string lp = $"Assets/_Project/Settings/Layer_{s}.terrainlayer";
                var tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(lp);
                if (tl == null)
                {
                    tl = new TerrainLayer();
                    AssetDatabase.CreateAsset(tl, lp);
                }
                tl.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Textures/Generated/{s}_albedo.png");
                tl.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Textures/Generated/{s}_normal.png");
                tl.tileSize = new Vector2(10f, 10f);
                EditorUtility.SetDirty(tl);
                layers[i] = tl;
            }
            td.terrainLayers = layers;

            // Paint splatmap (road, steep rock, creek mud, packed snow paths, deep snow)
            int aRes = td.alphamapResolution;
            float[,,] alpha = new float[aRes, aRes, 5];
            for (int z = 0; z < aRes; z++)
            {
                for (int x = 0; x < aRes; x++)
                {
                    float nx = x / (float)(aRes - 1);
                    float nz = z / (float)(aRes - 1);
                    float wx = (nx - 0.5f) * MapSize;
                    float wz = (nz - 0.5f) * MapSize;
                    float slope = td.GetSteepness(nx, nz);

                    float roadCenterX = -8f + Mathf.Sin(wz * 0.025f) * 18f;
                    float roadDist = wz > 4f ? Mathf.Abs(wx - roadCenterX) : 999f;
                    float creekX = 68f + Mathf.Sin(wz * 0.03f) * 14f;
                    float creekDist = Mathf.Abs(wx - creekX);

                    float wSnow = 1f, wPacked = 0f, wAsphalt = 0f, wMud = 0f, wRock = 0f;
                    if (roadDist < 4.5f)
                    {
                        wAsphalt = 1f; wSnow = 0f;
                    }
                    else if (roadDist < 7.5f)
                    {
                        wPacked = 0.7f; wSnow = 0.3f;
                    }
                    else if (creekDist < 8f)
                    {
                        wMud = 0.8f; wPacked = 0.2f; wSnow = 0f;
                    }
                    else if (slope > 28f)
                    {
                        wRock = 0.85f; wMud = 0.15f; wSnow = 0f;
                    }
                    else if (Mathf.Max(Mathf.Abs(wx + 4f), Mathf.Abs(wz - 2f)) < 28f)
                    {
                        wPacked = 0.75f; wSnow = 0.25f;
                    }

                    float sum = wSnow + wPacked + wAsphalt + wMud + wRock;
                    alpha[z, x, 0] = wSnow / sum;
                    alpha[z, x, 1] = wPacked / sum;
                    alpha[z, x, 2] = wAsphalt / sum;
                    alpha[z, x, 3] = wMud / sum;
                    alpha[z, x, 4] = wRock / sum;
                }
            }
            td.SetAlphamaps(0, 0, alpha);

            string tdPath = "Assets/_Project/Settings/WorldTerrainData.asset";
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(tdPath) != null) AssetDatabase.DeleteAsset(tdPath);
            AssetDatabase.CreateAsset(td, tdPath);
            return td;
        }

        private static void PopulateForest(Terrain terrain, TerrainData td)
        {
            var treePrefabs = new List<TreePrototype>();
            GameObject tallPinePrefab = CreateOrLoadTreePrefab("PineTree_Tall", true);
            GameObject bushPrefab = CreateOrLoadTreePrefab("PineTree_Bush", false);
            if (tallPinePrefab != null) treePrefabs.Add(new TreePrototype { prefab = tallPinePrefab });
            if (bushPrefab != null) treePrefabs.Add(new TreePrototype { prefab = bushPrefab });
            if (treePrefabs.Count == 0) return;

            td.treePrototypes = treePrefabs.ToArray();
            var instances = new List<TreeInstance>();
            var rng = new System.Random(1337);

            for (int i = 0; i < 850; i++)
            {
                float wx = (float)(rng.NextDouble() * 360.0 - 180.0);
                float wz = (float)(rng.NextDouble() * 360.0 - 180.0);

                // Keep clear of Motel Hub, winding road, and creek bed
                if (Mathf.Max(Mathf.Abs(wx + 4f), Mathf.Abs(wz - 2f)) < 28f) continue;
                float roadCenterX = -8f + Mathf.Sin(wz * 0.025f) * 18f;
                if (wz > 4f && Mathf.Abs(wx - roadCenterX) < 8.5f) continue;
                float creekX = 68f + Mathf.Sin(wz * 0.03f) * 14f;
                if (Mathf.Abs(wx - creekX) < 9.0f) continue;

                float nx = (wx + MapSize * 0.5f) / MapSize;
                float nz = (wz + MapSize * 0.5f) / MapSize;
                float ny = td.GetInterpolatedHeight(nx, nz) / MaxHeight;

                int protoIdx = (treePrefabs.Count > 1 && rng.NextDouble() < 0.25) ? 1 : 0;
                float s = 0.75f + (float)rng.NextDouble() * 0.65f;
                instances.Add(new TreeInstance
                {
                    position = new Vector3(nx, ny, nz),
                    prototypeIndex = protoIdx,
                    widthScale = s,
                    heightScale = s * (0.9f + (float)rng.NextDouble() * 0.25f),
                    rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }
            td.SetTreeInstances(instances.ToArray(), true);
        }

        private static GameObject CreateOrLoadTreePrefab(string name, bool tall)
        {
            string path = $"Assets/_Project/Prefabs/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject src = null;
            if (tall)
            {
                var motel = GameObject.Find("Environment_Motel");
                if (motel != null)
                {
                    foreach (var r in motel.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.gameObject.name.ToLowerInvariant().Contains("picea")) { src = r.gameObject; break; }
                    }
                }
            }
            else
            {
                src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/tree.fbx");
            }
            if (src == null) return null;

            var inst = Object.Instantiate(src);
            inst.name = name;
            inst.SetActive(true);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;

            // Add LODGroup for 60 FPS distance culling
            var lod = inst.GetComponent<LODGroup>();
            if (lod == null) lod = inst.AddComponent<LODGroup>();
            var rends = inst.GetComponentsInChildren<Renderer>(true);
            lod.SetLODs(new[] { new LOD(0.08f, rends) });
            lod.RecalculateBounds();

            var prefab = PrefabUtility.SaveAsPrefabAsset(inst, path);
            Object.DestroyImmediate(inst);
            return prefab;
        }

        private static void BuildFrozenCreek()
        {
            var creek = GameObject.CreatePrimitive(PrimitiveType.Cube);
            creek.name = "FrozenCreek";
            creek.transform.position = new Vector3(68f, -0.35f, 0f);
            creek.transform.localScale = new Vector3(11f, 0.2f, 320f);
            creek.isStatic = true;
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_dirty_glass.mat");
            if (mat != null) creek.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildMotelHubProps(Terrain terrain)
        {
            var root = new GameObject("MotelHubProps");
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_weathered_wood_planks.mat");
            var rust = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_rusty_corrugated_metal.mat");
            var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_painted_metal.mat");
            var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_dirty_glass.mat");

            SpawnPropBox(root.transform, "Prop_GasPump", new Vector3(-16f, 0f, 1.5f), new Vector3(0.7f, 1.9f, 0.6f), paint, terrain);
            SpawnPropBox(root.transform, "Prop_Dumpster", new Vector3(11.5f, 0f, -4.5f), new Vector3(2.2f, 1.3f, 1.4f), rust, terrain);
            SpawnPropBox(root.transform, "Prop_PhoneBooth", new Vector3(9.5f, 0f, 1.2f), new Vector3(1.0f, 2.3f, 1.0f), glass, terrain);
            SpawnPropBox(root.transform, "Prop_UtilityShed", new Vector3(-22f, 0f, -12f), new Vector3(4.5f, 2.8f, 3.8f), wood, terrain);
            SpawnPropBox(root.transform, "Landmark_WaterTower", new Vector3(-42f, 0f, -52f), new Vector3(5.0f, 16.0f, 5.0f), rust, terrain);
        }

        private static void BuildPointsOfInterest(Terrain terrain)
        {
            var root = new GameObject("Map_POIs");
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_weathered_wood_planks.mat");
            var rust = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_rusty_corrugated_metal.mat");
            var concrete = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_concrete.mat");

            SpawnPropBox(root.transform, "POI_1_AbandonedCabin", new Vector3(-95f, 0f, -85f), new Vector3(7f, 3.6f, 6f), wood, terrain);
            SpawnPropBox(root.transform, "POI_2_WatchTower", new Vector3(105f, 0f, -95f), new Vector3(4f, 14f, 4f), wood, terrain);
            SpawnPropBox(root.transform, "POI_3_CollapsedBridge", new Vector3(68f, 0f, 45f), new Vector3(12f, 1.2f, 4f), wood, terrain);
            SpawnPropBox(root.transform, "POI_4_DinerRuin", new Vector3(-110f, 0f, 80f), new Vector3(10f, 3.4f, 6f), concrete, terrain);
            SpawnPropBox(root.transform, "POI_5_SmallCemetery", new Vector3(115f, 0f, 105f), new Vector3(14f, 1.4f, 14f), concrete, terrain);
            SpawnPropBox(root.transform, "POI_6_MineEntrance", new Vector3(-145f, 0f, -15f), new Vector3(5f, 3.5f, 6f), wood, terrain);
            SpawnPropBox(root.transform, "POI_7_RadioHut", new Vector3(35f, 0f, -135f), new Vector3(4f, 12f, 4f), rust, terrain);
        }

        private static void SpawnPropBox(Transform parent, string name, Vector3 xz, Vector3 size, Material mat, Terrain terrain)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xz.x, y + size.y * 0.5f, xz.z);
            go.transform.localScale = size;
            go.isStatic = true;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BakeNavMesh(TerrainData td)
        {
            var sources = new List<NavMeshBuildSource>();
            var markups = new List<NavMeshBuildMarkup>();
            var bounds = new Bounds(new Vector3(0f, MaxHeight * 0.5f, 0f), new Vector3(MapSize, MaxHeight + 10f, MapSize));
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

            var settings = NavMesh.GetSettingsByID(0);
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data != null)
            {
                string navPath = "Assets/_Project/Settings/MainNavMesh.asset";
                if (AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath) != null) AssetDatabase.DeleteAsset(navPath);
                AssetDatabase.CreateAsset(data, navPath);
                NavMesh.RemoveAllNavMeshData();
                NavMesh.AddNavMeshData(data);
            }
        }

        private static void DisableIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) go.SetActive(false);
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
