using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// WheelCollider based arcade-ish vehicle controller for every Car Studio vehicle.
    /// Drive it by setting throttle / steer / brake / handbrake (PlayerVehicleInput, SimpleWaypointDriver or your own script).
    /// Two-wheelers get a balance assist that keeps the rigidbody upright while the visuals lean into turns.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [AddComponentMenu("Car Studio/Vehicle Controller")]
    public class VehicleController : MonoBehaviour
    {
        [Header("Controls (-1..1)")]
        [Range(-1f, 1f)] public float throttle;
        [Range(-1f, 1f)] public float steer;
        [Range(0f, 1f)] public float brake;
        public bool handbrake;

        [Header("Engine & brakes")]
        [Tooltip("Total motor torque (Nm) split over the driven wheels")]
        public float motorTorque = 1500f;
        [Tooltip("Brake torque per wheel (Nm)")]
        public float brakeTorque = 2500f;
        public float handbrakeTorque = 5000f;
        public float maxSpeedKmh = 160f;
        public float reverseSpeedKmh = 25f;
        [Tooltip("Small brake torque when coasting so parked vehicles do not roll away")]
        public float rollingResistance = 30f;

        [Header("Steering")]
        public float maxSteerAngle = 33f;
        [Tooltip("Steering multiplier at top speed")]
        [Range(0.1f, 1f)] public float highSpeedSteer = 0.35f;
        [Tooltip("How fast the steering reaches the target (full lock per second)")]
        public float steerSpeed = 3f;

        [Header("Tracks (skid steering)")]
        [Tooltip("Tank style steering: left/right wheels get different torque instead of steering angles")]
        public bool skidSteer;
        [Tooltip("Max turn rate in degrees per second for skid steering")]
        public float skidTurnRate = 35f;
        public float skidTurnAssist = 3f;

        [Header("Stability")]
        public Vector3 centerOfMass = new Vector3(0f, 0.4f, 0f);
        public float downforce = 1f;
        public float antiRollStiffness = 6000f;
        public bool balanceAssist;
        public float balanceStrength = 80f;
        public float balanceDamping = 12f;
        public float maxLean = 0f;
        [Tooltip("Auto reset when upside down for this many seconds (0 = off)")]
        public float autoResetTime = 3f;

        [Header("Visuals")]
        [Tooltip("Pedal crank turns per wheel turn (bicycles)")]
        public float crankRatio = 0.45f;

        public float SpeedKmh => rb ? rb.linearVelocity.magnitude * 3.6f : 0f;
        public float ForwardSpeed => rb ? Vector3.Dot(rb.linearVelocity, transform.forward) : 0f;
        public float CurrentSteerAngle { get; private set; }
        public bool IsBraking { get; private set; }
        public bool IsReversing { get; private set; }
        public float Lean => lean;

        Rigidbody rb;
        GeneratedVehicle gv;
        float steerState, lean, crankAngle, upsideDownTimer;
        float[] wheelSpin;
        readonly List<KeyValuePair<WheelCollider, WheelCollider>> axlePairs = new List<KeyValuePair<WheelCollider, WheelCollider>>();

        /// <summary>Sets tuning values from the procedural build data (called by VehicleFactory).</summary>
        public void Configure(VehicleBuildResult res, VehicleDefinition d)
        {
            float avgR = 0f; int driven = 0; float zSum = 0f;
            foreach (var w in res.wheels) { zSum += w.position.z; if (w.drive) { avgR += w.radius; driven++; } }
            avgR = driven > 0 ? avgR / driven : 0.3f;
            motorTorque = res.mass * res.acceleration * avgR * 1.25f;
            brakeTorque = res.mass * 9.81f * avgR * 1.1f / Mathf.Max(1, res.wheels.Count) * 2f;
            handbrakeTorque = brakeTorque * 2f;
            maxSpeedKmh = res.maxSpeedKmh;
            reverseSpeedKmh = d.IsTwoWheeler || d.IsPedal ? 6f : 25f;
            maxSteerAngle = res.maxSteerAngle;
            centerOfMass = new Vector3(0f, res.centerOfMassHeight, res.wheels.Count > 0 ? zSum / res.wheels.Count : 0f);
            balanceAssist = res.balanceAssist;
            maxLean = res.maxLean;
            downforce = d.type == VehicleType.SportsCar || d.type == VehicleType.Kart ? 3f : 1f;
            antiRollStiffness = d.IsTwoWheeler ? 0f : res.mass * 5f;
            skidSteer = res.skidSteer;
            if (skidSteer) { maxSteerAngle = 0f; reverseSpeedKmh = 15f; antiRollStiffness = res.mass * 2f; }
            rollingResistance = res.mass * 0.03f;
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            gv = GetComponent<GeneratedVehicle>();
            rb.centerOfMass = centerOfMass;
            BuildAxlePairs();
            if (gv != null && gv.wheels.Length > 0 && gv.wheels[0].collider != null)
                gv.wheels[0].collider.ConfigureVehicleSubsteps(5f, 12, 15);
        }

        void BuildAxlePairs()
        {
            axlePairs.Clear();
            if (gv == null) return;
            var ws = gv.wheels;
            for (int i = 0; i < ws.Length; i++)
                for (int j = i + 1; j < ws.Length; j++)
                {
                    var a = ws[i].collider; var b = ws[j].collider;
                    if (a == null || b == null) continue;
                    Vector3 la = transform.InverseTransformPoint(a.transform.position), lb = transform.InverseTransformPoint(b.transform.position);
                    if (Mathf.Abs(la.z - lb.z) < 0.05f && la.x * lb.x < 0f)
                        axlePairs.Add(la.x < 0 ? new KeyValuePair<WheelCollider, WheelCollider>(a, b) : new KeyValuePair<WheelCollider, WheelCollider>(b, a));
                }
        }

        void FixedUpdate()
        {
            if (gv == null) return;
            float dt = Time.fixedDeltaTime;
            float fwd = ForwardSpeed;
            float maxMs = maxSpeedKmh / 3.6f;

            // ---- steering
            steerState = Mathf.MoveTowards(steerState, Mathf.Clamp(steer, -1f, 1f), steerSpeed * dt);
            float speedK = Mathf.InverseLerp(0f, maxMs * 0.7f, Mathf.Abs(fwd));
            CurrentSteerAngle = steerState * maxSteerAngle * Mathf.Lerp(1f, highSpeedSteer, speedK);

            // ---- throttle / brake / reverse
            float drive = 0f, brk = Mathf.Clamp01(brake);
            if (throttle > 0.01f) { if (fwd < -0.5f) brk = Mathf.Max(brk, throttle); else drive = throttle; }
            else if (throttle < -0.01f) { if (fwd > 0.5f) brk = Mathf.Max(brk, -throttle); else drive = throttle; }
            IsReversing = drive < 0f;
            IsBraking = brk > 0.05f || handbrake;
            float limit = drive >= 0f ? maxMs : reverseSpeedKmh / 3.6f;
            if (Mathf.Abs(fwd) > limit && Mathf.Sign(fwd) == Mathf.Sign(drive)) drive = 0f;
            else if (Mathf.Abs(fwd) > limit * 0.9f) drive *= 0.5f;

            int driven = 0;
            foreach (var w in gv.wheels) if (w.drive && w.collider) driven++;
            float turn = skidSteer ? steerState : 0f;
            foreach (var w in gv.wheels)
            {
                var wc = w.collider;
                if (wc == null) continue;
                wc.steerAngle = w.steer ? CurrentSteerAngle : 0f;
                float cmd = drive;
                if (skidSteer)
                {
                    // turning right: left track pushes forward, right track backward (pivot) or slower (moving)
                    float side = w.left ? 1f : -1f;
                    cmd = Mathf.Clamp(drive + turn * side * (Mathf.Abs(drive) > 0.05f ? 0.5f : 1f), -1f, 1f);
                }
                wc.motorTorque = w.drive && driven > 0 ? cmd * motorTorque / driven : 0f;
                float bt = brk * brakeTorque;
                if (handbrake && !w.steer) bt += handbrakeTorque;
                if (Mathf.Abs(cmd) < 0.01f && bt < 1f) bt = rollingResistance;
                wc.brakeTorque = bt;
            }
            if (skidSteer)
            {
                // yaw assist so heavy tracked vehicles turn reliably with WheelColliders
                float targetYaw = turn * skidTurnRate * Mathf.Deg2Rad;
                float curYaw = Vector3.Dot(rb.angularVelocity, transform.up);
                bool grounded = false;
                foreach (var w in gv.wheels) if (w.collider != null && w.collider.isGrounded) { grounded = true; break; }
                if (grounded) rb.AddTorque(transform.up * (targetYaw - curYaw) * skidTurnAssist, ForceMode.Acceleration);
            }

            // ---- anti-roll bars
            if (antiRollStiffness > 0f)
            {
                foreach (var p in axlePairs)
                {
                    float tl = Travel(p.Key), tr = Travel(p.Value);
                    float force = (tl - tr) * antiRollStiffness;
                    if (p.Key.isGrounded) rb.AddForceAtPosition(p.Key.transform.up * -force, p.Key.transform.position);
                    if (p.Value.isGrounded) rb.AddForceAtPosition(p.Value.transform.up * force, p.Value.transform.position);
                }
            }

            // ---- downforce
            rb.AddForce(-transform.up * downforce * rb.linearVelocity.sqrMagnitude * rb.mass * 0.0015f);

            // ---- balance assist (two-wheelers): keep the physics body upright
            if (balanceAssist)
            {
                Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
                float rollErr = Vector3.Dot(axis, transform.forward);
                float rollVel = Vector3.Dot(rb.angularVelocity, transform.forward);
                rb.AddTorque(transform.forward * (rollErr * balanceStrength - rollVel * balanceDamping), ForceMode.Acceleration);
            }

            // ---- auto reset when flipped
            if (autoResetTime > 0f)
            {
                if (Vector3.Dot(transform.up, Vector3.up) < 0.2f && rb.linearVelocity.magnitude < 2f) upsideDownTimer += dt;
                else upsideDownTimer = 0f;
                if (upsideDownTimer > autoResetTime) ResetUpright();
            }
        }

        static float Travel(WheelCollider wc)
        {
            if (wc.GetGroundHit(out WheelHit hit))
                return (-wc.transform.InverseTransformPoint(hit.point).y - wc.radius) / Mathf.Max(0.001f, wc.suspensionDistance);
            return 1f;
        }

        void LateUpdate()
        {
            if (gv == null) return;
            float dt = Time.deltaTime;

            // visual lean for two-wheelers (into the turn, scaled with speed)
            float targetLean = 0f;
            if (maxLean > 0f) targetLean = -steerState * maxLean * Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 8f);
            lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-5f * dt));
            Quaternion leanRot = Quaternion.AngleAxis(lean, transform.forward);
            if (gv.visualRoot != null) gv.visualRoot.localRotation = Quaternion.AngleAxis(lean, Vector3.forward);

            float driveRpm = 0f;
            if (wheelSpin == null || wheelSpin.Length != gv.wheels.Length) wheelSpin = new float[gv.wheels.Length];
            // rotation around the (raked) steering axis, so wheels line up with forks on bikes / trikes
            bool forkSteering = gv.steerPivot != null && (gv.definition.IsTwoWheeler || gv.definition.IsThreeWheeler);
            Quaternion steerAxisRot = gv.steerBaseRotation * Quaternion.AngleAxis(CurrentSteerAngle, Vector3.up) * Quaternion.Inverse(gv.steerBaseRotation);
            for (int i = 0; i < gv.wheels.Length; i++)
            {
                var w = gv.wheels[i];
                if (w.collider == null || w.visual == null) continue;
                w.collider.GetWorldPose(out Vector3 pos, out Quaternion rot);
                if (w.steer && forkSteering)
                {
                    wheelSpin[i] = Mathf.Repeat(wheelSpin[i] + w.collider.rpm * 6f * dt, 360f);
                    rot = transform.rotation * steerAxisRot * Quaternion.Euler(wheelSpin[i], 0f, 0f);
                }
                if (lean != 0f)
                {
                    pos = transform.position + leanRot * (pos - transform.position);
                    rot = leanRot * rot;
                }
                w.visual.SetPositionAndRotation(pos, rot);
                if (w.drive) driveRpm = w.collider.rpm;
            }

            if (gv.steerPivot != null)
                gv.steerPivot.localRotation = gv.steerBaseRotation * Quaternion.AngleAxis(CurrentSteerAngle, Vector3.up);
            if (gv.crank != null)
            {
                if (throttle > 0.05f) crankAngle += driveRpm * 6f * crankRatio * dt;
                gv.crank.localRotation = Quaternion.Euler(crankAngle, 0f, 0f);
            }
        }

        /// <summary>Puts the vehicle back on its wheels at the current position.</summary>
        public void ResetUpright()
        {
            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            rb.position = rb.position + Vector3.up * 1.0f;
            rb.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            upsideDownTimer = 0f;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.TransformPoint(centerOfMass), 0.1f);
        }
    }
}
