using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    public class WheelSpec
    {
        public Vector3 position;     // wheel center in vehicle space
        public float radius = 0.33f;
        public float width = 0.2f;
        public float rimFactor = 0.65f;
        public RimStyle style = RimStyle.Spokes;
        public int spokes = 5;
        public bool steer, drive;
        public bool left;            // outer face points -X
        public bool knobby;
        public float hubWidth = 0f;  // bike hubs are wider than the tire
        public float colliderRadius; // >0: physics radius differs from the visual (tank road wheels inside tracks)
    }

    /// <summary>Everything a type builder produces; VehicleFactory turns it into GameObjects.</summary>
    public class VehicleBuildResult
    {
        public readonly MeshBuilder body = new MeshBuilder();
        public readonly MeshBuilder steer = new MeshBuilder();
        public readonly MeshBuilder crank = new MeshBuilder();
        public readonly MeshBuilder turret = new MeshBuilder();
        public readonly MeshBuilder barrel = new MeshBuilder();

        public Vector3 turretPivot, barrelPivot, muzzle;
        public bool skidSteer;
        public bool LowPoly { get; private set; }

        public void SetLowPoly(bool on)
        {
            LowPoly = on;
            body.lowPoly = steer.lowPoly = crank.lowPoly = turret.lowPoly = barrel.lowPoly = on;
        }

        public void SetTurretPivot(Vector3 pivot) { turretPivot = pivot; turret.matrix = Matrix4x4.Translate(-pivot); }
        public void SetBarrelPivot(Vector3 pivot) { barrelPivot = pivot; barrel.matrix = Matrix4x4.Translate(-pivot); }

        public Vector3 steerPivot;
        public Quaternion steerRotation = Quaternion.identity; // local up = steering axis
        public Vector3 crankPivot;

        public readonly List<WheelSpec> wheels = new List<WheelSpec>();
        public readonly List<Bounds> colliders = new List<Bounds>();
        public readonly List<Vector3> headlights = new List<Vector3>();

        public float mass = 1200f;
        public float maxSteerAngle = 32f;
        public float maxSpeedKmh = 160f;
        public float acceleration = 4f;     // m/s^2 at full throttle (approx)
        public float centerOfMassHeight = 0.45f;
        public bool balanceAssist;          // two-wheelers
        public float maxLean = 0f;          // visual lean (deg)

        /// <summary>Start writing steering parts given in vehicle space; they are stored relative to the pivot.</summary>
        public void SetSteerPivot(Vector3 pivot, Vector3 axisUp, Vector3 forwardHint)
        {
            steerPivot = pivot;
            steerRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(forwardHint, axisUp).normalized, axisUp.normalized);
            steer.matrix = Matrix4x4.TRS(pivot, steerRotation, Vector3.one).inverse;
        }

        public void SetCrankPivot(Vector3 pivot)
        {
            crankPivot = pivot;
            crank.matrix = Matrix4x4.Translate(-pivot);
        }

        public void AddCollider(Vector3 center, Vector3 size) { colliders.Add(new Bounds(center, size)); }
    }
}
