using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using DistopiaGames.Stillness.Vehicles;

namespace UltraRealism.Editor
{
    public static class FixGullwingInteriorSetup
    {
        private const string MeshDir = "Assets/_UltraRealism/Meshes";
        private const string MatDir = "Assets/_UltraRealism/Materials";

        [MenuItem("Tools/UltraRealism/Fix Gullwing Interior")]
        public static void Run()
        {
            var car = GameObject.Find("BlackGullwing300SL");
            if (car == null)
            {
                Debug.LogError("[FixGullwingInterior] BlackGullwing300SL not found in scene.");
                return;
            }

            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(MatDir);

            // 1. Materials
            var darkInteriorMat = GetOrCreateLitMaterial("Mat_GullwingDarkInterior.mat",
                new Color(0.045f, 0.05f, 0.055f, 1f), 0.1f, 0.35f, false);
            var dialFaceMat = GetOrCreateLitMaterial("Mat_GullwingDialFace.mat",
                new Color(0.08f, 0.085f, 0.09f, 1f), 0.05f, 0.25f, false,
                new Color(0.18f, 0.14f, 0.08f) * 0.6f); // subtle warm instrument backlight
            var gaugeGlassMat = GetOrCreateLitMaterial("Mat_GullwingGaugeGlass.mat",
                new Color(0.04f, 0.05f, 0.06f, 0.22f), 0.1f, 0.92f, true);
            var needleMat = GetOrCreateLitMaterial("Mat_GullwingNeedle.mat",
                new Color(0.95f, 0.22f, 0.08f, 1f), 0.0f, 0.5f, false,
                new Color(0.95f, 0.25f, 0.08f) * 1.4f);
            var chromeCapMat = GetOrCreateLitMaterial("Mat_GullwingChromeCap.mat",
                new Color(0.85f, 0.87f, 0.90f, 1f), 0.95f, 0.92f, false);

            // 2. Fix Steering Wheel (split static column/stalks from spinning wheel + center pivot)
            Transform wheelPivot = SetupSteeringWheel(car, darkInteriorMat);

            // 3. Fix Interior device_GW gauge glass & mirror_GW
            FixInteriorMaterials(car, gaugeGlassMat, chromeCapMat);

            // 4. Add opaque cabin backing so outside road/snow is never visible through dash/gearshift
            SetupCabinBacking(car, darkInteriorMat);

            // 5. Add Gauge Dial Faces & Animated Needles + Pedals
            var speedoNeedle = SetupDialAndNeedle(car, "SpeedoDial", new Vector3(-0.352f, 0.840f, 0.217f), dialFaceMat, needleMat, chromeCapMat);
            var tachNeedle = SetupDialAndNeedle(car, "TachDial", new Vector3(-0.212f, 0.840f, 0.217f), dialFaceMat, needleMat, chromeCapMat);
            var gasPedal = SetupPedal(car, "GasPedal_Pivot", new Vector3(-0.127f, 0.445f, 0.405f),
                new Vector3(0.042f, 0.110f, 0.014f), new Vector3(0f, -0.055f, 0f), darkInteriorMat, chromeCapMat);
            var brakePedal = SetupPedal(car, "BrakePedal_Pivot", new Vector3(-0.255f, 0.505f, 0.425f),
                new Vector3(0.065f, 0.052f, 0.016f), new Vector3(0f, -0.052f, 0f), darkInteriorMat, chromeCapMat);

            // 6. Wire VintageCarController
            var controller = car.GetComponent<VintageCarController>();
            if (controller != null)
            {
                var so = new SerializedObject(controller);
                so.FindProperty("steeringWheel").objectReferenceValue = wheelPivot;
                so.FindProperty("gasPedal").objectReferenceValue = gasPedal;
                so.FindProperty("brakePedal").objectReferenceValue = brakePedal;
                so.FindProperty("speedoNeedle").objectReferenceValue = speedoNeedle;
                so.FindProperty("tachNeedle").objectReferenceValue = tachNeedle;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(controller);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[FixGullwingInterior] Complete: centered steering wheel + static stalks, sealed cabin backing, animated needles & pedals.");
        }

        private static Transform SetupSteeringWheel(GameObject car, Material darkCenterMat)
        {
            // Find Volang_GW whether directly under car or already under SteeringWheel_Pivot
            Transform existingPivot = car.transform.Find("SteeringWheel_Pivot");
            Transform volang = car.transform.Find("Volang_GW");
            if (volang == null && existingPivot != null)
                volang = existingPivot.Find("Volang_GW");

            if (volang == null)
            {
                Debug.LogWarning("[FixGullwingInterior] Volang_GW not found.");
                return existingPivot;
            }

            // Reset Volang_GW to car direct child temporarily so math is clean
            volang.SetParent(car.transform, true);
            if (existingPivot != null) Object.DestroyImmediate(existingPivot.gameObject);

            var oldStatic = car.transform.Find("Volang_StaticColumn");
            if (oldStatic != null) Object.DestroyImmediate(oldStatic.gameObject);

            // Load original FBX Volang_GW mesh so split is always idempotent
            Mesh srcMesh = null;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/project-texture.fbx");
            if (fbx != null)
            {
                foreach (var mf in fbx.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.name == "Volang_GW") { srcMesh = mf.sharedMesh; break; }
                }
            }
            if (srcMesh == null) srcMesh = volang.GetComponent<MeshFilter>().sharedMesh;

            Vector3 wheelCenter = new Vector3(-0.2845f, 0.784f, 0.095f);
            Vector3 wheelForward = new Vector3(0f, -0.403f, 0.915f).normalized;
            Vector3 wheelUp = Vector3.Cross(wheelForward, Vector3.right).normalized;

            Mesh wheelMesh = SplitMeshByPlane(srcMesh, car.transform, volang, wheelCenter, wheelForward, 0.032f, keepFront: true);
            Mesh columnMesh = SplitMeshByPlane(srcMesh, car.transform, volang, wheelCenter, wheelForward, 0.032f, keepFront: false);

            string wheelMeshPath = Path.Combine(MeshDir, "Volang_WheelOnly.asset").Replace("\\", "/");
            string colMeshPath = Path.Combine(MeshDir, "Volang_StaticColumn.asset").Replace("\\", "/");
            SaveOrReplaceMeshAsset(wheelMesh, wheelMeshPath);
            SaveOrReplaceMeshAsset(columnMesh, colMeshPath);

            var wheelAsset = AssetDatabase.LoadAssetAtPath<Mesh>(wheelMeshPath);
            var colAsset = AssetDatabase.LoadAssetAtPath<Mesh>(colMeshPath);

            volang.GetComponent<MeshFilter>().sharedMesh = wheelAsset;
            var vMr = volang.GetComponent<MeshRenderer>();
            var vMats = vMr.sharedMaterials;
            if (vMats.Length > 3) vMats[3] = darkCenterMat; // center badge opaque
            vMr.sharedMaterials = vMats;

            // Create static column sibling
            var colGo = new GameObject("Volang_StaticColumn");
            colGo.transform.SetParent(car.transform, false);
            colGo.transform.localPosition = volang.localPosition;
            colGo.transform.localRotation = volang.localRotation;
            colGo.transform.localScale = volang.localScale;
            colGo.AddComponent<MeshFilter>().sharedMesh = colAsset;
            var cMr = colGo.AddComponent<MeshRenderer>();
            cMr.sharedMaterials = vMats;

            // Create centered SteeringWheel_Pivot
            var pivotGo = new GameObject("SteeringWheel_Pivot");
            pivotGo.transform.SetParent(car.transform, false);
            pivotGo.transform.localPosition = wheelCenter;
            pivotGo.transform.localRotation = Quaternion.LookRotation(wheelForward, wheelUp);
            pivotGo.transform.localScale = Vector3.one;

            volang.SetParent(pivotGo.transform, true);
            return pivotGo.transform;
        }

