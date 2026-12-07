using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// Very small AI driver: follows waypoints (children of a parent transform or an explicit list) in a loop.
    /// Slows down for sharp corners and reverses briefly when stuck.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    [AddComponentMenu("Car Studio/Simple Waypoint Driver")]
    public class SimpleWaypointDriver : MonoBehaviour
    {
        public Transform waypointParent;
        public Transform[] waypoints;
        public float reachDistance = 4f;
        [Range(0.1f, 1f)] public float cruiseThrottle = 0.7f;
        public float cornerSlowdown = 0.6f;
        public bool loop = true;

        VehicleController vc;
        PlayerVehicleInput input;
        int index;
        float stuckTimer, reverseTimer;

        void Awake()
        {
            vc = GetComponent<VehicleController>();
            if ((waypoints == null || waypoints.Length == 0) && waypointParent != null)
            {
                waypoints = new Transform[waypointParent.childCount];
                for (int i = 0; i < waypoints.Length; i++) waypoints[i] = waypointParent.GetChild(i);
            }
            input = GetComponent<PlayerVehicleInput>();
            if (input != null) input.inputEnabled = false;
        }

        void OnEnable() { if (vc != null) vc.handbrake = false; }

        void Update()
        {
            if (waypoints == null || waypoints.Length == 0) return;
            if (input != null && input.inputEnabled) return; // player took over

            Vector3 target = waypoints[index].position;
            Vector3 local = transform.InverseTransformPoint(target);
            if (new Vector2(local.x, local.z).magnitude < reachDistance)
            {
                index++;
                if (index >= waypoints.Length) { if (loop) index = 0; else { vc.throttle = 0f; vc.brake = 1f; enabled = false; return; } }
                return;
            }

            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float steer = Mathf.Clamp(angle / Mathf.Max(5f, vc.maxSteerAngle), -1f, 1f);
            float throttle = cruiseThrottle * (1f - cornerSlowdown * Mathf.Clamp01(Mathf.Abs(angle) / 90f));

            // simple unstuck logic
            if (reverseTimer > 0f)
            {
                reverseTimer -= Time.deltaTime;
                vc.throttle = -0.6f; vc.steer = -steer; vc.handbrake = false;
                return;
            }
            if (vc.SpeedKmh < 2f && throttle > 0.2f) stuckTimer += Time.deltaTime; else stuckTimer = 0f;
            if (stuckTimer > 2.5f) { reverseTimer = 1.5f; stuckTimer = 0f; }

            vc.steer = steer;
            vc.throttle = throttle;
            vc.handbrake = false;
            vc.brake = 0f;
        }

        void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Length < 2) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                var n = waypoints[(i + 1) % waypoints.Length];
                if (n != null && (loop || i < waypoints.Length - 1)) Gizmos.DrawLine(waypoints[i].position, n.position);
                Gizmos.DrawWireSphere(waypoints[i].position, 0.5f);
            }
        }
    }
}
