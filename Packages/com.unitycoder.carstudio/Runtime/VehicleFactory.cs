using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    public struct VehicleBuildOptions
    {
        public bool physics;      // Rigidbody, colliders, WheelColliders
        public bool controller;   // VehicleController (+ lights)
        public bool playerInput;  // keyboard / gamepad driving
        public bool headlights;   // spot Light components (toggled by VehicleLights)
        public bool audio;        // procedural engine / tire / horn audio (VehicleAudio)

        public static VehicleBuildOptions Full => new VehicleBuildOptions { physics = true, controller = true, playerInput = true, headlights = true, audio = true };
        public static VehicleBuildOptions VisualOnly => new VehicleBuildOptions();
    }

    /// <summary>Creates a ready-to-use vehicle GameObject hierarchy from a definition (works in editor and at runtime).</summary>
    public static class VehicleFactory
    {
        public static GameObject Create(VehicleDefinition def, VehicleBuildOptions opt)
        {
            var d = def.Clone();
            var res = VehicleBuilder.Build(d);
            var mats = VehicleMaterials.Create(d);
            var meshes = new List<Mesh>();

            var root = new GameObject(string.IsNullOrEmpty(d.vehicleName) ? d.type.ToString() : d.vehicleName);
            var gv = root.AddComponent<GeneratedVehicle>();
            gv.definition = d;
            gv.materials = mats;

            var visual = Child("Visual", root.transform, Vector3.zero, Quaternion.identity);
            gv.visualRoot = visual;
            MeshObject("Body", res.body, visual, Vector3.zero, Quaternion.identity, mats, meshes, d.vehicleName);

            if (!res.steer.IsEmpty)
            {
                var pivot = Child("SteerPivot", visual, res.steerPivot, res.steerRotation);
                MeshObject("Steering", res.steer, pivot, Vector3.zero, Quaternion.identity, mats, meshes, d.vehicleName);
                gv.steerPivot = pivot;
                gv.steerBaseRotation = res.steerRotation;
            }
            if (!res.turret.IsEmpty)
            {
                var turret = Child("Turret", visual, res.turretPivot, Quaternion.identity);
                MeshObject("TurretMesh", res.turret, turret, Vector3.zero, Quaternion.identity, mats, meshes, d.vehicleName);
                gv.turret = turret;
                if (!res.barrel.IsEmpty)
                {
                    var barrel = Child("Barrel", turret, res.barrelPivot - res.turretPivot, Quaternion.identity);
                    MeshObject("BarrelMesh", res.barrel, barrel, Vector3.zero, Quaternion.identity, mats, meshes, d.vehicleName);
                    gv.barrel = barrel;
                    gv.muzzle = Child("Muzzle", barrel, res.muzzle - res.barrelPivot, Quaternion.identity);
                }
            }
            if (!res.crank.IsEmpty)
            {
                var crank = Child("Crank", visual, res.crankPivot, Quaternion.identity);
                MeshObject("CrankMesh", res.crank, crank, Vector3.zero, Quaternion.identity, mats, meshes, d.vehicleName);
                gv.crank = crank;
            }

            // ---- wheels (meshes shared between identical wheels)
            var wheelsRoot = Child("Wheels", root.transform, Vector3.zero, Quaternion.identity);
            var wheelMeshCache = new Dictionary<string, KeyValuePair<Mesh, MatSlot[]>>();
            var refs = new List<GeneratedVehicle.WheelRef>();
            for (int i = 0; i < res.wheels.Count; i++)
            {
                var w = res.wheels[i];
                string side = Mathf.Abs(w.position.x) < 0.01f ? "C" : (w.left ? "L" : "R");
                string axle = w.steer ? "F" : "R";
                var wt = Child($"Wheel_{axle}{side}", wheelsRoot, w.position, Quaternion.identity);
                string key = $"{w.radius:F3}_{w.width:F3}_{w.style}_{w.spokes}_{w.rimFactor:F2}_{w.knobby}_{w.hubWidth:F2}";
                if (!wheelMeshCache.TryGetValue(key, out var entry))
                {
                    var mb = new MeshBuilder { lowPoly = d.lowPoly };
                    WheelMesh.Build(mb, w);
                    var mesh = mb.ToMesh(d.vehicleName + "_Wheel" + wheelMeshCache.Count, out var slots);
                    meshes.Add(mesh);
                    entry = new KeyValuePair<Mesh, MatSlot[]>(mesh, slots);
                    wheelMeshCache[key] = entry;
                }
                var meshT = Child("Mesh", wt, Vector3.zero, w.left ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
                Attach(meshT.gameObject, entry.Key, entry.Value, mats);
                refs.Add(new GeneratedVehicle.WheelRef { visual = wt, steer = w.steer, drive = w.drive, radius = w.radius, left = w.position.x < -0.01f });
            }

            // ---- headlights
            if (opt.headlights && res.headlights.Count > 0)
            {
                var lightsRoot = Child("Headlights", visual, Vector3.zero, Quaternion.identity);
                var lights = new List<Light>();
                var positions = res.headlights;
                if (positions.Count > 2) positions = positions.GetRange(0, 2);
                foreach (var p in positions)
                {
                    var lt = Child("Headlight", lightsRoot, p, Quaternion.Euler(6f, 0f, 0f));
                    var l = lt.gameObject.AddComponent<Light>();
                    l.type = LightType.Spot;
                    l.range = d.IsPedal ? 12f : 35f;
                    l.spotAngle = 60f;
                    l.innerSpotAngle = 30f;
                    l.intensity = d.IsPedal ? 2f : 6f;
                    l.color = new Color(1f, 0.95f, 0.85f);
                    l.shadows = LightShadows.None;
                    l.enabled = false;
                    lights.Add(l);
                }
                gv.headlights = lights.ToArray();
            }

            // ---- physics
            if (opt.physics)
            {
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = res.mass;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                rb.linearDamping = 0.02f;
                rb.angularDamping = d.IsTwoWheeler ? 1.5f : 0.3f;

                var colRoot = Child("Colliders", root.transform, Vector3.zero, Quaternion.identity);
                foreach (var b in res.colliders)
                {
                    var bc = colRoot.gameObject.AddComponent<BoxCollider>();
                    bc.center = b.center;
                    bc.size = b.size;
                }

                var wcRoot = Child("WheelColliders", root.transform, Vector3.zero, Quaternion.identity);
                float susp = SuspensionDistance(d);
                int n = Mathf.Max(1, res.wheels.Count);
                float sprung = res.mass / n;
                float freq = d.type == VehicleType.Kart ? 3f : d.IsPedal ? 2.2f : 1.6f;
                float k = sprung * Mathf.Pow(2f * Mathf.PI * freq, 2f);
                float c = 2f * 0.45f * Mathf.Sqrt(k * sprung);
                for (int i = 0; i < res.wheels.Count; i++)
                {
                    var w = res.wheels[i];
                    var t = Child("WC_" + refs[i].visual.name + "_" + i, wcRoot, w.position + Vector3.up * susp * 0.5f, Quaternion.identity);
                    var wc = t.gameObject.AddComponent<WheelCollider>();
                    wc.radius = w.colliderRadius > 0f ? w.colliderRadius : w.radius;
                    wc.mass = Mathf.Clamp(res.mass * 0.012f, 1f, 80f);
                    wc.suspensionDistance = susp;
                    wc.forceAppPointDistance = Mathf.Min(0.1f, w.radius * 0.3f);
                    var spring = wc.suspensionSpring;
                    spring.spring = k;
                    spring.damper = c;
                    spring.targetPosition = 0.5f;
                    wc.suspensionSpring = spring;
                    var ff = wc.forwardFriction;
                    ff.stiffness = 1.3f;
                    wc.forwardFriction = ff;
                    var sf = wc.sidewaysFriction;
                    sf.stiffness = d.IsTwoWheeler ? 2.2f : d.type == VehicleType.Kart ? 1.8f : res.skidSteer ? 0.8f : 1.4f;
                    wc.sidewaysFriction = sf;
                    refs[i].collider = wc;
                }
            }
            gv.wheels = refs.ToArray();
            gv.meshes = meshes.ToArray();

            if (opt.controller)
            {
                var vc = root.AddComponent<VehicleController>();
                vc.Configure(res, d);
                root.AddComponent<VehicleLights>();
                if (opt.playerInput) root.AddComponent<PlayerVehicleInput>();
                if (gv.turret != null) root.AddComponent<TankTurret>();
            }
            if (opt.audio)
            {
                root.AddComponent<AudioSource>();
                root.AddComponent<VehicleAudio>().ConfigureFor(d);
            }
            return root;
        }

        static float SuspensionDistance(VehicleDefinition d)
        {
            switch (d.type)
            {
                case VehicleType.Kart: return 0.02f;
                case VehicleType.Tank: return 0.12f;
                case VehicleType.Truck: return 0.22f;
                case VehicleType.Tractor: return 0.12f;
                case VehicleType.Bicycle: case VehicleType.Tricycle: return 0.04f;
                case VehicleType.Moped: case VehicleType.Motorcycle: return 0.08f;
                case VehicleType.Buggy: return 0.3f;
                case VehicleType.SportsCar: return 0.1f;
                case VehicleType.SUV: case VehicleType.Pickup: return d.offroadTires ? 0.28f : 0.22f;
                case VehicleType.BoxTruck: case VehicleType.Minibus: return 0.22f;
                default: return 0.16f;
            }
        }

        static Transform Child(string name, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            return go.transform;
        }

        static void MeshObject(string name, MeshBuilder mb, Transform parent, Vector3 pos, Quaternion rot, Material[] mats, List<Mesh> meshes, string prefix)
        {
            if (mb.IsEmpty) return;
            var t = Child(name, parent, pos, rot);
            var mesh = mb.ToMesh(prefix + "_" + name, out var slots);
            meshes.Add(mesh);
            Attach(t.gameObject, mesh, slots, mats);
        }

        static void Attach(GameObject go, Mesh mesh, MatSlot[] slots, Material[] mats)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var m = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++) m[i] = mats[(int)slots[i]];
            mr.sharedMaterials = m;
        }
    }
}
