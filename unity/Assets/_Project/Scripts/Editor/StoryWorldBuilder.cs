using UnityEngine;
using UnityEditor;
using DistopiaGames.Stillness.Story;
using DistopiaGames.Stillness.Interaction;
using DistopiaGames.Stillness.Vehicles;
using DistopiaGames.Stillness.AI;

namespace DistopiaGames.Stillness.Editor
{
    public static class StoryWorldBuilder
    {
        [MenuItem("Tools/Story/Build Full Story World")]
        public static void Build()
        {
            var directorGo = GameObject.Find("StoryDirector");
            if (directorGo == null) directorGo = new GameObject("StoryDirector");
            var director = directorGo.GetComponent<StoryDirector>() ?? directorGo.AddComponent<StoryDirector>();

            // 1. Markers
            var arrivalMarker = EnsureMarker("MotelArrivalMarker", new Vector3(-2.5f, 0.25f, 2.2f));
            float bx = -56f;
            float bz = 5.5f + Mathf.Sin(bx * 0.022f) * 14.0f;
            Terrain t = Terrain.activeTerrain;
            float by = (t != null ? t.SampleHeight(new Vector3(bx, 0f, bz)) + t.transform.position.y : 0f) + 0.4f;
            var bridgeMarker = EnsureMarker("Bridge_EscapeMarker", new Vector3(bx, by, bz));

            // 2. Porch NPCs (Nermin, Resad, Murad)
            BuildPorchNPCs();

            // 3. Guestbook on Reception Desk
            BuildPropInteractable("Guestbook_Interactable", new Vector3(-2.40f, 1.05f, -8.35f),
                new Vector3(0.32f, 0.04f, 0.24f), new Color(0.28f, 0.14f, 0.08f),
                StoryInteractableType.Guestbook, "Qeydiyyat Defterine bax", 2.8f);

            // 4. Dumpster + Lighter behind Motel
            BuildDumpsterAndLighter();

            // 5. Glovebox Key on BlackGullwing300SL
            var car = GameObject.Find("BlackGullwing300SL");
            if (car != null)
            {
                var oldGb = car.transform.Find("GloveboxKey_Interactable");
                if (oldGb != null) Object.DestroyImmediate(oldGb.gameObject);
                var gbGo = new GameObject("GloveboxKey_Interactable");
                gbGo.transform.SetParent(car.transform, false);
                gbGo.transform.localPosition = new Vector3(0.15f, 0.75f, 0.25f);
                var si = gbGo.AddComponent<StoryInteractable>();
                si.Configure(StoryInteractableType.GloveboxKey, "Elcek qutusunu yoxla (Otaq 7 acari)", 3.2f);
            }

            // 6. Room 7 Door, Light, Dictaphone & Camera Spot
            var (camSpot, lookTarget) = BuildRoom7();

            // 7. Wire StoryDirector
            var so = new SerializedObject(director);
            so.FindProperty("taxiCar").objectReferenceValue = car != null ? car.GetComponent<VintageCarController>() : null;
            so.FindProperty("motelArrivalMarker").objectReferenceValue = arrivalMarker.transform;
            so.FindProperty("bridgeEscapeMarker").objectReferenceValue = bridgeMarker.transform;
            so.FindProperty("room7CameraSpot").objectReferenceValue = camSpot;
            so.FindProperty("room7LookTarget").objectReferenceValue = lookTarget;
            so.FindProperty("motelClerk").objectReferenceValue = Object.FindAnyObjectByType<MotelClerkNPC>();
            so.FindProperty("stalkerAI").objectReferenceValue = Object.FindAnyObjectByType<StalkerAI>();
            so.FindProperty("hitchhikerObj").objectReferenceValue = GameObject.Find("Hitchhiker Guy");
            so.FindProperty("startInPrologueDriverPOV").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(director);

            Debug.Log("[StoryWorldBuilder] Full story world built and wired in Main_Redesign.");
        }

        private static GameObject EnsureMarker(string name, Vector3 pos)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            go.transform.position = pos;
            go.SetActive(true);
            return go;
        }

