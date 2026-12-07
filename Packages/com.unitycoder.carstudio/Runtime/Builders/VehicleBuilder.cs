using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Entry point: turns a VehicleDefinition into meshes + wheel/physics data (no GameObjects).</summary>
    public static class VehicleBuilder
    {
        public static VehicleBuildResult Build(VehicleDefinition d)
        {
            var res = new VehicleBuildResult();
            res.SetLowPoly(d.lowPoly);
            switch (d.type)
            {
                case VehicleType.Kart: OpenVehicleBuilder.BuildKart(d, res); break;
                case VehicleType.Buggy: OpenVehicleBuilder.BuildBuggy(d, res); break;
                case VehicleType.TukTuk: OpenVehicleBuilder.BuildTukTuk(d, res); break;
                case VehicleType.Bicycle: TwoWheelerBuilder.BuildBicycle(d, res); break;
                case VehicleType.Tricycle: TwoWheelerBuilder.BuildTricycle(d, res); break;
                case VehicleType.Moped: TwoWheelerBuilder.BuildMoped(d, res); break;
                case VehicleType.Motorcycle: TwoWheelerBuilder.BuildMotorcycle(d, res); break;
                case VehicleType.Tank: HeavyVehicleBuilder.BuildTank(d, res); break;
                case VehicleType.Truck: HeavyVehicleBuilder.BuildTruck(d, res); break;
                case VehicleType.Tractor: HeavyVehicleBuilder.BuildTractor(d, res); break;
                default: CarBodyBuilder.Build(d, res); break;
            }
            ApplyPhysics(d, res);
            return res;
        }

        // mass kg, top speed km/h, acceleration m/s^2, steer deg
        static readonly float[,] table =
        {
            { 1300, 185, 4.0f, 33 }, // Sedan
            { 1100, 175, 3.8f, 35 }, // Hatchback
            { 1300, 210, 5.0f, 33 }, // Coupe
            { 1400, 270, 7.0f, 30 }, // SportsCar
            { 1900, 175, 4.0f, 33 }, // SUV
            { 2100, 165, 3.6f, 33 }, // Pickup
            { 2000, 150, 3.0f, 35 }, // Van
            { 2600, 130, 2.5f, 35 }, // Minibus
            { 5000, 110, 1.8f, 36 }, // BoxTruck
            { 850, 140, 5.5f, 32 },  // Buggy
            { 160, 90, 5.0f, 26 },   // Kart
            { 450, 70, 2.2f, 38 },   // TukTuk
            { 90, 35, 2.2f, 32 },    // Bicycle
            { 110, 25, 1.6f, 36 },   // Tricycle
            { 160, 55, 3.0f, 32 },   // Moped
            { 260, 200, 6.0f, 30 },  // Motorcycle
            { 30000, 60, 1.8f, 0 },  // Tank
            { 9000, 110, 1.6f, 32 }, // Truck
            { 4500, 40, 2.2f, 38 },  // Tractor
        };

        static void ApplyPhysics(VehicleDefinition d, VehicleBuildResult res)
        {
            int i = (int)d.type;
            var def = VehicleDefinition.CreateDefault(d.type);
            float vol = (d.length * d.width * d.height) / Mathf.Max(0.01f, def.length * def.width * def.height);
            res.mass = d.massOverride > 0f ? d.massOverride : table[i, 0] * Mathf.Clamp(vol, 0.5f, 2.5f);
            res.maxSpeedKmh = table[i, 1] * Mathf.Clamp(0.75f + 0.25f * d.powerScale / Mathf.Max(0.2f, def.powerScale), 0.5f, 1.4f);
            res.acceleration = table[i, 2] * d.powerScale / Mathf.Max(0.2f, def.powerScale);
            res.maxSteerAngle = table[i, 3];
            res.balanceAssist = d.IsTwoWheeler;
            if (d.IsTwoWheeler) res.maxLean = d.type == VehicleType.Bicycle ? 25f : 35f;
        }
    }
}
