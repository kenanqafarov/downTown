using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace DistopiaGames.Stillness.Editor
{
    public static class RoadRevisionBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main_Redesign.unity";
        private const string TerrainDataPath = "Assets/_Project/Settings/WorldTerrainData.asset";

        public static float GetMainRoadZ(float wx) => 5.5f + Mathf.Sin(wx * 0.022f) * 14.0f;
        public static float GetSideTrackX(float wz) => -12.0f + Mathf.Sin(wz * 0.032f) * 16.0f;
        public static float GetCreekX(float wz) => 68.0f + Mathf.Sin(wz * 0.03f) * 14.0f;

        [MenuItem("Distopia Games/Redesign/Step B - Road & Parking Geometry")]
        public static void BuildRoadGeometryStepB()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            if (td == null)
            {
                Debug.LogError("[StepB] WorldTerrainData.asset not found!");
                return;
            }

            CarveTerrainRoadsAndDitches(td);
            ClearTreesAlongCorridors(td);
            BuildCreekWoodenBridges();
            BuildMotelGravelParkingCars();
            RebakeNavMesh(td);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[StepB] Road geometry (6.5m + shoulders, crown, 0.5m ditches, 3 passing bays, 35x15m parking, 2 bridges, NavMesh) complete.");
        }

        private static void CarveTerrainRoadsAndDitches(TerrainData td)
        {
            int hRes = td.heightmapResolution;
            int aRes = td.alphamapResolution;
            float mapSize = td.size.x;
            float maxH = td.size.y;

            float[,] heights = new float[hRes, hRes];
            float[] bayCentersX = { -110f, 40f, 125f };

            for (int z = 0; z < hRes; z++)
            {
                for (int x = 0; x < hRes; x++)
                {
                    float wx = (x / (float)(hRes - 1) - 0.5f) * mapSize;
                    float wz = (z / (float)(hRes - 1) - 0.5f) * mapSize;

                    // Base rolling hills + outer mountain barrier
                    float n = Mathf.PerlinNoise((wx + 500f) * 0.012f, (wz + 500f) * 0.012f) * 0.20f
                            + Mathf.PerlinNoise((wx + 120f) * 0.03f, (wz + 120f) * 0.03f) * 0.06f;
                    float edgeDist = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz));
                    float ridge = Mathf.InverseLerp(155f, 198f, edgeDist);
                    float baseH = 0.04f + n * 0.25f + ridge * ridge * 0.55f; // baseline ~1.44m so 0.5m ditches never clamp to 0

                    // Motel 35x15m parking plateau (x in [-24..11], z in [-1..14])
                    bool inParking = wx >= -24f && wx <= 11f && wz >= -1f && wz <= 14f;
                    float hubDist = Mathf.Max(Mathf.Abs(wx + 6f), Mathf.Abs(wz - 2f));
                    float hubFlatten = Mathf.InverseLerp(22f, 44f, hubDist);

                    float roadZ = GetMainRoadZ(wx);
                    float dRoad = Mathf.Abs(wz - roadZ);

                    // Passing bays: 12m long, 9m wide (half-width 4.5m extra on +Z side)
                    bool inBay = false;
                    foreach (float bx in bayCentersX)
                    {
                        if (Mathf.Abs(wx - bx) <= 6.0f && wz >= roadZ - 4.0f && wz <= roadZ + 5.5f)
                        {
                            inBay = true;
                            break;
                        }
                    }

                    // Side track (3.75m wide, turnout at z=-80)
                    float trackX = GetSideTrackX(wz);
                    float dTrack = wz < -1f ? Mathf.Abs(wx - trackX) : 999f;
                    bool inTrackTurnout = wz >= -86f && wz <= -74f && Mathf.Abs(wx - trackX) <= 4.5f;

                    float creekX = GetCreekX(wz);
                    float dCreek = Mathf.Abs(wx - creekX);

                    float targetH = baseH * hubFlatten + 0.04f * (1f - hubFlatten);

                    if (inParking || hubDist < 22f)
                    {
                        targetH = 0f;
                    }
                    else if (inBay || dRoad <= 3.25f)
                    {
                        // Shallow roadbed with raised center crown (+0.08m)
                        float crown = (1f - Mathf.Clamp01(dRoad / 3.25f)) * (0.08f / maxH);
                        targetH = 0.002f + crown;
                    }
                    else if (dRoad <= 4.0f)
                    {
                        // 0.75m soft shoulder
                        targetH = 0.001f;
                    }
                    else if (dRoad <= 6.0f)
                    {
                        // 0.5m deep drainage ditch on both sides
                        float ditch = Mathf.Sin(((dRoad - 4.0f) / 2.0f) * Mathf.PI) * (0.50f / maxH);
                        targetH = Mathf.Max(0.001f, 0.025f - ditch);
                    }
                    else if (inTrackTurnout || dTrack <= 1.9f)
                    {
                        targetH = Mathf.Min(targetH, 0.02f);
                    }
                    else if (dCreek < 7.5f && dRoad > 6.5f)
                    {
                        targetH = Mathf.Max(0.001f, targetH - (1f - dCreek / 7.5f) * (1.1f / maxH));
                    }

                    heights[z, x] = Mathf.Clamp01(targetH);
                }
            }
            td.SetHeights(0, 0, heights);

            // Paint temporary dirt/snow splatmap (Step C will refine textures & rut detail)
            float[,,] alpha = new float[aRes, aRes, 5];
            for (int z = 0; z < aRes; z++)
            {
                for (int x = 0; x < aRes; x++)
                {
                    float nx = x / (float)(aRes - 1);
                    float nz = z / (float)(aRes - 1);
                    float wx = (nx - 0.5f) * mapSize;
                    float wz = (nz - 0.5f) * mapSize;

                    float roadZ = GetMainRoadZ(wx);
                    float dRoad = Mathf.Abs(wz - roadZ);
                    bool inParking = wx >= -24f && wx <= 11f && wz >= -1f && wz <= 14f;
                    float trackX = GetSideTrackX(wz);
                    float dTrack = wz < -1f ? Mathf.Abs(wx - trackX) : 999f;

                    float wSnow = 1f, wPacked = 0f, wMud = 0f;
                    if (inParking || dRoad <= 3.25f) { wMud = 0.65f; wPacked = 0.35f; wSnow = 0f; }
                    else if (dRoad <= 4.5f || dTrack <= 2.0f) { wPacked = 0.65f; wMud = 0.25f; wSnow = 0.10f; }

                    float sum = wSnow + wPacked + wMud;
                    alpha[z, x, 0] = wSnow / sum;
                    alpha[z, x, 1] = wPacked / sum;
                    alpha[z, x, 2] = 0f; // NO asphalt
                    alpha[z, x, 3] = wMud / sum;
                    alpha[z, x, 4] = 0f;
                }
            }
            td.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(td);
        }

        private static void ClearTreesAlongCorridors(TerrainData td)
        {
            float mapSize = td.size.x;
            var kept = new List<TreeInstance>();
            foreach (var ti in td.treeInstances)
            {
                float wx = (ti.position.x - 0.5f) * mapSize;
                float wz = (ti.position.z - 0.5f) * mapSize;

                float roadZ = GetMainRoadZ(wx);
                float dRoad = Mathf.Abs(wz - roadZ);
                float trackX = GetSideTrackX(wz);
                float dTrack = wz < -1f ? Mathf.Abs(wx - trackX) : 999f;
                bool inParking = wx >= -28f && wx <= 15f && wz >= -5f && wz <= 18f;

                // Keep trees at least 3.5-4m back from road/track edge (dRoad >= 8.0, dTrack >= 5.5)
                if (dRoad >= 8.0f && dTrack >= 5.5f && !inParking)
                {
                    kept.Add(ti);
                }
            }
            td.SetTreeInstances(kept.ToArray(), true);
        }

        private static void BuildCreekWoodenBridges()
        {
            DestroyIfExists("CreekBridges");
            var root = new GameObject("CreekBridges");
            var woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_weathered_wood_planks.mat");

            // Bridge 1 on Main Road over Creek (x ~ 68, z ~ GetMainRoadZ(68)), 7.2m wide (>=5m)
            SpawnBridge(root.transform, "MainRoad_WoodenBridge", new Vector3(68f, 0.08f, GetMainRoadZ(68f)), 14f, 7.2f, woodMat);
            // Bridge 2 on East Side Track (x ~ 68, z = -45), 5.6m wide (>=5m)
            SpawnBridge(root.transform, "SideTrack_WoodenBridge", new Vector3(68f, 0.15f, -45f), 14f, 5.6f, woodMat);
        }

        private static void SpawnBridge(Transform parent, string name, Vector3 pos, float spanX, float widthZ, Material mat)
        {
            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = name;
            deck.transform.SetParent(parent, false);
            deck.transform.position = pos;
            deck.transform.localScale = new Vector3(spanX, 0.35f, widthZ);
            deck.isStatic = true;
            if (mat != null) deck.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildMotelGravelParkingCars()
        {
            DestroyIfExists("ParkedCars_Additional");
            var root = new GameObject("ParkedCars_Additional");
            var metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/PBR_painted_metal.mat");

            // 6 parked car slots in the 35x15m motel parking lot at slight natural angles
            (Vector3 pos, float yaw)[] slots =
            {
                (new Vector3(-18.5f, 0.65f, 1.5f), 12f),
                (new Vector3(-13.5f, 0.65f, 2.0f), -6f),
                (new Vector3(-8.5f, 0.65f, 9.5f), 174f),
                (new Vector3(4.5f, 0.65f, 9.8f), -168f),
                (new Vector3(8.5f, 0.65f, 2.2f), 8f),
            };
            for (int i = 0; i < slots.Length; i++)
            {
                var car = GameObject.CreatePrimitive(PrimitiveType.Cube);
                car.name = $"ParkedCar_Placeholder_{i + 1}";
                car.transform.SetParent(root.transform, false);
                car.transform.position = slots[i].pos;
                car.transform.rotation = Quaternion.Euler(0f, slots[i].yaw, 0f);
                car.transform.localScale = new Vector3(1.85f, 1.25f, 4.3f);
                if (metalMat != null) car.GetComponent<Renderer>().sharedMaterial = metalMat;
            }
        }

        private static void RebakeNavMesh(TerrainData td)
        {
            var sources = new List<NavMeshBuildSource>();
            var markups = new List<NavMeshBuildMarkup>();
            var bounds = new Bounds(new Vector3(0f, td.size.y * 0.5f, 0f), new Vector3(td.size.x, td.size.y + 10f, td.size.z));
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources, bounds, Vector3.zero, Quaternion.identity);
            if (data != null)
            {
                string navPath = "Assets/_Project/Settings/MainNavMesh.asset";
                if (AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath) != null) AssetDatabase.DeleteAsset(navPath);
                AssetDatabase.CreateAsset(data, navPath);
                NavMesh.RemoveAllNavMeshData();
                NavMesh.AddNavMeshData(data);
            }
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