        private static void BuildPorchNPCs()
        {
            var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Prefabs/aman.prefab");
            if (npcPrefab == null) npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/cool_man.fbx");

            // Nermin (Bench)
            var nermin = CreateNPCObject("NPC_Nermin", npcPrefab, new Vector3(0.51f, 0.25f, -3.45f), Quaternion.Euler(0f, 180f, 0f), new Color(0.82f, 0.84f, 0.88f));
            var phoneLightGo = new GameObject("PhoneGlow");
            phoneLightGo.transform.SetParent(nermin.transform, false);
            phoneLightGo.transform.localPosition = new Vector3(0f, 1.30f, 0.35f);
            var pl = phoneLightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.70f, 0.88f, 1.0f);
            pl.intensity = 1.2f;
            pl.range = 1.8f;

            var nNpc = nermin.AddComponent<StoryNPC>();
            nNpc.Configure(StoryNPCRole.Nermin_Bench, "Nermin",
                new[]
                {
                    new StoryNPC.Line { speaker = "Nermin", text = "Sende sebeke tutur? Menim telefonum saat ikiden beri hec yere zeng vurmur." },
                    new StoryNPC.Line { speaker = "Sen",    text = "Yolda radio da kesildi. Qasirga qulleleri sondurub yeqin." },
                    new StoryNPC.Line { speaker = "Nermin", text = "Yox... Saat 02:14-den beri bir deqiqe de kecmeyib. Bax, ekran donub." }
                },
                new[]
                {
                    new StoryNPC.Line { speaker = "Nermin", text = "Hele de 02:14... Hec kim buradan cixa bilmir." }
                });

            // Resad (Table)
            var resad = CreateNPCObject("NPC_Resad", npcPrefab, new Vector3(-9.45f, 0.20f, -4.10f), Quaternion.Euler(0f, 90f, 0f), new Color(0.75f, 0.30f, 0.16f));
            var rNpc = resad.AddComponent<StoryNPC>();
            rNpc.Configure(StoryNPCRole.Resad_Table, "Resad",
                new[]
                {
                    new StoryNPC.Line { speaker = "Resad", text = "Yene bir Gullwing... Bes o biri hara getdi?" },
                    new StoryNPC.Line { speaker = "Sen",   text = "Ne o biri? Men seherden teze gelirem." },
                    new StoryNPC.Line { speaker = "Resad", text = "Iki gun evvel de biri bele deyirdi. Elcek qutuna baxmagi unutma — belke oz acarin oradadir." }
                },
                new[]
                {
                    new StoryNPC.Line { speaker = "Resad", text = "Korpude qeza olanda men ilk goren idim... Qorxudan hec kime demedim." }
                });