        private static Mesh SplitMeshByPlane(Mesh src, Transform car, Transform volang, Vector3 carCenter, Vector3 carNormal, float threshold, bool keepFront)
        {
            var dst = new Mesh();
            dst.name = src.name + (keepFront ? "_WheelOnly" : "_StaticColumn");
            dst.vertices = src.vertices;
            dst.normals = src.normals;
            dst.tangents = src.tangents;
            dst.uv = src.uv;
            dst.colors = src.colors;
            dst.subMeshCount = src.subMeshCount;

            var verts = src.vertices;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var tris = src.GetTriangles(s);
                var kept = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 cLocal = (
                        car.InverseTransformPoint(volang.TransformPoint(verts[tris[i]])) +
                        car.InverseTransformPoint(volang.TransformPoint(verts[tris[i + 1]])) +
                        car.InverseTransformPoint(volang.TransformPoint(verts[tris[i + 2]]))
                    ) / 3f;

                    float d = Vector3.Dot(cLocal - carCenter, carNormal);
                    bool isFront = (s == 3) || (d <= threshold);
                    if (isFront == keepFront)
                    {
                        kept.Add(tris[i]);
                        kept.Add(tris[i + 1]);
                        kept.Add(tris[i + 2]);
                    }
                }
                dst.SetTriangles(kept, s);
            }
            dst.RecalculateBounds();
            return dst;
        }

        private static void FixInteriorMaterials(GameObject car, Material gaugeGlassMat, Material mirrorMat)
        {
            var dev = car.transform.Find("Interior device_GW");
            if (dev != null)
            {
                var mr = dev.GetComponent<MeshRenderer>();
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name.Contains("Windshield"))
                        mats[i] = gaugeGlassMat;
                }
                mr.sharedMaterials = mats;
            }

            var mirror = car.transform.Find("mirror_GW");
            if (mirror != null)
            {
                var mr = mirror.GetComponent<MeshRenderer>();
                var mats = mr.sharedMaterials;
                if (mats.Length > 1 && mats[1] != null && mats[1].name.Contains("Windshield"))
                    mats[1] = mirrorMat;
                mr.sharedMaterials = mats;
            }
        }

        private static void SetupCabinBacking(GameObject car, Material darkMat)
        {
            var old = car.transform.Find("CabinBacking_Group");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var group = new GameObject("CabinBacking_Group");
            group.transform.SetParent(car.transform, false);

            CreateBackingBox(group.transform, "DashGaugeBacking", new Vector3(-0.20f, 0.77f, 0.285f), new Vector3(0.70f, 0.14f, 0.03f), darkMat);
            CreateBackingBox(group.transform, "FirewallBacking", new Vector3(0f, 0.50f, 0.50f), new Vector3(1.10f, 0.60f, 0.04f), darkMat);
            CreateBackingBox(group.transform, "FloorTunnelBacking", new Vector3(0f, 0.20f, 0.12f), new Vector3(1.12f, 0.04f, 0.80f), darkMat);
        }

        private static void CreateBackingBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static Transform SetupDialAndNeedle(GameObject car, string prefix, Vector3 centerCarLocal, Material dialMat, Material needleMat, Material capMat)
        {
            var old = car.transform.Find(prefix + "_Group");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var group = new GameObject(prefix + "_Group");
            group.transform.SetParent(car.transform, false);
            group.transform.localPosition = centerCarLocal;

            // Opaque circular dial face just behind the glass
            var dial = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dial.name = prefix + "_Face";
            Object.DestroyImmediate(dial.GetComponent<Collider>());
            dial.transform.SetParent(group.transform, false);
            dial.transform.localPosition = new Vector3(0f, 0f, 0.005f);
            dial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            dial.transform.localScale = new Vector3(0.132f, 0.002f, 0.132f);
            dial.GetComponent<MeshRenderer>().sharedMaterial = dialMat;

            // Needle Pivot
            var needlePivot = new GameObject(prefix + "_NeedlePivot");
            needlePivot.transform.SetParent(group.transform, false);
            needlePivot.transform.localPosition = new Vector3(0f, 0f, -0.001f);

            var needleBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            needleBar.name = "Needle";
            Object.DestroyImmediate(needleBar.GetComponent<Collider>());
            needleBar.transform.SetParent(needlePivot.transform, false);
            needleBar.transform.localPosition = new Vector3(0f, 0.016f, 0f);
            needleBar.transform.localScale = new Vector3(0.0038f, 0.038f, 0.0025f);
            needleBar.GetComponent<MeshRenderer>().sharedMaterial = needleMat;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "CenterCap";
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.transform.SetParent(needlePivot.transform, false);
            cap.transform.localPosition = Vector3.zero;
            cap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            cap.transform.localScale = new Vector3(0.016f, 0.003f, 0.016f);
            cap.GetComponent<MeshRenderer>().sharedMaterial = capMat;

            return needlePivot.transform;
        }

        private static Transform SetupPedal(GameObject car, string name, Vector3 pivotPos, Vector3 padScale, Vector3 padOffset, Material padMat, Material armMat)
        {
            var old = car.transform.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var pivot = new GameObject(name);
            pivot.transform.SetParent(car.transform, false);
            pivot.transform.localPosition = pivotPos;
            pivot.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);

            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.name = "Arm";
            Object.DestroyImmediate(arm.GetComponent<Collider>());
            arm.transform.SetParent(pivot.transform, false);
            arm.transform.localPosition = padOffset * 0.5f;
            arm.transform.localScale = new Vector3(0.012f, Mathf.Abs(padOffset.y), 0.010f);
            arm.GetComponent<MeshRenderer>().sharedMaterial = armMat;

            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = "Pad";
            Object.DestroyImmediate(pad.GetComponent<Collider>());
            pad.transform.SetParent(pivot.transform, false);
            pad.transform.localPosition = padOffset + new Vector3(0f, 0f, -0.008f);
            pad.transform.localScale = padScale;
            pad.GetComponent<MeshRenderer>().sharedMaterial = padMat;

            return pivot.transform;
        }

        private static void SaveOrReplaceMeshAsset(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
        }

        private static Material GetOrCreateLitMaterial(string fileName, Color baseColor, float metallic, float smoothness, bool transparent, Color? emission = null)
        {
            string path = Path.Combine(MatDir, fileName).Replace("\\", "/");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.renderQueue = 2000;
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
