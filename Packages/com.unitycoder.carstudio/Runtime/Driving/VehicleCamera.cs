using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// Smooth chase camera that frames any vehicle size automatically.
    /// Tab / RB = drive the next vehicle in the scene, C / LB = cycle camera mode.
    /// </summary>
    [AddComponentMenu("Car Studio/Vehicle Camera")]
    public class VehicleCamera : MonoBehaviour
    {
        public enum Mode { Chase, Far, Hood, Side }

        public Transform target;
        public Mode mode = Mode.Chase;
        [Tooltip("Distance / height are multiplied by the vehicle size")]
        public float distance = 2.2f;
        public float height = 0.8f;
        public float positionSharpness = 6f;
        public float rotationSharpness = 8f;
        public bool allowVehicleSwitching = true;

        float size = 4f;
        Vector3 smoothForward = Vector3.forward;

        void Start()
        {
            if (target == null)
            {
                foreach (var p in FindObjectsByType<PlayerVehicleInput>(FindObjectsSortMode.None))
                    if (p.inputEnabled) { SetTarget(p.transform); break; }
            }
            if (target == null)
            {
                var vc = FindFirstObjectByType<VehicleController>();
                if (vc != null) SetTarget(vc.transform);
            }
        }

        public void SetTarget(Transform t)
        {
            target = t;
            if (t == null) return;
            var b = new Bounds(t.position, Vector3.zero);
            foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            size = Mathf.Max(1.2f, Mathf.Max(b.size.z, b.size.y * 1.5f));
            smoothForward = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            SnapToTarget();
        }

        void SnapToTarget()
        {
            if (target == null) return;
            ComputePose(out var pos, out var look);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
        }

        void LateUpdate()
        {
            if (allowVehicleSwitching && CarStudioInput.NextVehiclePressed) NextVehicle();
            if (CarStudioInput.CameraPressed) { mode = (Mode)(((int)mode + 1) % 4); SnapToTarget(); }
            if (target == null) return;

            float dt = Time.deltaTime;
            Vector3 f = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (f.sqrMagnitude > 0.001f) smoothForward = Vector3.Slerp(smoothForward, f.normalized, 1f - Mathf.Exp(-rotationSharpness * 0.5f * dt));

            ComputePose(out var pos, out var look);
            if (mode == Mode.Hood) { transform.position = pos; transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up); return; }
            transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-positionSharpness * dt));
            var rot = Quaternion.LookRotation(look - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-rotationSharpness * dt));
        }

        void ComputePose(out Vector3 pos, out Vector3 look)
        {
            Vector3 tp = target.position;
            Vector3 fwd = smoothForward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            switch (mode)
            {
                case Mode.Far:
                    pos = tp - fwd * size * distance * 1.8f + Vector3.up * size * height * 1.6f;
                    look = tp + Vector3.up * size * 0.15f;
                    break;
                case Mode.Hood:
                    pos = target.TransformPoint(new Vector3(0f, size * 0.32f, size * 0.15f));
                    look = pos + target.forward * 10f;
                    break;
                case Mode.Side:
                    pos = tp + right * size * 1.6f + Vector3.up * size * 0.3f;
                    look = tp + Vector3.up * size * 0.15f;
                    break;
                default:
                    pos = tp - fwd * size * distance + Vector3.up * size * height;
                    look = tp + Vector3.up * size * 0.2f;
                    break;
            }
        }

        /// <summary>Moves player control (and the camera) to the next VehicleController in the scene.</summary>
        public void NextVehicle()
        {
            var all = FindObjectsByType<VehicleController>(FindObjectsSortMode.None);
            if (all.Length == 0) return;
            System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
            int idx = -1;
            for (int i = 0; i < all.Length; i++) if (target != null && all[i].transform == target) idx = i;
            var next = all[(idx + 1) % all.Length];
            foreach (var p in FindObjectsByType<PlayerVehicleInput>(FindObjectsSortMode.None)) p.inputEnabled = false;
            var input = next.GetComponent<PlayerVehicleInput>();
            if (input == null) input = next.gameObject.AddComponent<PlayerVehicleInput>();
            input.inputEnabled = true;
            var ai = next.GetComponent<SimpleWaypointDriver>();
            if (ai != null) ai.enabled = false;
            SetTarget(next.transform);
        }
    }
}
