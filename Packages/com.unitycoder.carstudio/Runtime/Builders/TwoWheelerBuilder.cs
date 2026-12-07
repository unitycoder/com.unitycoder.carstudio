using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Builds bicycles, tricycles, mopeds/scooters and motorcycles. All frames lie in the x = 0 plane.</summary>
    public static class TwoWheelerBuilder
    {
        static readonly float[] Sides = { -1f, 1f };
        static Vector3 X(float x) => new Vector3(x, 0f, 0f);

        static Vector3 AxisUp(float headAngleDeg)
        {
            float a = headAngleDeg * Mathf.Deg2Rad;
            return new Vector3(0f, Mathf.Sin(a), -Mathf.Cos(a)); // leans back at the top
        }

        static void Axles(VehicleDefinition d, out float zFA, out float zRA)
        {
            float L = d.length, wb = L * d.wheelbase;
            zFA = L * 0.5f - (L - wb) * d.frontOverhang;
            zRA = zFA - wb;
        }

        static WheelSpec Wheel(VehicleDefinition d, Vector3 pos, float r, float w, bool steer, bool drive, float hub = 0f)
        {
            return new WheelSpec { position = pos, radius = r, width = w, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, steer = steer, drive = drive, knobby = d.offroadTires, hubWidth = hub };
        }

        /// <summary>Oriented rounded block spanning from a to b (local Y along a→b).</summary>
        static void Slab(MeshBuilder mb, Vector3 a, Vector3 b, float width, float thick, float radius, MatSlot s, float topScale = 1f)
        {
            Vector3 along = b - a;
            float len = along.magnitude;
            along /= len;
            Vector3 perp = Vector3.Cross(Vector3.right, along).normalized;
            mb.Block((a + b) * 0.5f, new Vector3(width, len, thick), radius, Quaternion.LookRotation(perp, along), s, topScale);
        }

        static void Crank(VehicleBuildResult res, Vector3 bb, float armLen, float ringR)
        {
            res.SetCrankPivot(bb);
            var cb = res.crank;
            var ring = MeshBuilder.RoundRectProfile(0.045f, 0.052f, ringR * 0.55f, ringR, 0.002f, 1);
            cb.Lathe(ring, true, bb, Quaternion.identity, MatSlot.Chrome, 20);
            cb.Cylinder(bb - X(0.075f), bb + X(0.075f), 0.018f, MatSlot.Chrome, 8);
            var down = new Vector3(0f, -armLen, 0f);
            cb.Beam(bb + X(0.07f), bb + X(0.07f) + down, 0.016f, 0.03f, MatSlot.Trim);
            cb.Beam(bb - X(0.07f), bb - X(0.07f) - down, 0.016f, 0.03f, MatSlot.Trim);
            cb.Box(bb + X(0.12f) + down, new Vector3(0.09f, 0.02f, 0.07f), MatSlot.Trim);
            cb.Box(bb - X(0.12f) - down, new Vector3(0.09f, 0.02f, 0.07f), MatSlot.Trim);
        }

        static void Chain(MeshBuilder mb, Vector3 bb, float ringR, Vector3 rearAxle, float cogR)
        {
            float x = 0.048f;
            mb.Beam(bb + new Vector3(x, ringR * 0.95f, 0f), rearAxle + new Vector3(x, cogR, 0f), 0.008f, 0.01f, MatSlot.Trim);
            mb.Beam(bb + new Vector3(x, -ringR * 0.95f, 0f), rearAxle + new Vector3(x, -cogR, 0f), 0.008f, 0.01f, MatSlot.Trim);
            var cog = MeshBuilder.RoundRectProfile(x - 0.005f, x + 0.005f, 0.015f, cogR, 0.002f, 1);
            mb.Lathe(cog, true, rearAxle, Quaternion.identity, MatSlot.Chrome, 14);
        }

        static void Basket(MeshBuilder mb, Vector3 c, Vector3 size, MatSlot s)
        {
            float t = 0.012f;
            mb.Box(c - new Vector3(0, size.y * 0.5f, 0), new Vector3(size.x, t, size.z), s);
            mb.Box(c + new Vector3(size.x * 0.5f, 0, 0), new Vector3(t, size.y, size.z), s);
            mb.Box(c - new Vector3(size.x * 0.5f, 0, 0), new Vector3(t, size.y, size.z), s);
            mb.Box(c + new Vector3(0, 0, size.z * 0.5f), new Vector3(size.x, size.y, t), s);
            mb.Box(c - new Vector3(0, 0, size.z * 0.5f), new Vector3(size.x, size.y, t), s);
            mb.Box(c + new Vector3(0, size.y * 0.1f, size.z * 0.5f + 0.002f), new Vector3(size.x, t * 0.6f, t * 1.2f), s);
        }

        // ================================================================== BICYCLE
        public static void BuildBicycle(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            int v = d.variant; // 0 road, 1 city, 2 mtb, 3 bmx
            float R = d.wheelRadius, ww = d.wheelWidth;
            Axles(d, out float zFA, out float zRA);
            var Af = new Vector3(0f, R, zFA);
            var Ar = new Vector3(0f, R, zRA);
            float scale = Mathf.Clamp(d.height / 1.05f, 0.7f, 1.3f);

            float headAngle = v == 0 ? 72f : v == 3 ? 74f : 68f;
            Vector3 up = AxisUp(headAngle);
            float forkLen = R + (v == 2 ? 0.14f : 0.06f);
            Vector3 H0 = Af + up * forkLen, H1 = H0 + up * (v == 3 ? 0.1f : 0.14f * scale);
            float chainstay = v == 3 ? 0.36f : v == 0 ? 0.41f : 0.45f;
            Vector3 BB = new Vector3(0f, R - (v == 3 ? 0.0f : 0.07f), zRA + chainstay);
            Vector3 seatDir = new Vector3(0f, Mathf.Sin(73f * Mathf.Deg2Rad), -Mathf.Cos(73f * Mathf.Deg2Rad));
            float stLen = (v == 0 ? 0.54f : v == 1 ? 0.48f : v == 2 ? 0.44f : 0.22f) * scale;
            Vector3 S = BB + seatDir * stLen;
            Vector3 saddle = BB + seatDir * (stLen + (v == 3 ? 0.06f : v == 0 ? 0.2f : 0.16f) * scale);
            float tr = v == 2 ? 0.022f : v == 3 ? 0.02f : 0.017f;
            MatSlot frame = MatSlot.Paint;

            // ---- frame
            mb.Cylinder(H0, H1, tr * 1.25f, frame, 10);
            mb.Cylinder(BB, S, tr, frame, 8, false);
            if (v == 1)
            {
                // step-through
                var mid = Vector3.Lerp(H0, BB, 0.35f) + new Vector3(0f, -0.06f, 0f);
                mb.Tube(new[] { H0 + up * 0.03f, mid, BB + new Vector3(0f, 0.04f, 0.06f) }, tr, frame, 8);
                mb.Tube(new[] { H0 + up * 0.09f, Vector3.Lerp(H0, BB, 0.45f) + new Vector3(0f, 0.08f, 0f), Vector3.Lerp(BB, S, 0.35f) }, tr * 0.85f, frame, 8);
            }
            else
            {
                mb.Cylinder(H0, BB, tr * 1.1f, frame, 8, false);
                mb.Cylinder(S, H1 - up * 0.02f, tr * 0.95f, frame, 8, false);
            }
            foreach (var s in Sides)
            {
                mb.Cylinder(BB + X(s * 0.03f), Ar + X(s * 0.065f), tr * 0.6f, frame, 6, false);
                mb.Cylinder(S + X(s * 0.015f), Ar + X(s * 0.065f), tr * 0.5f, frame, 6, false);
            }
            mb.Sphere(S, Vector3.one * tr * 1.2f, Quaternion.identity, frame, 8);
            mb.Sphere(BB, new Vector3(0.04f, tr * 1.4f, tr * 1.4f), Quaternion.identity, frame, 8);
            mb.Cylinder(S, saddle - seatDir * 0.02f, 0.013f, MatSlot.Chrome, 8);
            float sw = v == 1 ? 0.2f : 0.14f;
            mb.Block(saddle, new Vector3(sw, 0.055f, v == 1 ? 0.25f : 0.27f), 0.025f, Quaternion.Euler(-3f, 0f, 0f), MatSlot.Seat, 0.85f);
            if (v == 3) foreach (var s in Sides) { mb.Cylinder(Ar + X(s * 0.06f), Ar + X(s * 0.16f), 0.018f, MatSlot.Chrome, 8); }

            Crank(res, BB, v == 3 ? 0.16f : 0.17f, v == 3 ? 0.075f : 0.095f);
            Chain(mb, BB, v == 3 ? 0.075f : 0.095f, Ar, 0.04f);

            if (d.fenders) mb.ArcBand(Ar, -ww * 0.5f - 0.02f, ww * 0.5f + 0.02f, R + 0.02f, R + 0.035f, 35f, 205f, frame, 16);
            if (d.rearRack)
            {
                float ry = R * 2f + 0.07f;
                mb.Box(new Vector3(0f, ry, zRA - 0.02f), new Vector3(0.13f, 0.012f, 0.36f), MatSlot.Chrome);
                foreach (var s in Sides)
                {
                    mb.Cylinder(new Vector3(s * 0.065f, ry, zRA - 0.15f), Ar + X(s * 0.07f), 0.006f, MatSlot.Chrome, 4, false);
                    mb.Cylinder(new Vector3(s * 0.065f, ry, zRA + 0.15f), S + X(s * 0.02f), 0.006f, MatSlot.Chrome, 4, false);
                }
            }
            mb.Box(saddle + new Vector3(0f, -0.05f, -0.13f), new Vector3(0.05f, 0.03f, 0.01f), MatSlot.TailLight);

            // ---- steering assembly
            res.SetSteerPivot(H0, up, Vector3.forward);
            var sb = res.steer;
            sb.Box(H0 - up * 0.02f, new Vector3(0.13f, 0.03f, 0.05f), MatSlot.Chrome);
            foreach (var s in Sides)
            {
                if (v == 2)
                {
                    sb.Cylinder(H0 + X(s * 0.055f), Af + X(s * 0.055f) + up * 0.28f, 0.017f, MatSlot.Chrome, 8);
                    sb.Cylinder(Af + X(s * 0.055f) + up * 0.33f, Af + X(s * 0.055f), 0.024f, MatSlot.Trim, 8);
                }
                else sb.Cylinder(H0 + X(s * 0.05f), Af + X(s * 0.05f), 0.012f, frame, 6);
            }
            Vector3 fwd = Vector3.forward;
            Vector3 stemTop = H1 + up * (v == 3 ? 0.12f : 0.05f);
            sb.Cylinder(H1, stemTop, 0.014f, MatSlot.Chrome, 8);
            Vector3 barC = stemTop + (v == 1 ? up * 0.08f - fwd * 0.02f : fwd * 0.09f);
            sb.Cylinder(stemTop, barC, 0.014f, MatSlot.Chrome, 8);
            if (v == 0)
            {
                foreach (var s in Sides)
                    sb.Tube(new[] { barC + X(s * 0.0f), barC + X(s * 0.21f), barC + new Vector3(s * 0.21f, -0.02f, 0.07f), barC + new Vector3(s * 0.21f, -0.12f, 0.05f), barC + new Vector3(s * 0.21f, -0.14f, -0.03f) }, 0.012f, MatSlot.Trim, 6);
            }
            else if (v == 1)
            {
                sb.Tube(new[] { barC + new Vector3(-0.28f, 0.02f, -0.16f), barC + new Vector3(-0.2f, 0f, -0.02f), barC + new Vector3(0.2f, 0f, -0.02f), barC + new Vector3(0.28f, 0.02f, -0.16f) }, 0.012f, MatSlot.Chrome, 6);
                foreach (var s in Sides) sb.Cylinder(barC + new Vector3(s * 0.26f, 0.015f, -0.11f), barC + new Vector3(s * 0.3f, 0.025f, -0.2f), 0.017f, MatSlot.Trim, 8);
            }
            else
            {
                float bw = v == 3 ? 0.3f : 0.36f;
                sb.Cylinder(barC - X(bw), barC + X(bw), 0.012f, MatSlot.Trim, 6);
                if (v == 3) sb.Cylinder(barC + up * -0.0f - X(0.12f) + new Vector3(0, -0.06f, 0), barC + X(0.12f) + new Vector3(0, -0.06f, 0), 0.01f, MatSlot.Trim, 6);
                foreach (var s in Sides) sb.Cylinder(barC + X(s * (bw - 0.1f)), barC + X(s * bw), 0.017f, MatSlot.Trim, 8);
            }
            if (d.fenders) sb.ArcBand(Af, -ww * 0.5f - 0.02f, ww * 0.5f + 0.02f, R + 0.02f, R + 0.035f, -5f, 140f, frame, 14);
            if (d.basket) Basket(sb, H1 + fwd * 0.22f - up * 0.02f, new Vector3(0.34f, 0.22f, 0.26f), MatSlot.Chrome);
            if (v == 1 || d.basket)
            {
                var lp = H1 + fwd * 0.05f;
                sb.Sphere(lp, new Vector3(0.035f, 0.035f, 0.03f), Quaternion.identity, MatSlot.HeadLight, 8);
                res.headlights.Add(lp + fwd * 0.04f);
            }

            res.wheels.Add(Wheel(d, Af, R, ww, true, false, 0.1f));
            res.wheels.Add(Wheel(d, Ar, R, ww, false, true, 0.13f));

            float h = saddle.y;
            res.AddCollider(new Vector3(0f, (0.3f + h) * 0.5f, (zFA + zRA) * 0.5f), new Vector3(0.22f, h - 0.3f, zFA - zRA + R));
            res.centerOfMassHeight = R + 0.15f;
        }

        // ================================================================== TRICYCLE
        public static void BuildTricycle(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            float R = d.wheelRadius, Rr = R * d.rearWheelScale, ww = d.wheelWidth;
            Axles(d, out float zFA, out float zRA);
            var Af = new Vector3(0f, R, zFA);
            var Ar = new Vector3(0f, Rr, zRA);
            float track = d.width * 0.5f - ww * 0.5f;
            Vector3 up = AxisUp(68f);
            Vector3 H0 = Af + up * (R + 0.08f), H1 = H0 + up * 0.14f;
            Vector3 BB = new Vector3(0f, R - 0.04f, zFA - 0.55f);
            Vector3 seatDir = new Vector3(0f, Mathf.Sin(75f * Mathf.Deg2Rad), -Mathf.Cos(75f * Mathf.Deg2Rad));
            Vector3 S = BB + seatDir * 0.42f;
            Vector3 saddle = S + seatDir * 0.18f;
            float tr = 0.02f;

            mb.Cylinder(H0, H1, tr * 1.3f, MatSlot.Paint, 10);
            mb.Tube(new[] { H0 + up * 0.04f, Vector3.Lerp(H0, BB, 0.5f) + new Vector3(0f, -0.08f, 0f), BB }, tr * 1.1f, MatSlot.Paint, 8);
            mb.Cylinder(BB, S, tr, MatSlot.Paint, 8, false);
            mb.Tube(new[] { BB, new Vector3(0f, Rr + 0.06f, (BB.z + zRA) * 0.5f), Ar + new Vector3(0f, 0.06f, 0.02f) }, tr * 1.1f, MatSlot.Paint, 8);
            mb.Cylinder(S, Ar + new Vector3(0f, 0.07f, 0.06f), tr * 0.8f, MatSlot.Paint, 8, false);
            mb.Cylinder(Ar - X(track), Ar + X(track), 0.025f, MatSlot.Chrome, 8);
            mb.Block(Ar + new Vector3(0f, 0.05f, 0f), new Vector3(0.2f, 0.09f, 0.12f), 0.02f, MatSlot.Trim);
            mb.Cylinder(S, saddle - seatDir * 0.02f, 0.014f, MatSlot.Chrome, 8);
            mb.Block(saddle, new Vector3(0.24f, 0.07f, 0.25f), 0.03f, MatSlot.Seat, 0.85f);

            Crank(res, BB, 0.16f, 0.09f);
            Chain(mb, BB, 0.09f, Ar + X(0.0f), 0.045f);

            // rear basket / cargo box between the rear wheels
            float bw = Mathf.Max(0.3f, (track - ww * 0.5f - 0.03f) * 2f);
            if (d.variant == 1)
            {
                mb.Block(new Vector3(0f, Rr + 0.28f, zRA - 0.05f), new Vector3(bw, 0.4f, 0.55f), 0.03f, MatSlot.Accent);
                mb.Box(new Vector3(0f, Rr + 0.06f, zRA - 0.05f), new Vector3(bw, 0.03f, 0.55f), MatSlot.Trim);
            }
            else if (d.basket || d.rearRack) Basket(mb, new Vector3(0f, Rr + 0.24f, zRA - 0.05f), new Vector3(bw, 0.3f, 0.45f), MatSlot.Chrome);
            if (d.fenders)
                foreach (var s in Sides) mb.ArcBand(new Vector3(0f, Rr, zRA), s * track - ww * 0.5f - 0.02f, s * track + ww * 0.5f + 0.02f, Rr + 0.02f, Rr + 0.035f, 30f, 200f, MatSlot.Paint, 14);
            foreach (var s in Sides) mb.Box(new Vector3(s * (bw * 0.5f - 0.03f), Rr + 0.08f, zRA - 0.33f), new Vector3(0.06f, 0.04f, 0.01f), MatSlot.TailLight);

            res.SetSteerPivot(H0, up, Vector3.forward);
            var sb = res.steer;
            foreach (var s in Sides) sb.Cylinder(H0 + X(s * 0.05f), Af + X(s * 0.05f), 0.013f, MatSlot.Paint, 6);
            sb.Box(H0 - up * 0.02f, new Vector3(0.13f, 0.03f, 0.05f), MatSlot.Chrome);
            Vector3 barC = H1 + up * 0.12f;
            sb.Cylinder(H1, barC, 0.014f, MatSlot.Chrome, 8);
            sb.Tube(new[] { barC + new Vector3(-0.3f, 0.02f, -0.18f), barC + new Vector3(-0.2f, 0f, -0.02f), barC + new Vector3(0.2f, 0f, -0.02f), barC + new Vector3(0.3f, 0.02f, -0.18f) }, 0.012f, MatSlot.Chrome, 6);
            foreach (var s in Sides) sb.Cylinder(barC + new Vector3(s * 0.28f, 0.015f, -0.13f), barC + new Vector3(s * 0.32f, 0.025f, -0.22f), 0.017f, MatSlot.Trim, 8);
            if (d.fenders) sb.ArcBand(Af, -ww * 0.5f - 0.02f, ww * 0.5f + 0.02f, R + 0.02f, R + 0.035f, -5f, 140f, MatSlot.Paint, 14);
            if (d.basket && d.variant == 0) Basket(sb, H1 + Vector3.forward * 0.22f, new Vector3(0.34f, 0.22f, 0.26f), MatSlot.Chrome);
            var lp = H1 + Vector3.forward * 0.05f;
            sb.Sphere(lp, new Vector3(0.035f, 0.035f, 0.03f), Quaternion.identity, MatSlot.HeadLight, 8);
            res.headlights.Add(lp + Vector3.forward * 0.04f);

            res.wheels.Add(Wheel(d, Af, R, ww, true, false, 0.1f));
            foreach (var s in Sides)
            {
                var w = Wheel(d, new Vector3(s * track, Rr, zRA), Rr, ww, false, true, 0.1f);
                w.left = s < 0;
                res.wheels.Add(w);
            }
            res.AddCollider(new Vector3(0f, (0.3f + saddle.y) * 0.5f, (zFA + zRA) * 0.5f), new Vector3(track * 1.6f, saddle.y - 0.3f, zFA - zRA + R));
            res.centerOfMassHeight = R + 0.05f;
        }

        // ================================================================== MOPED / SCOOTER
        public static void BuildMoped(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            bool retro = d.variant == 1;
            float R = d.wheelRadius, Rr = R * d.rearWheelScale, ww = d.wheelWidth;
            Axles(d, out float zFA, out float zRA);
            var Af = new Vector3(0f, R, zFA);
            var Ar = new Vector3(0f, Rr, zRA);
            Vector3 up = AxisUp(64f);
            float hScale = Mathf.Clamp(d.height / 1.15f, 0.8f, 1.25f);
            Vector3 H0 = Af + up * (R + 0.24f) * hScale, H1 = H0 + up * 0.42f * hScale;

            // floorboard
            float fz0 = zRA + 0.32f, fz1 = zFA - 0.34f;
            float floorY = Mathf.Max(0.2f, R * 0.95f);
            mb.Block(new Vector3(0f, floorY - 0.05f, (fz0 + fz1) * 0.5f), new Vector3(0.34f, 0.12f, fz1 - fz0 + 0.1f), 0.04f, MatSlot.Paint);
            mb.Box(new Vector3(0f, floorY + 0.012f, (fz0 + fz1) * 0.5f), new Vector3(0.28f, 0.01f, fz1 - fz0 - 0.05f), MatSlot.Trim);

            // leg shield (static)
            Vector3 pb = new Vector3(0f, floorY - 0.08f, fz1 + 0.06f);
            Vector3 pt = H0 + up * 0.32f * hScale - new Vector3(0f, 0f, 0.05f);
            Slab(mb, pb, pt, retro ? 0.46f : 0.42f, 0.09f, 0.04f, MatSlot.Paint, 0.75f);

            // rear body over the rear wheel
            float bz0 = zRA - 0.34f, bz1 = fz0 + 0.12f;
            float bodyHalf = retro ? 0.21f : 0.17f;
            float topY = Mathf.Max(floorY + 0.36f, Rr * 2f + 0.18f) * hScale;
            var rb = new BodyShape
            {
                zB = bz0, zF = bz1, clearance = Rr + 0.12f,
                halfWidth = BodyShape.RoundedPlan(bz0, bz1, bodyHalf, bodyHalf * 0.6f, bodyHalf * 0.9f),
                topRadius = retro ? 0.12f : 0.07f, bottomRadius = retro ? 0.1f : 0.04f, endRiseFront = 0f, endRiseRear = 0.08f, topNarrow = 0.9f
            };
            rb.top.Add(bz0, topY - 0.08f).Add(bz0 + 0.2f, topY).Add(bz1 - 0.1f, topY - 0.02f).Add(bz1, topY - 0.08f);
            rb.Build(mb, MatSlot.Paint, bodyHalf * 0.6f, bodyHalf * 0.9f, 3);
            // connect rear body down to the floor
            mb.Block(new Vector3(0f, (floorY + topY) * 0.5f - 0.05f, bz1 - 0.05f), new Vector3(bodyHalf * 1.6f, topY - floorY, 0.16f), 0.05f, MatSlot.Paint);
            // seat
            mb.Block(new Vector3(0f, topY + 0.05f, (bz0 + bz1) * 0.5f + 0.06f), new Vector3(0.3f, 0.1f, (bz1 - bz0) * 0.78f), 0.045f, MatSlot.Seat, 0.85f);
            if (retro) mb.Box(new Vector3(0f, topY - 0.06f, (bz0 + bz1) * 0.5f), new Vector3(bodyHalf * 2.02f, 0.015f, (bz1 - bz0) * 0.7f), MatSlot.Chrome);

            // engine + swingarm (left), exhaust (right)
            mb.Block(new Vector3(-0.09f, Rr + 0.02f, zRA + 0.22f), new Vector3(0.1f, 0.2f, 0.5f), 0.04f, MatSlot.Trim);
            var ex0 = new Vector3(0.07f, Rr - 0.05f, zRA + 0.4f);
            mb.Tube(new[] { ex0, ex0 + new Vector3(0.07f, -0.02f, -0.2f), new Vector3(0.15f, Rr + 0.05f, zRA + 0.05f) }, 0.022f, MatSlot.Chrome, 8);
            mb.Cylinder(new Vector3(0.15f, Rr + 0.05f, zRA + 0.08f), new Vector3(0.16f, Rr + 0.1f, zRA - 0.25f), 0.045f, MatSlot.Chrome, 10);
            mb.Block(new Vector3(0f, topY - 0.06f, bz0 + 0.01f), new Vector3(0.16f, 0.07f, 0.06f), 0.02f, MatSlot.TailLight);
            if (d.fenders) mb.ArcBand(Ar, -ww * 0.5f - 0.02f, ww * 0.5f + 0.02f, Rr + 0.03f, Rr + 0.05f, 150f, 215f, MatSlot.Trim, 8);
            if (d.rearRack)
            {
                mb.Box(new Vector3(0f, topY + 0.06f, bz0 + 0.05f), new Vector3(0.26f, 0.015f, 0.28f), MatSlot.Chrome);
                mb.Box(new Vector3(0f, topY + 0.02f, bz0 + 0.18f), new Vector3(0.24f, 0.06f, 0.02f), MatSlot.Chrome);
            }
            if (d.basket) Basket(mb, pt + new Vector3(0f, -0.25f, 0.12f), new Vector3(0.3f, 0.2f, 0.18f), MatSlot.Chrome);

            // steering
            res.SetSteerPivot(H0, up, Vector3.forward);
            var sb = res.steer;
            sb.Cylinder(H0 - up * 0.05f, H1, 0.024f, MatSlot.Trim, 8);
            foreach (var s in Sides) sb.Beam(H0 + X(s * 0.06f), Af + X(s * (ww * 0.5f + 0.03f)), 0.035f, 0.04f, MatSlot.Trim);
            sb.ArcBand(Af, -ww * 0.5f - 0.03f, ww * 0.5f + 0.03f, R + 0.03f, R + 0.07f, retro ? -10f : 10f, retro ? 150f : 125f, MatSlot.Paint, 12);
            Vector3 barC = H1 + up * 0.03f;
            var fwd = Vector3.forward;
            sb.Block(barC, new Vector3(retro ? 0.3f : 0.5f, 0.11f, 0.2f), 0.045f, Quaternion.LookRotation(fwd, up), MatSlot.Paint, 0.9f);
            foreach (var s in Sides)
            {
                sb.Cylinder(barC + X(s * 0.2f) - fwd * 0.04f, barC + X(s * 0.37f) - fwd * 0.08f, 0.012f, MatSlot.Chrome, 6);
                sb.Cylinder(barC + X(s * 0.27f) - fwd * 0.055f, barC + X(s * 0.38f) - fwd * 0.08f, 0.02f, MatSlot.Trim, 8);
                if (d.mirrors)
                {
                    var head = barC + new Vector3(s * 0.26f, 0.25f, -0.04f);
                    sb.Cylinder(barC + new Vector3(s * 0.2f, 0.04f, 0f), head, 0.008f, MatSlot.Chrome, 5);
                    sb.Sphere(head, new Vector3(0.055f, 0.045f, 0.015f), Quaternion.identity, MatSlot.Chrome, 8);
                }
            }
            Vector3 lp;
            if (retro)
            {
                lp = barC + fwd * 0.13f;
                sb.Cylinder(lp - fwd * 0.05f, lp, 0.075f, MatSlot.Chrome, 12);
                sb.Sphere(lp, new Vector3(0.068f, 0.068f, 0.025f), Quaternion.identity, MatSlot.HeadLight, 10);
            }
            else
            {
                lp = barC + fwd * 0.1f;
                sb.Block(lp, new Vector3(0.16f, 0.06f, 0.04f), 0.02f, MatSlot.HeadLight);
            }
            res.headlights.Add(lp + fwd * 0.04f);
            if (d.windscreen) Slab(sb, barC + fwd * 0.06f + up * 0.05f, barC + up * 0.42f + fwd * 0.02f, 0.4f, 0.008f, 0.004f, MatSlot.Glass, 0.85f);
            // front cover (tunnel) around the steering head
            mb.Block(H0 + up * 0.2f + fwd * 0.02f, new Vector3(0.17f, 0.32f, 0.16f), 0.06f, Quaternion.LookRotation(fwd, up), MatSlot.Paint);

            res.wheels.Add(Wheel(d, Af, R, ww, true, false));
            res.wheels.Add(Wheel(d, Ar, Rr, ww * 1.05f, false, true));
            res.AddCollider(new Vector3(0f, (floorY - 0.1f + topY) * 0.5f, (zFA + zRA) * 0.5f), new Vector3(0.34f, topY - floorY + 0.1f, zFA - zRA + R));
            res.centerOfMassHeight = floorY;
        }

        // ================================================================== MOTORCYCLE
        public static void BuildMotorcycle(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            int v = d.variant; // 0 standard, 1 sport, 2 cruiser, 3 dirt
            float R = d.wheelRadius * (v == 3 ? 1.06f : 1f), Rr = d.wheelRadius * d.rearWheelScale * (v == 3 ? 0.97f : 1f);
            float ww = d.wheelWidth, wwR = ww * (v == 3 ? 1.15f : 1.35f);
            Axles(d, out float zFA, out float zRA);
            var Af = new Vector3(0f, R, zFA);
            var Ar = new Vector3(0f, Rr, zRA);
            float hScale = Mathf.Clamp(d.height / 1.15f, 0.8f, 1.3f);
            float headAngle = v == 1 ? 66f : v == 2 ? 58f : v == 3 ? 63f : 64f;
            Vector3 up = AxisUp(headAngle);
            float forkLen = (R + (v == 2 ? 0.55f : v == 3 ? 0.55f : v == 1 ? 0.36f : 0.42f)) * hScale;
            Vector3 H0 = Af + up * forkLen, H1 = H0 + up * 0.17f;
            Vector3 fwd = Vector3.forward;
            float wbLen = zFA - zRA;
            Vector3 P = new Vector3(0f, Rr + (v == 3 ? 0.18f : 0.1f), zRA + 0.55f * wbLen / 1.43f);
            Vector3 E = new Vector3(0f, Rr + (v == 3 ? 0.2f : 0.06f), P.z + 0.3f);

            // tank / seat line
            float tankY = H1.y - (v == 2 ? 0.12f : v == 1 ? 0.06f : 0.04f);
            Vector3 T = new Vector3(0f, tankY, H1.z - (v == 2 ? 0.3f : 0.3f));
            float seatY = v == 2 ? tankY - 0.2f : v == 1 ? tankY + 0.0f : v == 3 ? tankY + 0.02f : tankY - 0.06f;
            MatSlot frame = v == 0 ? MatSlot.Accent : MatSlot.Trim;

            // ---- frame
            mb.Cylinder(H0, H1, 0.035f, frame, 10);
            mb.Tube(new[] { H1 - up * 0.02f, new Vector3(0f, seatY - 0.05f, T.z - 0.25f), P + new Vector3(0f, 0.1f, 0f) }, 0.025f, frame, 8);
            mb.Tube(new[] { H0, E + new Vector3(0f, -0.05f, 0.27f), E + new Vector3(0f, -0.2f, 0.05f), P }, 0.022f, frame, 8);
            Vector3 tailEnd = new Vector3(0f, seatY + (v == 1 ? 0.12f : 0.0f), zRA - (v == 2 ? 0.05f : 0.12f));
            foreach (var s in Sides)
            {
                mb.Cylinder(new Vector3(s * 0.08f, seatY - 0.08f, T.z - 0.3f), tailEnd + new Vector3(s * 0.07f, -0.08f, 0.15f), 0.014f, frame, 6, false);
                mb.Beam(P + X(s * 0.09f), Ar + X(s * 0.09f), 0.035f, 0.05f, v == 2 ? MatSlot.Chrome : MatSlot.Trim);
                // shocks
                mb.Cylinder(Ar + new Vector3(s * 0.11f, 0.06f, 0.08f), new Vector3(s * 0.11f, seatY - 0.08f, zRA + 0.32f), 0.025f, v == 1 ? MatSlot.Accent : MatSlot.Chrome, 8);
                // footpegs
                mb.Cylinder(new Vector3(s * 0.12f, E.y - 0.1f, E.z - 0.22f + (v == 2 ? 0.45f : 0f)), new Vector3(s * 0.22f, E.y - 0.1f, E.z - 0.22f + (v == 2 ? 0.45f : 0f)), 0.016f, MatSlot.Trim, 6);
            }
            mb.Cylinder(Ar - X(0.1f), Ar + X(0.1f), 0.016f, MatSlot.Chrome, 6);

            // ---- engine
            mb.Block(E, new Vector3(0.3f, 0.3f, 0.42f), 0.06f, MatSlot.Trim);
            if (v == 2)
            {
                foreach (var a in new[] { -28f, 28f })
                {
                    var dir = Quaternion.Euler(-a, 0f, 0f) * Vector3.up;
                    var c0 = E + new Vector3(0f, 0.12f, a > 0 ? 0.08f : -0.08f);
                    mb.Cylinder(c0, c0 + dir * 0.24f, 0.075f, MatSlot.Chrome, 12);
                    for (int i = 1; i < 5; i++) mb.Cylinder(c0 + dir * (0.04f * i), c0 + dir * (0.04f * i + 0.012f), 0.09f, MatSlot.Chrome, 12);
                }
            }
            else
            {
                var dir = Quaternion.Euler(v == 3 ? 15f : 25f, 0f, 0f) * Vector3.up;
                var c0 = E + new Vector3(0f, 0.12f, 0.08f);
                float cw = v == 3 ? 0.13f : 0.26f;
                mb.Block(c0 + dir * 0.12f, new Vector3(cw, 0.24f, 0.17f), 0.03f, Quaternion.LookRotation(Vector3.Cross(Vector3.right, dir), dir), MatSlot.Rim);
                for (int i = 0; i < 4; i++) mb.Block(c0 + dir * (0.04f + i * 0.045f), new Vector3(cw + 0.04f, 0.012f, 0.19f), 0.004f, Quaternion.LookRotation(Vector3.Cross(Vector3.right, dir), dir), MatSlot.Chrome);
            }
            mb.Cylinder(E + new Vector3(-0.15f, -0.05f, 0.0f), E + new Vector3(-0.19f, -0.05f, 0.0f), 0.1f, MatSlot.Chrome, 12); // clutch cover

            // ---- exhaust
            foreach (var s in d.dualExhaust ? Sides : new[] { 1f })
            {
                var e0 = E + new Vector3(s * 0.05f, 0.05f, 0.2f);
                if (v == 1)
                {
                    mb.Tube(new[] { e0, e0 + new Vector3(s * 0.04f, -0.22f, 0.05f), new Vector3(s * 0.08f, E.y - 0.18f, E.z - 0.2f), new Vector3(s * 0.12f, E.y - 0.12f, P.z - 0.05f) }, 0.025f, MatSlot.Chrome, 8);
                    mb.Cylinder(new Vector3(s * 0.12f, E.y - 0.12f, P.z - 0.05f), new Vector3(s * 0.14f, seatY - 0.05f, zRA + 0.05f), 0.055f, MatSlot.Chrome, 10);
                }
                else if (v == 3)
                {
                    mb.Tube(new[] { e0 + new Vector3(0f, 0.1f, 0f), e0 + new Vector3(s * 0.1f, 0.12f, -0.15f), new Vector3(s * 0.14f, seatY - 0.12f, P.z - 0.05f) }, 0.025f, MatSlot.Chrome, 8);
                    mb.Cylinder(new Vector3(s * 0.14f, seatY - 0.12f, P.z - 0.05f), new Vector3(s * 0.14f, seatY - 0.06f, zRA - 0.02f), 0.05f, MatSlot.Trim, 10);
                }
                else
                {
                    var low = new Vector3(s * 0.14f, Rr - 0.05f, E.z - 0.1f);
                    mb.Tube(new[] { e0, e0 + new Vector3(s * 0.08f, -0.2f, 0.06f), low }, 0.025f, MatSlot.Chrome, 8);
                    mb.Cylinder(low, new Vector3(s * 0.16f, Rr + (v == 2 ? -0.02f : 0.06f), zRA - (v == 2 ? 0.2f : 0.05f)), 0.05f, MatSlot.Chrome, 10, true, 0.06f);
                }
            }

            // ---- tank, seat, side covers, tail
            if (v == 3)
            {
                mb.Block(T + new Vector3(0f, -0.02f, 0.02f), new Vector3(0.24f, 0.2f, 0.36f), 0.07f, MatSlot.Paint, 0.8f);
                foreach (var s in Sides) mb.Block(T + new Vector3(s * 0.13f, -0.08f, 0.08f), new Vector3(0.03f, 0.2f, 0.3f), 0.015f, MatSlot.Accent);
                mb.Block(new Vector3(0f, seatY + 0.04f, (T.z + zRA) * 0.5f - 0.05f), new Vector3(0.2f, 0.08f, T.z - zRA + 0.05f), 0.035f, MatSlot.Seat);
                mb.Block(new Vector3(0f, seatY - 0.02f, zRA - 0.1f), new Vector3(0.18f, 0.03f, 0.45f), 0.01f, Quaternion.Euler(-12f, 0f, 0f), MatSlot.Paint);
                foreach (var s in Sides) mb.Block(new Vector3(s * 0.13f, seatY - 0.1f, P.z - 0.05f), new Vector3(0.03f, 0.16f, 0.35f), 0.01f, MatSlot.Accent);
            }
            else
            {
                float tankLen = v == 2 ? 0.48f : 0.52f;
                mb.Block(T, new Vector3(v == 2 ? 0.27f : 0.32f, 0.2f, tankLen), 0.09f, MatSlot.Paint, 0.8f);
                if (v == 2) mb.Box(T + new Vector3(0f, 0.1f, 0f), new Vector3(0.05f, 0.01f, tankLen * 0.8f), MatSlot.Chrome);
                float seatLen = v == 2 ? 0.5f : 0.58f;
                Vector3 seatC = new Vector3(0f, seatY + 0.04f, T.z - tankLen * 0.5f - seatLen * 0.5f + 0.06f);
                mb.Block(seatC, new Vector3(v == 2 ? 0.34f : 0.27f, 0.1f, seatLen), 0.045f, MatSlot.Seat, 0.85f);
                foreach (var s in Sides) mb.Block(new Vector3(s * 0.12f, seatY - 0.1f, seatC.z + 0.05f), new Vector3(0.05f, 0.16f, 0.32f), 0.03f, MatSlot.Paint);
                if (v == 1)
                {
                    // high, pointy tail
                    Slab(mb, seatC + new Vector3(0f, -0.02f, -seatLen * 0.45f), tailEnd + new Vector3(0f, 0.02f, -0.05f), 0.25f, 0.14f, 0.05f, MatSlot.Paint, 0.7f);
                }
                else mb.Block(new Vector3(0f, seatY - 0.01f, seatC.z - seatLen * 0.5f - 0.1f), new Vector3(0.22f, 0.1f, 0.28f), 0.04f, MatSlot.Paint, 0.85f);
            }
            float tailZ = v == 1 ? tailEnd.z - 0.08f : (v == 3 ? zRA - 0.33f : zRA - 0.2f);
            float tailY = v == 1 ? tailEnd.y + 0.02f : seatY - 0.04f;
            mb.Block(new Vector3(0f, tailY, tailZ), new Vector3(0.12f, 0.05f, 0.04f), 0.015f, MatSlot.TailLight);
            if (d.fenders || v == 2)
                mb.ArcBand(Ar, -wwR * 0.5f - 0.03f, wwR * 0.5f + 0.03f, Rr + 0.03f, Rr + (v == 2 ? 0.07f : 0.05f), v == 2 ? 60f : 110f, v == 2 ? 215f : 200f, v == 2 ? MatSlot.Paint : MatSlot.Trim, 12);
            if (d.rearRack) mb.Box(new Vector3(0f, seatY + 0.07f, zRA - 0.05f), new Vector3(0.24f, 0.015f, 0.3f), MatSlot.Chrome);
            if (v == 1)
                foreach (var s in Sides)
                    Slab(mb, E + new Vector3(s * 0.15f, -0.08f, 0.22f), T + new Vector3(s * 0.13f, -0.1f, 0.12f), 0.035f, 0.3f, 0.015f, MatSlot.Paint, 1f);

            // ---- steering assembly
            res.SetSteerPivot(H0, up, fwd);
            var sb = res.steer;
            float fx = 0.09f;
            foreach (var s in Sides)
            {
                Vector3 b = Af + X(s * fx);
                sb.Cylinder(H1 + X(s * fx), b + up * 0.3f, v == 2 ? 0.024f : 0.021f, MatSlot.Chrome, 8);
                sb.Cylinder(b + up * 0.38f, b, 0.03f, v == 3 ? MatSlot.Accent : MatSlot.Trim, 8);
            }
            sb.Block(H0, new Vector3(0.26f, 0.04f, 0.08f), 0.015f, Quaternion.LookRotation(fwd, up), MatSlot.Trim);
            sb.Block(H1, new Vector3(0.26f, 0.04f, 0.08f), 0.015f, Quaternion.LookRotation(fwd, up), MatSlot.Trim);
            Vector3 barC = H1 + up * 0.05f;
            List<Vector3> bar;
            if (v == 1) bar = new List<Vector3> { H1 + new Vector3(-0.3f, -0.06f, -0.08f), H1 + new Vector3(-0.1f, -0.03f, 0f), H1 + new Vector3(0.1f, -0.03f, 0f), H1 + new Vector3(0.3f, -0.06f, -0.08f) };
            else if (v == 2) bar = new List<Vector3> { barC + new Vector3(-0.42f, 0.25f, -0.25f), barC + new Vector3(-0.38f, 0.1f, -0.05f), barC + new Vector3(-0.12f, 0f, 0.02f), barC + new Vector3(0.12f, 0f, 0.02f), barC + new Vector3(0.38f, 0.1f, -0.05f), barC + new Vector3(0.42f, 0.25f, -0.25f) };
            else if (v == 3) bar = new List<Vector3> { barC + new Vector3(-0.42f, 0.08f, -0.05f), barC + new Vector3(-0.12f, 0.05f, 0f), barC + new Vector3(0.12f, 0.05f, 0f), barC + new Vector3(0.42f, 0.08f, -0.05f) };
            else bar = new List<Vector3> { barC + new Vector3(-0.36f, 0.06f, -0.12f), barC + new Vector3(-0.12f, 0.03f, 0f), barC + new Vector3(0.12f, 0.03f, 0f), barC + new Vector3(0.36f, 0.06f, -0.12f) };
            sb.Tube(bar, 0.012f, v == 2 ? MatSlot.Chrome : MatSlot.Trim, 6);
            if (v != 1) sb.Cylinder(H1, barC + new Vector3(0f, 0.03f, 0f), 0.02f, MatSlot.Trim, 8);
            foreach (int end in new[] { 0, bar.Count - 1 })
            {
                int nb = end == 0 ? 1 : bar.Count - 2;
                Vector3 dir = (bar[end] - bar[nb]).normalized;
                sb.Cylinder(bar[end] - dir * 0.1f, bar[end] + dir * 0.02f, 0.02f, MatSlot.Trim, 8);
                if (d.mirrors)
                {
                    var mBase = bar[end] - dir * 0.12f;
                    var head = mBase + new Vector3(Mathf.Sign(bar[end].x) * 0.08f, 0.22f, -0.02f);
                    sb.Cylinder(mBase, head, 0.007f, MatSlot.Chrome, 5);
                    sb.Sphere(head, new Vector3(0.06f, 0.045f, 0.015f), Quaternion.identity, MatSlot.Trim, 8);
                }
            }

            Vector3 lp;
            if (v == 1)
            {
                // front fairing with twin lights and screen
                Vector3 fc = H0 + up * 0.12f + fwd * 0.16f;
                sb.Block(fc, new Vector3(0.42f, 0.36f, 0.3f), 0.1f, Quaternion.LookRotation(fwd, up), MatSlot.Paint, 0.75f);
                lp = fc + fwd * 0.15f - up * 0.04f;
                foreach (var s in Sides) sb.Block(lp + X(s * 0.08f), new Vector3(0.11f, 0.05f, 0.04f), 0.015f, MatSlot.HeadLight);
                Slab(sb, fc + up * 0.12f + fwd * 0.08f, fc + up * 0.34f - fwd * 0.06f, 0.3f, 0.008f, 0.004f, MatSlot.Glass, 0.8f);
            }
            else if (v == 3)
            {
                // number plate with small light
                Vector3 pc = H0 + fwd * 0.12f + up * 0.02f;
                Slab(sb, pc - up * 0.12f, pc + up * 0.14f, 0.26f, 0.02f, 0.01f, MatSlot.Accent, 0.85f);
                lp = pc + fwd * 0.02f;
                sb.Block(lp, new Vector3(0.1f, 0.06f, 0.02f), 0.01f, MatSlot.HeadLight);
            }
            else
            {
                lp = H0 + fwd * 0.17f + up * 0.02f;
                sb.Cylinder(lp - fwd * 0.12f, lp - fwd * 0.005f, v == 2 ? 0.1f : 0.09f, MatSlot.Chrome, 14, true, v == 2 ? 0.105f : 0.095f);
                sb.Sphere(lp, new Vector3(0.09f, 0.09f, 0.03f), Quaternion.identity, MatSlot.HeadLight, 12);
                if (d.windscreen) Slab(sb, lp + up * 0.1f, lp + up * 0.48f - fwd * 0.07f, 0.4f, 0.008f, 0.004f, MatSlot.Glass, 0.8f);
            }
            res.headlights.Add(lp + fwd * 0.05f);
            if (v == 3) sb.Block(Af + new Vector3(0f, R + 0.09f, 0.08f), new Vector3(0.14f, 0.025f, 0.6f), 0.01f, Quaternion.Euler(-8f, 0f, 0f), MatSlot.Paint);
            else sb.ArcBand(Af, -ww * 0.5f - 0.03f, ww * 0.5f + 0.03f, R + 0.025f, R + (v == 2 ? 0.07f : 0.045f), v == 2 ? -20f : 15f, v == 2 ? 160f : 130f, MatSlot.Paint, 12);

            res.wheels.Add(Wheel(d, Af, R, ww, true, false));
            res.wheels.Add(Wheel(d, Ar, Rr, wwR, false, true));
            res.AddCollider(new Vector3(0f, (0.3f + seatY) * 0.5f + 0.03f, (zFA + zRA) * 0.5f), new Vector3(0.34f, seatY - 0.24f, zFA - zRA + R * 1.2f));
            res.centerOfMassHeight = E.y;
        }
    }
}
