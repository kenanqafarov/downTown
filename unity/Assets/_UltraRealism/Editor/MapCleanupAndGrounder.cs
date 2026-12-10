using UnityEngine;
using UnityEditor;
using DistopiaGames.Stillness.Vehicles;

namespace UltraRealism.Editor
{
    public static class MapCleanupAndGrounder
    {
        [MenuItem("Tools/UltraRealism/Cleanup & Ground Entire Map")]
        public static void Run()
        {
            var terrain = Terrain.activeTerrain;
            int fixedPoles = FixRoadPoles(terrain);
            int replacedCars = ReplacePlaceholderCars(terrain);
            int groundedProps = GroundGroups(terrain, new[] { "MotelHubProps", "Map_POIs", "Phase5_Props" });
            FixBridges(terrain);
            GroundStoryProps(terrain);

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log($"[MapCleanupAndGrounder] Done: polesFixed={fixedPoles}, placeholderCarsReplaced={replacedCars}, propsGrounded={groundedProps}");
        }

        private static float SampleTerrainY(Terrain t, Vector3 pos)
        {
            if (t == null) return 0f;
            return t.SampleHeight(pos) + t.transform.position.y;
        }

        private static int FixRoadPoles(Terrain t)
        {
            var root = GameObject.Find("Mafia2_RoadPoles");
            if (root == null) return 0;

            var darkMetalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_GullwingDarkInterior.mat");
            var lampGlowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_UltraRealism/Materials/Mat_PorchLampBulb.mat");
            if (lampGlowMat == null)
            {
                lampGlowMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                lampGlowMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.55f));
                lampGlowMat.EnableKeyword("_EMISSION");
                lampGlowMat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.35f) * 2.5f);
            }

            int count = 0;
            foreach (Transform pole in root.transform)
            {
                // Keep poles on the road shoulder, never inside the driveable bed
                float roadZ = 5.5f + Mathf.Sin(pole.position.x * 0.022f) * 14.0f;
                Vector3 p = pole.position;
                if (Mathf.Abs(p.z - roadZ) < 4.5f)
                    p.z = roadZ + (p.z >= roadZ ? 5.0f : -5.0f);

                // Ground pole cleanly 0.25m into terrain
                pole.position = p;
                var mr = pole.GetComponent<MeshRenderer>();
                float halfH = mr != null ? mr.bounds.extents.y : 2.4f;
                float ty = SampleTerrainY(t, p);
                p.y = ty + halfH - 0.25f;
                pole.position = p;

                // Face toward road centerline
                Vector3 toRoad = new Vector3(p.x, p.y, roadZ) - p;
                toRoad.y = 0f;
                if (toRoad.sqrMagnitude > 0.01f)
                    pole.rotation = Quaternion.LookRotation(toRoad.normalized, Vector3.up);

                // Add crossarm & streetlamp head if missing so it doesn't look like a cut-off stick
                if (pole.Find("PoleCrossarm") == null)
                {
                    var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    arm.name = "PoleCrossarm";
                    Object.DestroyImmediate(arm.GetComponent<Collider>());
                    arm.transform.SetParent(pole, false);
                    // Compensate for pole localScale so arm has clean world size
                    Vector3 invScale = new Vector3(
                        1f / Mathf.Max(0.01f, pole.localScale.x),
                        1f / Mathf.Max(0.01f, pole.localScale.y),
                        1f / Mathf.Max(0.01f, pole.localScale.z));
                    arm.transform.localPosition = new Vector3(0f, 0.46f, 0.45f * invScale.z);
                    arm.transform.localScale = Vector3.Scale(new Vector3(0.09f, 0.09f, 1.15f), invScale);
                    if (darkMetalMat != null) arm.GetComponent<MeshRenderer>().sharedMaterial = darkMetalMat;

                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bulb.name = "PoleLampHead";
                    Object.DestroyImmediate(bulb.GetComponent<Collider>());
                    bulb.transform.SetParent(pole, false);
                    bulb.transform.localPosition = new Vector3(0f, 0.43f, 0.95f * invScale.z);
                    bulb.transform.localScale = Vector3.Scale(new Vector3(0.24f, 0.14f, 0.24f), invScale);
                    bulb.GetComponent<MeshRenderer>().sharedMaterial = lampGlowMat;
                }
                count++;
            }
            return count;
        }

        private static int ReplacePlaceholderCars(Terrain t)
        {
            var root = GameObject.Find("ParkedCars_Additional");
            if (root == null) return 0;

            var template = GameObject.Find("MotelVintageMercedes");
            int replaced = 0;

            // Collect children first
            var children = new Transform[root.transform.childCount];
            for (int i = 0; i < children.Length; i++) children[i] = root.transform.GetChild(i);

            Color[] carTints = {
                new Color(0.16f, 0.20f, 0.26f),
                new Color(0.24f, 0.15f, 0.14f),
                new Color(0.20f, 0.22f, 0.20f)
            };

            for (int i = 0; i < children.Length; i++)
            {
                var c = children[i];
                if (!c.name.Contains("Placeholder")) continue;

                Vector3 pos = c.position;
                Quaternion rot = Quaternion.Euler(0f, -12f + i * 18f, 0f);
                Object.DestroyImmediate(c.gameObject);

                // Spawn at most 3 real classic parked cars, remove extra raw boxes
                if (template != null && replaced < 3)
                {
                    var clone = Object.Instantiate(template, root.transform);
                    clone.name = $"ParkedClassicCar_{replaced + 1}";
                    float ty = SampleTerrainY(t, pos);
                    clone.transform.position = new Vector3(pos.x, ty + 0.04f, pos.z);
                    clone.transform.rotation = rot;

                    // Ensure non-drivable and lights off
                    var vcc = clone.GetComponent<VintageCarController>();
                    if (vcc != null) Object.DestroyImmediate(vcc);
                    foreach (var l in clone.GetComponentsInChildren<Light>(true)) l.enabled = false;
                }
                replaced++;
            }
            return replaced;
        }

        private static int GroundGroups(Terrain t, string[] groupNames)
        {
            int count = 0;
            foreach (var gName in groupNames)
            {
                var group = GameObject.Find(gName);
                if (group == null) continue;
                foreach (Transform c in group.transform)
                {
                    var mr = c.GetComponentInChildren<MeshRenderer>();
                    if (mr == null) continue;
                    float ty = SampleTerrainY(t, mr.bounds.center);
                    float diff = mr.bounds.min.y - ty;
                    if (Mathf.Abs(diff) > 0.15f)
                    {
                        Vector3 p = c.position;
                        p.y -= (diff + 0.10f); // sink 10cm into terrain so edges never hover on slopes
                        c.position = p;
                        count++;
                    }
                }
            }
            return count;
        }

        private static void FixBridges(Terrain t)
        {
            var bridges = GameObject.Find("CreekBridges");
            if (bridges == null) return;
            foreach (Transform b in bridges.transform)
            {
                if (b.name.Contains("SideTrack"))
                {
                    float ty = SampleTerrainY(t, b.position);
                    Vector3 p = b.position;
                    p.y = ty + 0.05f;
                    b.position = p;
                }
            }
        }

        private static void GroundStoryProps(Terrain t)
        {
            var dumpster = GameObject.Find("Dumpster_Story");
            if (dumpster != null)
            {
                float ty = SampleTerrainY(t, dumpster.transform.position);
                dumpster.transform.position = new Vector3(dumpster.transform.position.x, ty + 0.58f, dumpster.transform.position.z);
            }
            var lighter = GameObject.Find("Lighter_Pickup");
            if (lighter != null)
            {
                float ty = SampleTerrainY(t, lighter.transform.position);
                lighter.transform.position = new Vector3(lighter.transform.position.x, ty + 0.05f, lighter.transform.position.z);
            }
        }
    }
}
