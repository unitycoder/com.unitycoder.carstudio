using System;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    public enum VehicleType
    {
        Sedan, Hatchback, Coupe, SportsCar, SUV, Pickup, Van, Minibus, BoxTruck,
        Buggy, Kart, TukTuk,
        Bicycle, Tricycle, Moped, Motorcycle,
        Tank, Truck, Tractor
    }

    public enum RimStyle { Solid, Spokes, Steelie, Deep, Wire }
    public enum DriveType { Rear, Front, All }

    /// <summary>
    /// Every parameter needed to (re)build one procedural vehicle. Serializable so it can live on
    /// the GeneratedVehicle component, be copied, saved and regenerated later.
    /// </summary>
    [Serializable]
    public class VehicleDefinition
    {
        public string vehicleName = "Vehicle";
        public VehicleType type = VehicleType.Sedan;
        [Tooltip("Type specific sub style (e.g. Motorcycle: Standard/Sport/Cruiser/Dirt)")]
        public int variant;
        public int seed;

        [Header("Dimensions (meters)")]
        public float length = 4.5f;
        public float width = 1.8f;
        public float height = 1.45f;
        public float wheelRadius = 0.33f;
        public float wheelWidth = 0.22f;
        [Range(0.6f, 1.4f)] public float rearWheelScale = 1f;
        [Tooltip("Wheelbase as a fraction of length")]
        [Range(0.4f, 0.8f)] public float wheelbase = 0.6f;
        [Range(0.3f, 0.7f)] public float frontOverhang = 0.5f;
        public float groundClearance = 0.16f;

        [Tooltip("Sharp edged, flat shaded, fewer polygons")]
        public bool lowPoly;

        [Header("Body style (0..1)")]
        [Range(0.3f, 0.8f)] public float beltline = 0.6f;
        [Range(0.75f, 1.05f)] public float hoodHeight = 0.93f;
        [Range(0.15f, 0.95f)] public float cabinLength = 0.45f;
        [Range(0.2f, 0.9f)] public float cabinPosition = 0.45f;
        [Range(0.02f, 0.6f)] public float windshieldRake = 0.32f;
        [Range(0.02f, 0.6f)] public float rearRake = 0.3f;
        [Range(0.6f, 1f)] public float tumblehome = 0.8f;
        [Range(0f, 1f)] public float bodyRoundness = 0.5f;
        [Range(0f, 1f)] public float planRounding = 0.5f;
        [Range(-1f, 1f)] public float wedge = 0f;

        [Header("Wheels")]
        public RimStyle rimStyle = RimStyle.Spokes;
        [Range(3, 40)] public int spokeCount = 5;
        [Range(0.45f, 0.9f)] public float rimSize = 0.65f;

        [Header("Colors")]
        public Color paintColor = new Color(0.75f, 0.1f, 0.1f);
        public Color accentColor = new Color(0.1f, 0.1f, 0.1f);
        public Color trimColor = new Color(0.06f, 0.06f, 0.065f);
        public Color rimColor = new Color(0.75f, 0.75f, 0.78f);
        public Color seatColor = new Color(0.12f, 0.1f, 0.09f);
        public Color glassColor = new Color(0.08f, 0.1f, 0.12f, 0.6f);
        [Range(0f, 1f)] public float paintMetallic = 0.4f;
        [Range(0f, 1f)] public float paintSmoothness = 0.75f;
        public bool twoToneRoof;
        public bool transparentGlass;
        public bool blackBumpers;

        [Header("Extras")]
        public bool spoiler;
        public bool roofRack;
        public bool bullBar;
        public bool hoodScoop;
        public bool sideSkirts;
        public bool lightBar;
        public bool spareWheel;
        public bool dualExhaust;
        public bool mirrors = true;
        public bool racingStripes;
        public bool fenderFlares;
        public bool offroadTires;
        [Tooltip("Bikes: mudguards over the wheels")] public bool fenders;
        [Tooltip("Bikes/trikes: basket")] public bool basket;
        [Tooltip("Bikes: windscreen")] public bool windscreen;
        [Tooltip("Bikes: rear luggage rack")] public bool rearRack;

        [Header("Driving")]
        public DriveType drive = DriveType.Rear;
        [Range(0.2f, 3f)] public float powerScale = 1f;
        [Tooltip("0 = automatic mass from vehicle type")] public float massOverride;

        public VehicleDefinition Clone() { return (VehicleDefinition)MemberwiseClone(); }

        // ------------------------------------------------------------------ helpers
        public bool IsTwoWheeler => type == VehicleType.Bicycle || type == VehicleType.Moped || type == VehicleType.Motorcycle;
        public bool IsThreeWheeler => type == VehicleType.Tricycle || type == VehicleType.TukTuk;
        public bool IsPedal => type == VehicleType.Bicycle || type == VehicleType.Tricycle;
        public bool IsCarBody => type <= VehicleType.BoxTruck;
        public bool IsHeavy => type == VehicleType.Tank || type == VehicleType.Truck || type == VehicleType.Tractor;

        public static string[] GetVariantNames(VehicleType t)
        {
            switch (t)
            {
                case VehicleType.Bicycle: return new[] { "Road", "City", "Mountain", "BMX" };
                case VehicleType.Motorcycle: return new[] { "Standard", "Sport", "Cruiser", "Dirt" };
                case VehicleType.Moped: return new[] { "Scooter", "Retro" };
                case VehicleType.Tricycle: return new[] { "Adult", "Cargo" };
                case VehicleType.Pickup: return new[] { "Single Cab", "Double Cab" };
                case VehicleType.Van: return new[] { "Panel", "Passenger" };
                case VehicleType.Buggy: return new[] { "Dune", "Rally" };
                case VehicleType.Tank: return new[] { "Modern", "Classic" };
                case VehicleType.Truck: return new[] { "Semi", "Dump", "Flatbed", "Tanker" };
                case VehicleType.Tractor: return new[] { "Cab", "Open" };
                default: return new[] { "Default" };
            }
        }

        /// <summary>Sensible baseline for a type. Randomizer varies around these values.</summary>
        public static VehicleDefinition CreateDefault(VehicleType t)
        {
            var d = new VehicleDefinition { type = t, vehicleName = t.ToString() };
            void Dim(float l, float w, float h, float r, float ww, float wb, float cl)
            { d.length = l; d.width = w; d.height = h; d.wheelRadius = r; d.wheelWidth = ww; d.wheelbase = wb; d.groundClearance = cl; }
            void Body(float belt, float hood, float cabLen, float cabPos, float fr, float rr, float tumble, float round, float plan)
            { d.beltline = belt; d.hoodHeight = hood; d.cabinLength = cabLen; d.cabinPosition = cabPos; d.windshieldRake = fr; d.rearRake = rr; d.tumblehome = tumble; d.bodyRoundness = round; d.planRounding = plan; }

            switch (t)
            {
                case VehicleType.Sedan:
                    Dim(4.5f, 1.8f, 1.45f, 0.33f, 0.22f, 0.6f, 0.16f); Body(0.6f, 0.93f, 0.45f, 0.45f, 0.32f, 0.3f, 0.8f, 0.5f, 0.5f);
                    d.drive = DriveType.Front; break;
                case VehicleType.Hatchback:
                    Dim(3.9f, 1.75f, 1.5f, 0.31f, 0.2f, 0.63f, 0.15f); Body(0.6f, 0.93f, 0.62f, 0.39f, 0.28f, 0.12f, 0.8f, 0.55f, 0.55f);
                    d.drive = DriveType.Front; break;
                case VehicleType.Coupe:
                    Dim(4.3f, 1.8f, 1.35f, 0.33f, 0.23f, 0.6f, 0.14f); Body(0.62f, 0.92f, 0.42f, 0.42f, 0.36f, 0.48f, 0.78f, 0.55f, 0.5f); break;
                case VehicleType.SportsCar:
                    Dim(4.4f, 1.95f, 1.2f, 0.33f, 0.27f, 0.6f, 0.12f); Body(0.68f, 0.92f, 0.36f, 0.4f, 0.42f, 0.48f, 0.74f, 0.65f, 0.55f);
                    d.spoiler = true; d.powerScale = 1.8f; break;
                case VehicleType.SUV:
                    Dim(4.7f, 1.95f, 1.8f, 0.4f, 0.26f, 0.6f, 0.24f); Body(0.6f, 0.97f, 0.6f, 0.42f, 0.24f, 0.08f, 0.88f, 0.35f, 0.3f);
                    d.roofRack = true; d.spareWheel = true; d.drive = DriveType.All; d.blackBumpers = true; d.rimStyle = RimStyle.Steelie; break;
                case VehicleType.Pickup:
                    Dim(5.3f, 1.95f, 1.85f, 0.4f, 0.26f, 0.62f, 0.26f); Body(0.58f, 0.98f, 0.27f, 0.63f, 0.25f, 0.03f, 0.9f, 0.3f, 0.25f);
                    d.blackBumpers = true; d.drive = DriveType.All; break;
                case VehicleType.Van:
                    Dim(5.0f, 2.0f, 2.1f, 0.36f, 0.23f, 0.63f, 0.18f); Body(0.48f, 0.85f, 0.84f, 0.47f, 0.17f, 0.02f, 0.93f, 0.35f, 0.3f);
                    d.blackBumpers = true; d.drive = DriveType.Front; d.rimStyle = RimStyle.Steelie; break;
                case VehicleType.Minibus:
                    Dim(5.8f, 2.05f, 2.5f, 0.38f, 0.24f, 0.62f, 0.2f); Body(0.42f, 0.8f, 0.92f, 0.5f, 0.09f, 0.02f, 0.95f, 0.3f, 0.3f);
                    d.blackBumpers = true; d.rimStyle = RimStyle.Steelie; break;
                case VehicleType.BoxTruck:
                    Dim(6.5f, 2.3f, 3.1f, 0.46f, 0.28f, 0.6f, 0.3f); Body(0.4f, 0.95f, 0.24f, 0.86f, 0.16f, 0.02f, 0.95f, 0.25f, 0.2f);
                    d.blackBumpers = true; d.rimStyle = RimStyle.Steelie; d.accentColor = new Color(0.92f, 0.92f, 0.9f); d.powerScale = 1.3f; break;
                case VehicleType.Buggy:
                    Dim(3.3f, 1.85f, 1.6f, 0.42f, 0.32f, 0.68f, 0.34f); d.rimStyle = RimStyle.Deep; d.drive = DriveType.All; d.lightBar = true; break;
                case VehicleType.Kart:
                    Dim(1.9f, 1.35f, 0.65f, 0.14f, 0.2f, 0.62f, 0.04f); d.rimStyle = RimStyle.Solid; d.rearWheelScale = 1.08f; break;
                case VehicleType.TukTuk:
                    Dim(2.8f, 1.35f, 1.8f, 0.24f, 0.14f, 0.7f, 0.15f); d.beltline = 0.42f; d.rimStyle = RimStyle.Steelie; d.accentColor = new Color(0.1f, 0.35f, 0.15f); break;
                case VehicleType.Bicycle:
                    Dim(1.75f, 0.6f, 1.05f, 0.34f, 0.032f, 0.58f, 0f); d.rimStyle = RimStyle.Wire; d.spokeCount = 24; d.rimSize = 0.9f; d.mirrors = false; break;
                case VehicleType.Tricycle:
                    Dim(1.9f, 0.85f, 1.05f, 0.3f, 0.045f, 0.62f, 0f); d.rimStyle = RimStyle.Wire; d.spokeCount = 20; d.rimSize = 0.88f; d.basket = true; d.fenders = true; d.mirrors = false; break;
                case VehicleType.Moped:
                    Dim(1.85f, 0.7f, 1.15f, 0.23f, 0.11f, 0.7f, 0f); d.rimStyle = RimStyle.Spokes; d.spokeCount = 5; d.rimSize = 0.62f; break;
                case VehicleType.Motorcycle:
                    Dim(2.1f, 0.8f, 1.15f, 0.32f, 0.13f, 0.68f, 0f); d.rimStyle = RimStyle.Spokes; d.spokeCount = 6; d.rimSize = 0.66f; d.powerScale = 1.5f; break;
                case VehicleType.Tank:
                    Dim(7.2f, 3.5f, 2.45f, 0.36f, 0.62f, 0.75f, 0.45f); d.rimStyle = RimStyle.Solid; d.rimSize = 0.8f; d.mirrors = false;
                    d.paintColor = new Color(0.3f, 0.34f, 0.2f); d.accentColor = new Color(0.22f, 0.25f, 0.15f); d.paintMetallic = 0.05f; d.paintSmoothness = 0.25f; d.rimColor = d.paintColor;
                    d.drive = DriveType.All; d.dualExhaust = true; break;
                case VehicleType.Truck:
                    Dim(6.6f, 2.5f, 3.6f, 0.52f, 0.32f, 0.6f, 0.3f); d.bodyRoundness = 0.3f; d.rimStyle = RimStyle.Steelie; d.rimSize = 0.6f;
                    d.blackBumpers = true; d.spoiler = true; d.accentColor = new Color(0.75f, 0.76f, 0.78f); d.powerScale = 1f; break;
                case VehicleType.Tractor:
                    Dim(4.2f, 2.3f, 2.9f, 0.45f, 0.26f, 0.56f, 0.4f); d.rimStyle = RimStyle.Solid; d.rimSize = 0.6f; d.offroadTires = true;
                    d.paintColor = new Color(0.1f, 0.45f, 0.15f); d.rimColor = new Color(0.95f, 0.8f, 0.1f); d.accentColor = new Color(0.92f, 0.92f, 0.9f);
                    d.paintMetallic = 0.1f; d.paintSmoothness = 0.6f; break;
            }
            if (d.rimStyle == RimStyle.Steelie && d.type != VehicleType.Truck) d.rimColor = new Color(0.15f, 0.15f, 0.16f);
            return d;
        }
    }
}