            // Murad (Room 7 Door)
            var murad = CreateNPCObject("NPC_Murad", npcPrefab, new Vector3(5.30f, 0.25f, -3.40f), Quaternion.Euler(0f, 180f, 0f), new Color(0.15f, 0.16f, 0.18f));
            var mNpc = murad.AddComponent<StoryNPC>();
            mNpc.Configure(StoryNPCRole.Murad_Door, "Murad",
                new[]
                {
                    new StoryNPC.Line { speaker = "Murad", text = "Qardas, Otaq 7-nin qapisi acilmir, iceride diktofonum qalib." },
                    new StoryNPC.Line { speaker = "Sen",   text = "Qebulcuda ehtiyat acar olar da." },
                    new StoryNPC.Line { speaker = "Murad", text = "Qebulcu hec ne vermir! Bir de alisqanim arxadakı zibil qutusunun yaninda dusub. Fenerle baxib getire bilersen?" }
                },
                new[]
                {
                    new StoryNPC.Line { speaker = "Murad", text = "Alisqani tapdin! Sag ol... Otaq 7-nin acarini surucu oz Gullwing masininin elcek qutusuna qoymusdu." }
                });
        }

        private static GameObject CreateNPCObject(string name, GameObject prefab, Vector3 pos, Quaternion rot, Color tint)
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);

            GameObject go;
            if (prefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = name;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = name;
                go.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
            }

            go.transform.position = pos;
            go.transform.rotation = rot;

            // Remove any unwanted rigidbody/collider that might interfere
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);

            var r = go.GetComponentInChildren<Renderer>();
            if (r != null && r.sharedMaterial != null)
            {
                var mat = new Material(r.sharedMaterial);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
                r.sharedMaterial = mat;
            }
            return go;
        }

        private static GameObject BuildPropInteractable(string name, Vector3 pos, Vector3 scale, Color color, StoryInteractableType type, string prompt, float range)
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var si = go.AddComponent<StoryInteractable>();
            si.Configure(type, prompt, range);
            return go;
        }

        private static void BuildDumpsterAndLighter()
        {
            var oldD = GameObject.Find("Dumpster_Story");
            if (oldD != null) Object.DestroyImmediate(oldD);

            var dumpster = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dumpster.name = "Dumpster_Story";
            dumpster.transform.position = new Vector3(10.50f, 0.72f, -13.50f);
            dumpster.transform.localScale = new Vector3(1.8f, 1.25f, 1.1f);
            var dMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            dMat.SetColor("_BaseColor", new Color(0.12f, 0.18f, 0.14f));
            dMat.SetFloat("_Smoothness", 0.25f);
            dumpster.GetComponent<MeshRenderer>().sharedMaterial = dMat;

            var lighter = BuildPropInteractable("Lighter_Pickup", new Vector3(11.45f, 0.22f, -13.80f),
                new Vector3(0.10f, 0.05f, 0.06f), new Color(0.95f, 0.65f, 0.15f),
                StoryInteractableType.LighterPickup, "Muradin alisqanini gotur", 2.8f);
            var lMat = lighter.GetComponent<MeshRenderer>().sharedMaterial;
            lMat.EnableKeyword("_EMISSION");
            lMat.SetColor("_EmissionColor", new Color(1.0f, 0.55f, 0.15f) * 1.6f);
        }

        private static (Transform camSpot, Transform lookTarget) BuildRoom7()
        {
            var old = GameObject.Find("Room7_StoryGroup");
            if (old != null) Object.DestroyImmediate(old);

            var group = new GameObject("Room7_StoryGroup");
            group.transform.position = new Vector3(6.40f, 0.25f, -3.78f);

            var pivot = new GameObject("Room7_Door_Pivot");
            pivot.transform.SetParent(group.transform, false);

            var doorMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorMesh.name = "DoorPanel";
            doorMesh.transform.SetParent(pivot.transform, false);
            doorMesh.transform.localPosition = new Vector3(0.45f, 1.05f, 0f);
            doorMesh.transform.localScale = new Vector3(0.95f, 2.10f, 0.08f);
            var doorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            doorMat.SetColor("_BaseColor", new Color(0.22f, 0.14f, 0.10f));
            doorMesh.GetComponent<MeshRenderer>().sharedMaterial = doorMat;

            var lightGo = new GameObject("Room7_WarmLight");
            lightGo.transform.SetParent(group.transform, false);
            lightGo.transform.localPosition = new Vector3(0.45f, 2.0f, -1.5f);
            var r7Light = lightGo.AddComponent<Light>();
            r7Light.type = LightType.Point;
            r7Light.color = new Color(1.0f, 0.68f, 0.35f);
            r7Light.intensity = 5.5f;
            r7Light.range = 8.0f;
            r7Light.enabled = false;

            var dictaphone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dictaphone.name = "Room7_Dictaphone";
            dictaphone.transform.SetParent(group.transform, false);
            dictaphone.transform.localPosition = new Vector3(0.45f, 0.90f, -1.8f);
            dictaphone.transform.localScale = new Vector3(0.18f, 0.06f, 0.28f);
            var dicMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            dicMat.SetColor("_BaseColor", new Color(0.15f, 0.15f, 0.16f));
            dicMat.EnableKeyword("_EMISSION");
            dicMat.SetColor("_EmissionColor", new Color(1.0f, 0.2f, 0.1f) * 1.5f);
            dictaphone.GetComponent<MeshRenderer>().sharedMaterial = dicMat;

            var camSpot = new GameObject("Room7_CameraSpot").transform;
            camSpot.SetParent(group.transform, false);
            camSpot.localPosition = new Vector3(0.35f, 1.45f, 1.45f);

            var si = pivot.AddComponent<StoryInteractable>();
            si.Configure(StoryInteractableType.Room7Door, "Otaq 7-ni ac", 2.8f, r7Light, pivot.transform);

            return (camSpot, dictaphone.transform);
        }
    }
}
