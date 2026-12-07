using System;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// Lives on the root of every generated vehicle. Stores the definition it was built from
    /// (so it can be regenerated / edited in Car Studio) and references to the moving parts.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Car Studio/Generated Vehicle")]
    public class GeneratedVehicle : MonoBehaviour
    {
        [Serializable]
        public class WheelRef
        {
            public Transform visual;
            public WheelCollider collider;
            public bool steer;
            public bool drive;
            public bool left;
            public float radius;
        }

        public VehicleDefinition definition = new VehicleDefinition();

        [Header("Parts")]
        public Transform visualRoot;
        public Transform steerPivot;
        public Quaternion steerBaseRotation = Quaternion.identity;
        public Transform crank;
        public Transform turret;
        public Transform barrel;
        public Transform muzzle;
        public WheelRef[] wheels = new WheelRef[0];
        public Light[] headlights = new Light[0];

        [Header("Generated assets")]
        public Material[] materials = new Material[0];
        public Mesh[] meshes = new Mesh[0];

        public Material GetMaterial(MatSlot slot)
        {
            int i = (int)slot;
            return materials != null && i < materials.Length ? materials[i] : null;
        }

        /// <summary>Destroys the meshes and materials that were created for this vehicle (only use for non-asset instances).</summary>
        public void DestroyGeneratedAssets()
        {
            if (meshes != null) foreach (var m in meshes) if (m != null) DestroySafe(m);
            if (materials != null) foreach (var m in materials) if (m != null) DestroySafe(m);
        }

        static void DestroySafe(UnityEngine.Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}
