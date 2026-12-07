using System;
using System.Reflection;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    [Flags]
    public enum RandomizeParts
    {
        None = 0,
        Type = 1,
        Shape = 2,
        Colors = 4,
        Wheels = 8,
        Extras = 16,
        AllButType = Shape | Colors | Wheels | Extras,
        All = Type | Shape | Colors | Wheels | Extras
    }

    /// <summary>Deterministic (seeded) randomization of VehicleDefinitions.</summary>
    public static class VehicleRandomizer
    {
        public static VehicleDefinition Create(int seed, VehicleType? forcedType = null)
        {
            var r = new System.Random(seed);
            var type = forcedType ?? (VehicleType)r.Next(Enum.GetValues(typeof(VehicleType)).Length);
            var d = VehicleDefinition.CreateDefault(type);
            Randomize(d, seed, RandomizeParts.AllButType);
            return d;
        }

        /// <summary>Randomizes the selected parts of d in place. Same seed + parts = same result.</summary>
        public static void Randomize(VehicleDefinition d, int seed, RandomizeParts parts, VehicleType[] allowedTypes = null)
        {
            var r = new System.Random(seed);
            d.seed = seed;

            if ((parts & RandomizeParts.Type) != 0)
            {
                VehicleType t;
                if (allowedTypes != null && allowedTypes.Length > 0) t = allowedTypes[r.Next(allowedTypes.Length)];
                else t = (VehicleType)r.Next(Enum.GetValues(typeof(VehicleType)).Length);
                var keepColors = d.Clone();
                bool lowPoly = d.lowPoly;
                CopyFrom(d, VehicleDefinition.CreateDefault(t));
                d.seed = seed;
                d.lowPoly = lowPoly;
                if ((parts & RandomizeParts.Colors) == 0) CopyColors(d, keepColors);
                parts |= RandomizeParts.Shape | RandomizeParts.Wheels | RandomizeParts.Extras; // a new type needs new proportions
            }

            // each part uses its own derived stream so toggling one part does not change the others
            if ((parts & RandomizeParts.Shape) != 0) Shape(d, new System.Random(seed * 31 + 1));
            if ((parts & RandomizeParts.Wheels) != 0) Wheels(d, new System.Random(seed * 31 + 2));
            if ((parts & RandomizeParts.Colors) != 0) Colors(d, new System.Random(seed * 31 + 3));
            if ((parts & RandomizeParts.Extras) != 0) Extras(d, new System.Random(seed * 31 + 4));
            if ((parts & (RandomizeParts.Type | RandomizeParts.Shape)) != 0) d.vehicleName = MakeName(new System.Random(seed * 31 + 5), d.type);
        }

        public static void CopyFrom(VehicleDefinition dst, VehicleDefinition src)
        {
            foreach (var f in typeof(VehicleDefinition).GetFields(BindingFlags.Public | BindingFlags.Instance))
                f.SetValue(dst, f.GetValue(src));
        }

        public static void CopyColors(VehicleDefinition dst, VehicleDefinition src)
        {
            dst.paintColor = src.paintColor; dst.accentColor = src.accentColor; dst.trimColor = src.trimColor;
            dst.rimColor = src.rimColor; dst.seatColor = src.seatColor; dst.glassColor = src.glassColor;
            dst.paintMetallic = src.paintMetallic; dst.paintSmoothness = src.paintSmoothness;
        }

        static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static bool P(System.Random r, float p) => r.NextDouble() < p;
        static T Pick<T>(System.Random r, params T[] items) => items[r.Next(items.Length)];

        // ------------------------------------------------------------------ shape
        static void Shape(VehicleDefinition d, System.Random r)
        {
            var b = VehicleDefinition.CreateDefault(d.type);
            d.variant = r.Next(VehicleDefinition.GetVariantNames(d.type).Length);
            bool bike = d.IsTwoWheeler || d.type == VehicleType.Tricycle;
            d.length = b.length * R(r, 0.9f, 1.1f);
            d.width = b.width * R(r, 0.93f, 1.07f);
            d.height = b.height * R(r, 0.93f, 1.08f);
            d.wheelRadius = b.wheelRadius * R(r, 0.92f, 1.1f);
            d.wheelWidth = b.wheelWidth * R(r, 0.85f, 1.2f);
            d.rearWheelScale = d.type == VehicleType.Kart ? R(r, 1f, 1.12f) : (P(r, 0.1f) && d.IsCarBody ? R(r, 1.02f, 1.08f) : 1f);
            d.wheelbase = Mathf.Clamp(b.wheelbase + R(r, -0.03f, 0.03f), 0.45f, 0.78f);
            d.frontOverhang = R(r, 0.4f, 0.6f);
            d.groundClearance = b.groundClearance * R(r, 0.85f, 1.3f);
            d.beltline = Mathf.Clamp(b.beltline + R(r, -0.04f, 0.04f), 0.3f, 0.8f);
            d.hoodHeight = Mathf.Clamp(b.hoodHeight + R(r, -0.06f, 0.03f), 0.75f, 1.02f);
            d.cabinLength = Mathf.Clamp(b.cabinLength * R(r, 0.9f, 1.1f), 0.15f, 0.95f);
            d.cabinPosition = Mathf.Clamp(b.cabinPosition + R(r, -0.03f, 0.03f), 0.2f, 0.9f);
            d.windshieldRake = Mathf.Clamp(b.windshieldRake * R(r, 0.8f, 1.25f), 0.03f, 0.6f);
            d.rearRake = Mathf.Clamp(b.rearRake * R(r, 0.7f, 1.3f), 0.02f, 0.6f);
            d.tumblehome = Mathf.Clamp(b.tumblehome + R(r, -0.05f, 0.04f), 0.65f, 0.98f);
            d.bodyRoundness = Mathf.Clamp01(b.bodyRoundness + R(r, -0.25f, 0.25f));
            d.planRounding = Mathf.Clamp01(b.planRounding + R(r, -0.25f, 0.25f));
            d.wedge = R(r, -0.4f, 0.4f);
            d.powerScale = b.powerScale * R(r, 0.8f, 1.3f);
            if (P(r, 0.2f) && !bike) d.drive = Pick(r, DriveType.Rear, DriveType.Front, DriveType.All);
            else d.drive = b.drive;

            // occasional lifted off-roader
            if ((d.type == VehicleType.SUV || d.type == VehicleType.Pickup) && P(r, 0.25f))
            {
                d.groundClearance *= 1.35f; d.wheelRadius *= 1.12f; d.wheelWidth *= 1.15f; d.offroadTires = true;
            }
            if (d.type == VehicleType.Bicycle)
            {
                if (d.variant == 3) { d.wheelRadius = 0.25f; d.length = 1.4f; d.wheelWidth = 0.05f; } // BMX
                if (d.variant == 2) { d.wheelWidth = 0.055f; d.wheelRadius = 0.36f; }                // MTB
            }
            if (d.type == VehicleType.Truck && d.variant > 0) d.length *= 1.25f;
            if (d.type == VehicleType.Tank && d.variant == 1) { d.length *= 0.88f; d.width *= 0.9f; }
            if (d.type == VehicleType.Tractor) d.rearWheelScale = R(r, 0.9f, 1.1f);
            if (d.type == VehicleType.Motorcycle)
            {
                if (d.variant == 2) { d.length *= 1.1f; d.height *= 0.95f; d.wheelWidth *= 1.25f; }    // cruiser
                if (d.variant == 3) { d.height *= 1.12f; d.wheelRadius *= 1.1f; d.groundClearance = 0.1f; } // dirt
            }
        }

        // ------------------------------------------------------------------ wheels
        static void Wheels(VehicleDefinition d, System.Random r)
        {
            switch (d.type)
            {
                case VehicleType.Bicycle:
                case VehicleType.Tricycle:
                    d.rimStyle = RimStyle.Wire; d.spokeCount = Pick(r, 20, 24, 28, 32, 36); d.rimSize = R(r, 0.86f, 0.9f); break;
                case VehicleType.Moped:
                    d.rimStyle = Pick(r, RimStyle.Spokes, RimStyle.Spokes, RimStyle.Solid, RimStyle.Wire);
                    d.spokeCount = d.rimStyle == RimStyle.Wire ? 28 : r.Next(3, 7); d.rimSize = R(r, 0.55f, 0.68f); break;
                case VehicleType.Motorcycle:
                    d.rimStyle = d.variant >= 2 ? Pick(r, RimStyle.Wire, RimStyle.Spokes) : RimStyle.Spokes;
                    d.spokeCount = d.rimStyle == RimStyle.Wire ? Pick(r, 32, 36, 40) : r.Next(3, 8); d.rimSize = R(r, 0.6f, 0.72f); break;
                case VehicleType.Kart:
                    d.rimStyle = Pick(r, RimStyle.Solid, RimStyle.Spokes, RimStyle.Deep); d.spokeCount = r.Next(4, 7); d.rimSize = R(r, 0.6f, 0.7f); break;
                case VehicleType.Tank:
                    d.rimStyle = RimStyle.Solid; d.rimSize = 0.8f; break;
                case VehicleType.Truck:
                    d.rimStyle = Pick(r, RimStyle.Steelie, RimStyle.Steelie, RimStyle.Spokes); d.spokeCount = r.Next(5, 11); d.rimSize = R(r, 0.55f, 0.66f); break;
                case VehicleType.Tractor:
                    d.rimStyle = Pick(r, RimStyle.Solid, RimStyle.Steelie); d.rimSize = R(r, 0.52f, 0.66f); d.offroadTires = true; break;
                default:
                    d.rimStyle = Pick(r, RimStyle.Solid, RimStyle.Spokes, RimStyle.Spokes, RimStyle.Steelie, RimStyle.Deep);
                    if (d.type == VehicleType.BoxTruck || d.type == VehicleType.Minibus) d.rimStyle = RimStyle.Steelie;
                    d.spokeCount = r.Next(4, 11); d.rimSize = R(r, 0.55f, 0.76f); break;
            }
            if (d.type == VehicleType.Buggy || ((d.type == VehicleType.SUV || d.type == VehicleType.Pickup) && P(r, 0.4f))) d.offroadTires = true;
            if (d.type == VehicleType.Motorcycle && d.variant == 3) d.offroadTires = true;
            if (d.type == VehicleType.Bicycle && d.variant == 2) d.offroadTires = true;
        }

        // ------------------------------------------------------------------ colors
        static readonly Color[] paints =
        {
            new Color(0.92f, 0.92f, 0.9f), new Color(0.03f, 0.03f, 0.035f), new Color(0.62f, 0.63f, 0.65f), new Color(0.3f, 0.31f, 0.33f),
            new Color(0.72f, 0.05f, 0.04f), new Color(0.38f, 0.03f, 0.05f), new Color(0.06f, 0.2f, 0.62f), new Color(0.04f, 0.07f, 0.22f),
            new Color(0.35f, 0.6f, 0.85f), new Color(0.08f, 0.38f, 0.14f), new Color(0.03f, 0.18f, 0.1f), new Color(0.95f, 0.74f, 0.05f),
            new Color(0.95f, 0.38f, 0.04f), new Color(0.0f, 0.5f, 0.5f), new Color(0.78f, 0.7f, 0.55f), new Color(0.32f, 0.2f, 0.12f),
            new Color(0.35f, 0.1f, 0.5f), new Color(0.5f, 0.85f, 0.1f), new Color(0.95f, 0.55f, 0.65f), new Color(0.55f, 0.6f, 0.45f),
        };

        static void Colors(VehicleDefinition d, System.Random r)
        {
            Color paint;
            if (P(r, 0.25f)) paint = Color.HSVToRGB((float)r.NextDouble(), R(r, 0.35f, 0.95f), R(r, 0.3f, 0.95f));
            else paint = paints[r.Next(paints.Length)];
            d.paintColor = paint;

            Color.RGBToHSV(paint, out float h, out float s, out float v);
            switch (r.Next(5))
            {
                case 0: d.accentColor = new Color(0.04f, 0.04f, 0.045f); break;
                case 1: d.accentColor = new Color(0.93f, 0.93f, 0.9f); break;
                case 2: d.accentColor = Color.HSVToRGB((h + 0.5f) % 1f, Mathf.Max(0.5f, s), Mathf.Max(0.6f, v)); break;
                case 3: d.accentColor = Color.HSVToRGB(h, s * 0.8f, v * 0.45f); break;
                default: d.accentColor = Color.HSVToRGB((h + R(r, 0.08f, 0.2f)) % 1f, Mathf.Max(0.6f, s), Mathf.Max(0.7f, v)); break;
            }
            if (d.type == VehicleType.BoxTruck && P(r, 0.6f)) d.accentColor = new Color(0.93f, 0.93f, 0.91f);
            if (d.type == VehicleType.Truck && d.variant == 3 && P(r, 0.6f)) d.accentColor = new Color(0.8f, 0.82f, 0.85f);

            float tv = R(r, 0.04f, 0.1f);
            d.trimColor = new Color(tv, tv, tv * 1.05f);
            d.rimColor = Pick(r, new Color(0.78f, 0.78f, 0.8f), new Color(0.22f, 0.23f, 0.25f), new Color(0.05f, 0.05f, 0.05f),
                              new Color(0.85f, 0.65f, 0.25f), new Color(0.92f, 0.92f, 0.92f), new Color(0.45f, 0.3f, 0.18f), paint);
            if (d.rimStyle == RimStyle.Steelie) d.rimColor = Pick(r, new Color(0.08f, 0.08f, 0.08f), new Color(0.6f, 0.6f, 0.62f), new Color(0.92f, 0.92f, 0.9f), paint);
            d.seatColor = Pick(r, new Color(0.06f, 0.06f, 0.06f), new Color(0.3f, 0.16f, 0.08f), new Color(0.65f, 0.5f, 0.32f),
                               new Color(0.55f, 0.06f, 0.06f), new Color(0.35f, 0.35f, 0.37f), new Color(0.85f, 0.8f, 0.7f));
            float gv = R(r, 0.05f, 0.18f);
            d.glassColor = new Color(gv * 0.8f, gv, gv * 1.15f, R(r, 0.35f, 0.7f));
            d.paintMetallic = P(r, 0.6f) ? R(r, 0.3f, 0.85f) : R(r, 0f, 0.2f);
            d.paintSmoothness = R(r, 0.55f, 0.92f);
            d.twoToneRoof = d.IsCarBody && P(r, 0.15f);
            if (d.type == VehicleType.Tank)
            {
                // military paint schemes
                var schemes = new[]
                {
                    new Color(0.3f, 0.34f, 0.2f), new Color(0.24f, 0.28f, 0.17f), new Color(0.62f, 0.55f, 0.38f),
                    new Color(0.42f, 0.44f, 0.42f), new Color(0.78f, 0.8f, 0.78f), new Color(0.2f, 0.22f, 0.2f), new Color(0.45f, 0.38f, 0.26f)
                };
                d.paintColor = schemes[r.Next(schemes.Length)];
                Color.RGBToHSV(d.paintColor, out float th, out float ts, out float tval);
                d.accentColor = Color.HSVToRGB(th, ts, tval * 0.7f);
                d.rimColor = d.paintColor;
                d.paintMetallic = R(r, 0f, 0.1f); d.paintSmoothness = R(r, 0.15f, 0.35f);
            }
            if (d.type == VehicleType.Tractor && P(r, 0.75f))
            {
                // classic farm brand colors (paint, rims)
                int b = r.Next(5);
                Color[] body = { new Color(0.1f, 0.45f, 0.15f), new Color(0.75f, 0.08f, 0.05f), new Color(0.08f, 0.22f, 0.55f), new Color(0.92f, 0.45f, 0.05f), new Color(0.35f, 0.55f, 0.2f) };
                Color[] rims = { new Color(0.95f, 0.8f, 0.1f), new Color(0.9f, 0.9f, 0.88f), new Color(0.9f, 0.9f, 0.88f), new Color(0.15f, 0.15f, 0.15f), new Color(0.75f, 0.1f, 0.05f) };
                d.paintColor = body[b]; d.rimColor = rims[b];
            }
            bool utility = d.type == VehicleType.SUV || d.type == VehicleType.Pickup || d.type == VehicleType.Van || d.type == VehicleType.Minibus || d.type == VehicleType.BoxTruck || d.type == VehicleType.Truck;
            d.blackBumpers = P(r, utility ? 0.8f : 0.2f);
        }

        // ------------------------------------------------------------------ extras
        static void Extras(VehicleDefinition d, System.Random r)
        {
            var t = d.type;
            float F(float sedan, float hatch, float coupe, float sports, float suv, float pickup, float van, float other)
            {
                switch (t)
                {
                    case VehicleType.Sedan: return sedan;
                    case VehicleType.Hatchback: return hatch;
                    case VehicleType.Coupe: return coupe;
                    case VehicleType.SportsCar: return sports;
                    case VehicleType.SUV: return suv;
                    case VehicleType.Pickup: return pickup;
                    case VehicleType.Van: case VehicleType.Minibus: return van;
                    default: return other;
                }
            }
            bool car = d.IsCarBody;
            d.spoiler = car && P(r, F(0.15f, 0.3f, 0.35f, 0.85f, 0.1f, 0.05f, 0.05f, 0.05f));
            d.roofRack = car && P(r, F(0.05f, 0.15f, 0f, 0f, 0.6f, 0.2f, 0.3f, 0f));
            d.bullBar = (car || t == VehicleType.Buggy) && P(r, F(0f, 0f, 0f, 0f, 0.3f, 0.4f, 0.1f, 0.3f));
            d.hoodScoop = car && P(r, F(0.05f, 0.05f, 0.25f, 0.3f, 0.05f, 0.2f, 0f, 0f));
            d.sideSkirts = car && P(r, F(0.15f, 0.2f, 0.3f, 0.5f, 0.1f, 0.05f, 0f, 0f));
            d.lightBar = P(r, F(0f, 0f, 0f, 0f, 0.2f, 0.3f, 0.05f, t == VehicleType.Buggy ? 0.6f : 0f));
            d.spareWheel = P(r, F(0f, 0f, 0f, 0f, 0.6f, 0.2f, 0f, t == VehicleType.Buggy ? 0.5f : 0f));
            d.dualExhaust = P(r, F(0.3f, 0.2f, 0.6f, 0.8f, 0.3f, 0.3f, 0.1f, 0.4f));
            d.racingStripes = P(r, F(0.05f, 0.1f, 0.25f, 0.3f, 0.05f, 0.05f, 0.02f, 0.15f));
            d.fenderFlares = car && P(r, F(0.02f, 0.1f, 0.1f, 0.15f, 0.3f, 0.3f, 0f, 0f));
            d.mirrors = car || t == VehicleType.TukTuk ? P(r, 0.95f) : (t == VehicleType.Moped ? P(r, 0.85f) : t == VehicleType.Motorcycle && P(r, 0.6f));

            bool city = t == VehicleType.Bicycle && d.variant == 1;
            d.fenders = (t == VehicleType.Bicycle && P(r, city ? 0.95f : 0.2f)) || t == VehicleType.Tricycle || (t == VehicleType.Buggy && P(r, 0.4f)) || t == VehicleType.Moped || (t == VehicleType.Motorcycle && P(r, 0.8f));
            d.basket = (city && P(r, 0.6f)) || (t == VehicleType.Tricycle && P(r, 0.8f)) || (t == VehicleType.Moped && P(r, 0.15f));
            d.windscreen = (t == VehicleType.Moped && P(r, 0.3f)) || (t == VehicleType.Motorcycle && P(r, 0.35f));
            if (t == VehicleType.Tank)
            {
                d.sideSkirts = P(r, 0.5f); d.roofRack = P(r, 0.6f); d.spareWheel = P(r, 0.3f); d.dualExhaust = P(r, 0.5f); d.mirrors = false;
            }
            else if (t == VehicleType.Truck)
            {
                d.spoiler = P(r, d.variant == 0 ? 0.8f : 0.4f); d.lightBar = P(r, 0.3f); d.bullBar = P(r, 0.2f); d.dualExhaust = P(r, 0.5f);
                d.sideSkirts = P(r, 0.3f); d.mirrors = true; d.offroadTires = d.variant == 1 && P(r, 0.5f);
            }
            else if (t == VehicleType.Tractor)
            {
                d.lightBar = P(r, 0.6f); d.mirrors = P(r, 0.8f); d.fenders = P(r, 0.5f); d.bullBar = P(r, 0.5f); d.dualExhaust = P(r, 0.3f); d.twoToneRoof = P(r, 0.3f);
            }
            d.rearRack = (t == VehicleType.Bicycle && P(r, city ? 0.7f : 0.15f)) || (t == VehicleType.Moped && P(r, 0.5f)) || (t == VehicleType.Tricycle && P(r, 0.4f)) || (t == VehicleType.Motorcycle && P(r, 0.15f));
        }

        static readonly string[] adj = { "Turbo", "Swift", "Iron", "Neon", "Polar", "Rusty", "Silent", "Crimson", "Atomic", "Lucky", "Wild", "Urban", "Royal", "Cosmic", "Desert", "Arctic", "Thunder", "Little", "Grand", "Rapid" };
        static readonly string[] noun = { "Falcon", "Badger", "Comet", "Lynx", "Viper", "Moose", "Otter", "Hornet", "Bison", "Raven", "Pike", "Fox", "Gecko", "Marlin", "Wolf", "Puffin", "Mamba", "Yak", "Jackal", "Heron" };

        static string MakeName(System.Random r, VehicleType t) => $"{adj[r.Next(adj.Length)]} {noun[r.Next(noun.Length)]} {t}";
    }
}
