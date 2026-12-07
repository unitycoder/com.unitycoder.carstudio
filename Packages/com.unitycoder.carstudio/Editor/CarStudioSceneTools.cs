using UnityEditor;
using UnityEngine;

namespace UnityCoder.CarStudio.EditorTools
{
    /// <summary>Menu items and scene helpers: test track, random vehicles, player handling.</summary>
    public static class CarStudioSceneTools
    {
        public const string WaypointsName = "Car Studio Waypoints";

        [MenuItem("Tools/Car Studio/Create Random Vehicle", priority = 20)]
        public static void CreateRandomVehicle()
        {
            var d = VehicleRandomizer.Create(Random.Range(0, int.MaxValue));
            var go = VehicleFactory.Create(d, VehicleBuildOptions.Full);
            go.transform.position = GroundPointInView();
            Undo.RegisterCreatedObjectUndo(go, "Create random vehicle");
            DisableOtherPlayers(go);
            Selection.activeGameObject = go;
        }

        [MenuItem("Tools/Car Studio/Spawn Random Fleet (5x3)", priority = 21)]
        public static void SpawnFleetMenu()
        {
            CarStudioWindow.SpawnFleet(5, 3, null, FindWaypoints() != null, VehicleBuildOptions.Full);
        }

        [MenuItem("Tools/Car Studio/Create Test Track", priority = 40)]
        public static void CreateTestTrack()
        {
            var root = new GameObject("Car Studio Test Track");
            Undo.RegisterCreatedObjectUndo(root, "Create test track");

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(40f, 1f, 40f);
            ground.GetComponent<Renderer>().sharedMaterial = VehicleMaterials.Make("CarStudio_Grass", new Color(0.32f, 0.42f, 0.27f), 0f, 0.15f);

            // asphalt ring road (visual only, the ground plane is the collider)
            float rIn = 30f, rOut = 40f;
            var mb = new MeshBuilder();
            var prof = MeshBuilder.RoundRectProfile(-0.01f, 0.012f, rIn, rOut, 0.004f, 1);
            mb.Lathe(prof, true, Vector3.zero, Quaternion.Euler(0f, 0f, 90f), MatSlot.Paint, 96);
            var roadMesh = mb.ToMesh("CarStudio_Road", out _);
            var road = new GameObject("Road");
            road.transform.SetParent(root.transform, false);
            road.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            road.AddComponent<MeshRenderer>().sharedMaterial = VehicleMaterials.Make("CarStudio_Asphalt", new Color(0.12f, 0.12f, 0.13f), 0f, 0.3f);

            // ramps & obstacles
            var rampMat = VehicleMaterials.Make("CarStudio_Ramp", new Color(0.75f, 0.6f, 0.2f), 0f, 0.4f);
            Ramp(root.transform, new Vector3(0f, 0f, 12f), 0f, 8f, 4f, 12f, rampMat);
            Ramp(root.transform, new Vector3(-14f, 0f, -6f), 90f, 6f, 6f, 9f, rampMat);
            Ramp(root.transform, new Vector3(14f, 0f, -10f), 200f, 5f, 3f, 18f, rampMat);
            var boxMat = VehicleMaterials.Make("CarStudio_Crate", new Color(0.55f, 0.35f, 0.18f), 0f, 0.2f);
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3 - x; y++)
                {
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = "Crate";
                    box.transform.SetParent(root.transform, false);
                    box.transform.localPosition = new Vector3(-6f + x * 1.05f + y * 0.52f, 0.5f + y * 1.0f, 22f);
                    box.GetComponent<Renderer>().sharedMaterial = boxMat;
                    box.AddComponent<Rigidbody>().mass = 25f;
                }

            // waypoint loop for the AI driver
            var wps = new GameObject(WaypointsName).transform;
            wps.SetParent(root.transform, false);
            int n = 16;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var wp = new GameObject("WP" + i.ToString("00")).transform;
                wp.SetParent(wps, false);
                wp.localPosition = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * ((rIn + rOut) * 0.5f) + Vector3.up * 0.5f;
            }

            // light + camera
            if (Object.FindFirstObjectByType<Light>() == null)
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.2f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
                Undo.RegisterCreatedObjectUndo(sun.gameObject, "Create sun");
            }
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                Undo.RegisterCreatedObjectUndo(camGo, "Create camera");
            }
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 800f);
            if (cam.GetComponent<VehicleCamera>() == null) Undo.AddComponent<VehicleCamera>(cam.gameObject);
            if (cam.GetComponent<VehicleHUD>() == null) Undo.AddComponent<VehicleHUD>(cam.gameObject);

            if (Object.FindFirstObjectByType<VehicleController>() == null)
            {
                var d = VehicleRandomizer.Create(Random.Range(0, int.MaxValue), VehicleType.Hatchback);
                var car = VehicleFactory.Create(d, VehicleBuildOptions.Full);
                car.transform.position = new Vector3(0f, 0.05f, -8f);
                Undo.RegisterCreatedObjectUndo(car, "Create vehicle");
            }
            Selection.activeGameObject = root;
        }

        static void Ramp(Transform parent, Vector3 pos, float yaw, float width, float length, float angle, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ramp";
            go.transform.SetParent(parent, false);
            float h = Mathf.Sin(angle * Mathf.Deg2Rad) * length;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-angle, 0f, 0f);
            go.transform.localPosition = pos + Vector3.up * (h * 0.5f - 0.15f);
            go.transform.localScale = new Vector3(width, 0.3f, length);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        public static Vector3 GroundPointInView()
        {
            var sv = SceneView.lastActiveSceneView;
            Vector3 p = sv != null ? sv.pivot : Vector3.zero;
            if (Physics.Raycast(p + Vector3.up * 100f, Vector3.down, out RaycastHit hit, 300f)) return hit.point;
            return new Vector3(p.x, 0f, p.z);
        }

        public static bool HasActivePlayer()
        {
            foreach (var p in Object.FindObjectsByType<PlayerVehicleInput>(FindObjectsSortMode.None)) if (p.inputEnabled) return true;
            return false;
        }

        public static void DisableOtherPlayers(GameObject keep)
        {
            foreach (var p in Object.FindObjectsByType<PlayerVehicleInput>(FindObjectsSortMode.None))
            {
                if (p.gameObject == keep || !p.inputEnabled) continue;
                Undo.RecordObject(p, "Disable player input");
                p.inputEnabled = false;
            }
        }

        public static Transform FindWaypoints()
        {
            var go = GameObject.Find(WaypointsName);
            return go != null ? go.transform : null;
        }
    }
}
