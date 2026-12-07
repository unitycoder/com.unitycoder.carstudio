using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Builds open-frame vehicles: go-kart, dune buggy and tuk-tuk (auto rickshaw).</summary>
    public static class OpenVehicleBuilder
    {
        static readonly float[] Sides = { -1f, 1f };

        static void Axles(VehicleDefinition d, out float zFA, out float zRA)
        {
            float L = d.length, wb = L * d.wheelbase;
            zFA = L * 0.5f - (L - wb) * d.frontOverhang;
            zRA = zFA - wb;
        }

        // ================================================================== KART
        public static void BuildKart(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            float L = d.length, W = d.width, R = d.wheelRadius, Rr = R * d.rearWheelScale, ww = d.wheelWidth;
            float zF = L * 0.5f, zB = -L * 0.5f;
            Axles(d, out float zFA, out float zRA);
            float track = W * 0.5f - ww * 0.5f;
            float fy = Mathf.Max(0.05f, d.groundClearance + 0.02f);
            float innerWheel = track - ww * 0.5f;

            // chassis frame + floor tray
            float fx = Mathf.Min(0.3f, innerWheel - 0.12f);
            mb.Tube(new[]
            {
                new Vector3(-fx * 0.7f, fy, zFA + 0.1f), new Vector3(-fx, fy, zFA - 0.15f), new Vector3(-fx, fy, zRA - 0.08f),
                new Vector3(fx, fy, zRA - 0.08f), new Vector3(fx, fy, zFA - 0.15f), new Vector3(fx * 0.7f, fy, zFA + 0.1f),
                new Vector3(-fx * 0.7f, fy, zFA + 0.1f)
            }, 0.016f, MatSlot.Chrome, 6);
            mb.Box(new Vector3(0f, fy - 0.005f, (zFA + zRA) * 0.5f - 0.05f), new Vector3(fx * 1.8f, 0.012f, zFA - zRA - 0.15f), MatSlot.Trim);

            // axles
            mb.Cylinder(new Vector3(-track, Rr, zRA), new Vector3(track, Rr, zRA), 0.022f, MatSlot.Chrome, 8);
            foreach (var s in Sides)
            {
                mb.Beam(new Vector3(s * fx, fy, zFA), new Vector3(s * (track - ww * 0.3f), R, zFA), 0.03f, 0.03f, MatSlot.Trim);
                mb.Beam(new Vector3(s * fx, fy, zRA), new Vector3(s * fx, Rr, zRA), 0.03f, 0.03f, MatSlot.Trim);
            }

            // side pods
            float pz0 = zRA + Rr + 0.07f, pz1 = zFA - R - 0.07f;
            float podIn = fx - 0.02f, podOut = innerWheel - 0.03f;
            if (pz1 > pz0 && podOut > podIn)
                foreach (var s in Sides)
                    mb.Block(new Vector3(s * (podIn + podOut) * 0.5f, fy + 0.08f, (pz0 + pz1) * 0.5f), new Vector3(podOut - podIn, 0.13f, pz1 - pz0), 0.045f, MatSlot.Paint, 0.85f);

            // nose + number panel
            float nz0 = zFA - 0.3f;
            mb.Block(new Vector3(0f, fy + 0.07f, (nz0 + zF) * 0.5f), new Vector3(Mathf.Min(W * 0.55f, innerWheel * 1.9f), 0.14f, zF - nz0), 0.06f, MatSlot.Paint, 0.7f);
            mb.Block(new Vector3(0f, fy + 0.2f, zFA - 0.22f), new Vector3(0.42f, 0.24f, 0.05f), 0.03f, Quaternion.Euler(-28f, 0f, 0f), MatSlot.Accent);
            mb.Sphere(new Vector3(0f, fy + 0.22f, zFA - 0.19f), new Vector3(0.07f, 0.07f, 0.02f), Quaternion.Euler(-28f, 0f, 0f), MatSlot.Paint, 10);

            // seat
            float sz = zRA + 0.3f;
            mb.Block(new Vector3(0f, fy + 0.06f, sz), new Vector3(0.38f, 0.08f, 0.36f), 0.03f, MatSlot.Seat);
            mb.Block(new Vector3(0f, fy + 0.27f, sz - 0.2f), new Vector3(0.38f, 0.42f, 0.07f), 0.03f, Quaternion.Euler(-16f, 0f, 0f), MatSlot.Seat);
            foreach (var s in Sides) mb.Block(new Vector3(s * 0.2f, fy + 0.15f, sz - 0.03f), new Vector3(0.04f, 0.2f, 0.34f), 0.015f, MatSlot.Seat);

            // steering column + wheel (rotates)
            var colBase = new Vector3(0f, fy + 0.03f, zFA - 0.08f);
            var colTop = new Vector3(0f, fy + 0.36f, sz + 0.45f);
            mb.Cylinder(colBase, colTop, 0.014f, MatSlot.Trim, 6);
            Vector3 axis = (colTop - colBase).normalized;
            res.SetSteerPivot(colTop, -axis, Vector3.up);
            SteeringWheel(res, colTop, 0.15f);

            // engine + exhaust on the right of the seat
            var eng = new Vector3(Mathf.Min(0.33f, innerWheel - 0.12f), fy + 0.13f, zRA + 0.08f);
            mb.Block(eng, new Vector3(0.2f, 0.22f, 0.24f), 0.03f, MatSlot.Trim);
            mb.Cylinder(eng + new Vector3(0f, 0.1f, 0f), eng + new Vector3(0f, 0.22f, 0.04f), 0.06f, MatSlot.Chrome, 10);
            mb.Tube(new[] { eng + new Vector3(-0.08f, 0.05f, -0.1f), eng + new Vector3(-0.1f, 0.08f, -0.25f), new Vector3(eng.x - 0.1f, fy + 0.15f, zB + 0.12f) }, 0.025f, MatSlot.Chrome, 8);

            // bumpers
            mb.Block(new Vector3(0f, Rr * 0.85f, zB + 0.07f), new Vector3(W * 0.95f, 0.12f, 0.14f), 0.04f, MatSlot.Accent);
            mb.Tube(new[] { new Vector3(-fx * 0.6f, fy, zFA + 0.05f), new Vector3(-fx * 0.6f, fy + 0.05f, zF - 0.03f), new Vector3(fx * 0.6f, fy + 0.05f, zF - 0.03f), new Vector3(fx * 0.6f, fy, zFA + 0.05f) }, 0.016f, MatSlot.Chrome, 6);

            CarBodyBuilder.AddFourWheels(d, res, zFA, zRA, R, Rr, W * 0.5f);
            foreach (var w in res.wheels) { w.drive = !w.steer; }
            res.AddCollider(new Vector3(0f, fy + 0.12f, 0f), new Vector3(W * 0.7f, 0.25f, L * 0.95f));
            res.centerOfMassHeight = fy + 0.05f;
        }

        internal static void SteeringWheel(VehicleBuildResult res, Vector3 center, float radius)
        {
            var sb = res.steer;
            // torus around the steering axis (local up of the pivot)
            var prof = new List<Vector2>();
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                prof.Add(new Vector2(Mathf.Cos(a) * 0.016f, radius + Mathf.Sin(a) * 0.016f));
            }
            Quaternion toUp = res.steerRotation * Quaternion.Euler(0f, 0f, 90f); // local X -> pivot up
            sb.Lathe(prof, true, center, toUp, MatSlot.Trim, 20);
            Vector3 right = res.steerRotation * Vector3.right, fwd = res.steerRotation * Vector3.forward;
            sb.Beam(center - right * radius, center + right * radius, 0.025f, 0.02f, MatSlot.Trim);
            sb.Beam(center, center - fwd * radius, 0.025f, 0.02f, MatSlot.Trim);
            sb.Cylinder(center - res.steerRotation * Vector3.up * 0.01f, center + res.steerRotation * Vector3.up * 0.03f, 0.04f, MatSlot.Trim, 10);
        }

        // ================================================================== BUGGY
        public static void BuildBuggy(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            float L = d.length, W = d.width, H = d.height, R = d.wheelRadius, Rr = R * d.rearWheelScale, ww = d.wheelWidth;
            float zF = L * 0.5f, zB = -L * 0.5f;
            Axles(d, out float zFA, out float zRA);
            float track = W * 0.5f - ww * 0.5f;
            float tubW = Mathf.Max(0.35f, track - ww * 0.5f - 0.12f);
            float cl = d.groundClearance;
            float topMid = cl + Mathf.Max(0.42f, H * 0.3f);

            var tub = new BodyShape
            {
                zB = zB + 0.15f, zF = zF, clearance = cl,
                halfWidth = BodyShape.RoundedPlan(zB + 0.15f, zF, tubW, tubW * Mathf.Lerp(0.2f, 0.7f, d.planRounding), tubW * 0.25f),
                topRadius = Mathf.Lerp(0.04f, 0.14f, d.bodyRoundness), bottomRadius = 0.04f, endRiseFront = 0.18f, endRiseRear = 0.1f, topNarrow = 0.95f,
            };
            tub.top.Add(zB + 0.15f, topMid + 0.05f).Add(zRA + 0.25f, topMid + 0.08f).Add(zFA - 0.35f, topMid - 0.02f).Add(zF, cl + 0.22f);
            tub.Build(mb, MatSlot.Paint, tubW * 0.5f, tubW * 0.25f);

            // seats
            float seatZ = (zFA + zRA) * 0.5f - 0.15f;
            foreach (var s in Sides)
            {
                mb.Block(new Vector3(s * 0.26f, topMid - 0.12f, seatZ), new Vector3(0.42f, 0.1f, 0.45f), 0.04f, MatSlot.Seat);
                mb.Block(new Vector3(s * 0.26f, topMid + 0.18f, seatZ - 0.25f), new Vector3(0.42f, 0.55f, 0.09f), 0.04f, Quaternion.Euler(-12f, 0f, 0f), MatSlot.Seat);
            }

            // roll cage
            MatSlot cage = d.variant == 0 ? MatSlot.Accent : MatSlot.Trim;
            float rcR = 0.032f;
            float hoopZ = seatZ - 0.42f, frontZ = seatZ + 0.6f;
            float roofY = Mathf.Max(H - rcR, topMid + 0.75f);
            float bx = tubW * 0.92f, tx = tubW * 0.72f;
            var rearTopL = new Vector3(-tx, roofY, hoopZ - 0.05f); var rearTopR = new Vector3(tx, roofY, hoopZ - 0.05f);
            var frontTopL = new Vector3(-tx, roofY, frontZ - 0.55f); var frontTopR = new Vector3(tx, roofY, frontZ - 0.55f);
            float yR = tub.Top(hoopZ) - 0.02f, yF = tub.Top(frontZ) - 0.02f;
            mb.Tube(new[] { new Vector3(-bx, yR, hoopZ), rearTopL, rearTopR, new Vector3(bx, yR, hoopZ) }, rcR, cage);
            mb.Tube(new[] { new Vector3(-bx, yF, frontZ), frontTopL, frontTopR, new Vector3(bx, yF, frontZ) }, rcR, cage);
            mb.Cylinder(rearTopL, frontTopL, rcR, cage, 8, false);
            mb.Cylinder(rearTopR, frontTopR, rcR, cage, 8, false);
            mb.Cylinder(new Vector3(-bx, yR, hoopZ), rearTopR, rcR * 0.8f, cage, 8, false); // diagonal
            float backZ = zB + 0.35f, yBack = tub.Top(backZ);
            foreach (var s in Sides)
            {
                mb.Cylinder(new Vector3(s * tx, roofY, hoopZ - 0.05f), new Vector3(s * tubW * 0.6f, yBack, backZ), rcR * 0.85f, cage, 8, false);
                mb.Cylinder(new Vector3(s * bx, yR + 0.25f, hoopZ), new Vector3(s * bx, yF + 0.25f, frontZ - 0.1f), rcR * 0.8f, cage, 8, false); // side bar
            }
            if (d.variant == 1) mb.Box(new Vector3(0f, roofY + 0.02f, (hoopZ + frontZ - 0.6f) * 0.5f), new Vector3(tx * 2f + 0.08f, 0.03f, frontZ - 0.55f - hoopZ + 0.1f), MatSlot.Paint);

            // engine
            var eng = new Vector3(0f, tub.Top(zB + 0.5f) + 0.12f, zB + 0.5f);
            mb.Block(eng, new Vector3(0.6f, 0.32f, 0.45f), 0.05f, MatSlot.Trim);
            foreach (var s in Sides)
            {
                mb.Cylinder(eng + new Vector3(s * 0.17f, 0.12f, 0.05f), eng + new Vector3(s * 0.2f, 0.3f, 0.05f), 0.08f, MatSlot.Chrome, 10);
                if (d.dualExhaust || s > 0)
                    mb.Tube(new[] { eng + new Vector3(s * 0.25f, 0f, -0.1f), eng + new Vector3(s * 0.32f, 0.15f, -0.35f), new Vector3(s * 0.32f, eng.y + 0.35f, zB - 0.02f) }, 0.035f, MatSlot.Chrome, 8);
            }

            // suspension arms + shocks
            foreach (var az in new[] { zFA, zRA })
            {
                float rad = az == zFA ? R : Rr;
                foreach (var s in Sides)
                {
                    var hub = new Vector3(s * (track - ww * 0.35f), rad, az);
                    mb.Beam(new Vector3(s * tubW * 0.9f, cl + 0.08f, az - 0.15f), hub, 0.04f, 0.035f, MatSlot.Trim);
                    mb.Beam(new Vector3(s * tubW * 0.9f, cl + 0.08f, az + 0.15f), hub, 0.04f, 0.035f, MatSlot.Trim);
                    mb.Cylinder(new Vector3(s * tubW * 0.85f, tub.Top(az) - 0.05f, az), hub + Vector3.up * 0.05f, 0.03f, MatSlot.Chrome, 8);
                    if (d.fenders || d.fenderFlares)
                        mb.ArcBand(new Vector3(0f, rad, az), s * (track) - ww * 0.55f, s * (track) + ww * 0.55f, rad + 0.05f, rad + 0.085f, 15f, 165f, MatSlot.Paint, 12);
                }
            }

            // lights
            float ly = tub.Top(zF - 0.25f) + 0.06f;
            foreach (var s in Sides)
            {
                var p = new Vector3(s * Mathf.Min(0.32f, tubW * 0.6f), ly, zF - 0.2f);
                mb.Cylinder(p - Vector3.forward * 0.08f, p, 0.085f, MatSlot.Trim, 12);
                mb.Sphere(p, new Vector3(0.075f, 0.075f, 0.03f), Quaternion.identity, MatSlot.HeadLight, 10);
                res.headlights.Add(p + Vector3.forward * 0.04f);
                mb.Box(new Vector3(s * tubW * 0.6f, tub.Top(zB + 0.15f) - 0.06f, zB + 0.14f), new Vector3(0.12f, 0.06f, 0.03f), MatSlot.TailLight);
            }
            if (d.lightBar)
            {
                float lw = tx * 1.8f;
                mb.Block(new Vector3(0f, roofY + 0.07f, frontZ - 0.55f), new Vector3(lw, 0.08f, 0.09f), 0.02f, MatSlot.Trim);
                for (int i = 0; i < 4; i++)
                    mb.Box(new Vector3(Mathf.Lerp(-lw * 0.38f, lw * 0.38f, i / 3f), roofY + 0.07f, frontZ - 0.55f + 0.046f), new Vector3(lw * 0.18f, 0.05f, 0.01f), MatSlot.HeadLight);
            }
            if (d.bullBar)
                mb.Tube(new[] { new Vector3(-tubW * 0.7f, cl + 0.12f, zF - 0.05f), new Vector3(-tubW * 0.6f, ly + 0.15f, zF + 0.05f), new Vector3(tubW * 0.6f, ly + 0.15f, zF + 0.05f), new Vector3(tubW * 0.7f, cl + 0.12f, zF - 0.05f) }, 0.03f, MatSlot.Trim);
            if (d.spareWheel)
            {
                var spare = new WheelSpec { radius = Rr * 0.9f, width = ww * 0.9f, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, knobby = d.offroadTires };
                mb.Push(new Vector3(0f, eng.y + 0.2f + spare.width * 0.5f, zB + 0.45f), Quaternion.Euler(0f, 0f, 90f));
                WheelMesh.Build(mb, spare, 18);
                mb.Pop();
            }

            CarBodyBuilder.AddFourWheels(d, res, zFA, zRA, R, Rr, W * 0.5f);
            res.AddCollider(new Vector3(0f, (cl + topMid) * 0.5f + 0.03f, 0f), new Vector3(tubW * 2f, topMid - cl, L * 0.92f));
            res.AddCollider(new Vector3(0f, (topMid + roofY) * 0.5f, (hoopZ + frontZ) * 0.5f - 0.2f), new Vector3(tx * 2f, roofY - topMid, frontZ - hoopZ));
            res.centerOfMassHeight = cl + 0.15f;
        }

        // ================================================================== TUK-TUK
        public static void BuildTukTuk(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            float L = d.length, W = d.width, H = d.height, R = d.wheelRadius, Rr = R * d.rearWheelScale, ww = d.wheelWidth;
            float zF = L * 0.5f, zB = -L * 0.5f, halfW = W * 0.5f;
            Axles(d, out float zFA, out float zRA);
            float archF = R * 1.15f, archR = Rr * 1.12f;
            float belt = Mathf.Max(H * d.beltline, Mathf.Max(R + archF, Rr + archR) + 0.14f);
            float zNeck = zFA - 0.8f;
            float noseHalf = Mathf.Max(0.24f, ww * 0.5f + 0.12f);
            var plan = BodyShape.RoundedPlan(zB, zF, halfW, 0.12f, halfW * Mathf.Lerp(0.05f, 0.25f, d.planRounding));
            System.Func<float, float> hwF = z =>
            {
                float k = Mathf.Clamp01((z - zNeck) / 0.6f);
                k = k * k * (3f - 2f * k);
                return Mathf.Min(plan(z), Mathf.Lerp(halfW, noseHalf, k));
            };
            var body = new BodyShape
            {
                zB = zB, zF = zF, clearance = d.groundClearance, halfWidth = hwF,
                topRadius = Mathf.Lerp(0.04f, 0.12f, d.bodyRoundness), bottomRadius = 0.03f, endRiseFront = 0.05f, endRiseRear = 0.04f,
            };
            body.top.Add(zB, belt).Add(zNeck + 0.6f, belt).Add(zF, belt - 0.1f);
            body.arches.Add(new Vector3(zFA, R + 0.02f, archF));
            body.arches.Add(new Vector3(zRA, Rr + 0.02f, archR));
            for (int i = 0; i <= 8; i++) body.extraZ.Add(zNeck + 0.6f * i / 8f);
            body.Build(mb, MatSlot.Paint, 0.12f, halfW * 0.2f);

            // nose cowl + headlight
            float cz0 = zF - 0.65f;
            var cowlC = new Vector3(0f, belt + 0.18f, (cz0 + zF) * 0.5f - 0.01f);
            mb.Block(cowlC, new Vector3(noseHalf * 2.3f, 0.5f, zF - cz0), 0.12f, MatSlot.Paint, 0.6f);
            var hl = new Vector3(0f, belt + 0.22f, zF - 0.01f);
            mb.Sphere(hl, new Vector3(0.1f, 0.1f, 0.05f), Quaternion.identity, MatSlot.HeadLight, 12);
            mb.Cylinder(hl - Vector3.forward * 0.06f, hl - Vector3.forward * 0.005f, 0.11f, MatSlot.Chrome, 12);
            res.headlights.Add(hl + Vector3.forward * 0.05f);

            // canopy: roof, pillars, windscreen, rear wall
            float roofY = H;
            float rz0 = zB + 0.02f, rz1 = zF - 0.55f;
            mb.Block(new Vector3(0f, roofY - 0.04f, (rz0 + rz1) * 0.5f), new Vector3(W + 0.06f, 0.08f, rz1 - rz0), 0.035f, MatSlot.Accent);
            float wsZ = zF - 0.72f;
            float wsX = Mathf.Min(0.5f, hwF(wsZ) + 0.02f);
            float wsY0 = belt + 0.42f;
            mb.Box(new Vector3(0f, (wsY0 + roofY - 0.08f) * 0.5f, wsZ - 0.02f), new Vector3(wsX * 2f, roofY - 0.08f - wsY0, 0.02f), Quaternion.Euler(-8f, 0f, 0f), MatSlot.Glass);
            var pillarPts = new List<Vector3[]>
            {
                new[] { new Vector3(-wsX, belt + 0.15f, wsZ), new Vector3(-wsX, roofY - 0.06f, wsZ - 0.08f) },
                new[] { new Vector3(wsX, belt + 0.15f, wsZ), new Vector3(wsX, roofY - 0.06f, wsZ - 0.08f) },
            };
            foreach (var s in Sides)
            {
                pillarPts.Add(new[] { new Vector3(s * (halfW - 0.04f), belt - 0.02f, zB + 0.07f), new Vector3(s * (halfW - 0.04f), roofY - 0.06f, zB + 0.07f) });
                pillarPts.Add(new[] { new Vector3(s * (halfW - 0.04f), belt - 0.02f, zRA + 0.45f), new Vector3(s * (halfW - 0.04f), roofY - 0.06f, zRA + 0.45f) });
                mb.Cylinder(new Vector3(s * (halfW - 0.04f), belt + 0.3f, zB + 0.07f), new Vector3(s * (halfW - 0.04f), belt + 0.3f, zRA + 0.45f), 0.016f, MatSlot.Chrome, 6);
            }
            foreach (var pp in pillarPts) mb.Cylinder(pp[0], pp[1], 0.024f, MatSlot.Trim, 8);
            mb.Block(new Vector3(0f, (belt + roofY - 0.08f) * 0.5f, zB + 0.045f), new Vector3(W - 0.06f, roofY - 0.08f - belt, 0.05f), 0.02f, MatSlot.Paint);
            mb.Box(new Vector3(0f, roofY - 0.36f, zB + 0.011f), new Vector3(W * 0.45f, 0.22f, 0.01f), MatSlot.Glass);

            // seats
            mb.Block(new Vector3(0f, belt + 0.1f, zB + 0.4f), new Vector3(W - 0.25f, 0.12f, 0.45f), 0.04f, MatSlot.Seat);
            mb.Block(new Vector3(0f, belt + 0.38f, zB + 0.14f), new Vector3(W - 0.25f, 0.42f, 0.1f), 0.04f, Quaternion.Euler(-10f, 0f, 0f), MatSlot.Seat);
            float dz = wsZ - 0.55f;
            mb.Block(new Vector3(0f, belt + 0.12f, dz), new Vector3(0.44f, 0.1f, 0.36f), 0.03f, MatSlot.Seat);
            mb.Block(new Vector3(0f, belt + 0.32f, dz - 0.18f), new Vector3(0.44f, 0.32f, 0.08f), 0.03f, Quaternion.Euler(-12f, 0f, 0f), MatSlot.Seat);

            // steering: handlebar + front fender rotate around an axis through the front wheel
            var wheelC = new Vector3(0f, R, zFA);
            var pivot = new Vector3(0f, belt + 0.48f, cz0 + 0.02f);
            Vector3 axis = (pivot - wheelC).normalized;
            res.SetSteerPivot(pivot, axis, Vector3.forward);
            var sb = res.steer;
            Vector3 right = res.steerRotation * Vector3.right, up = axis, back = -(res.steerRotation * Vector3.forward);
            var barC = pivot + up * 0.08f + back * 0.1f;
            sb.Tube(new[] { barC - right * 0.36f + back * 0.08f, barC - right * 0.2f, barC + right * 0.2f, barC + right * 0.36f + back * 0.08f }, 0.014f, MatSlot.Chrome, 6);
            foreach (var s in Sides) sb.Cylinder(barC + right * s * 0.28f + back * 0.05f, barC + right * s * 0.4f + back * 0.1f, 0.022f, MatSlot.Trim, 8);
            sb.Cylinder(pivot - up * 0.1f, barC, 0.022f, MatSlot.Trim, 8);
            foreach (var s in Sides) sb.Beam(pivot + right * s * 0.06f - up * 0.2f, wheelC + right * s * (ww * 0.5f + 0.03f), 0.03f, 0.03f, MatSlot.Trim);
            sb.ArcBand(wheelC, -ww * 0.5f - 0.03f, ww * 0.5f + 0.03f, R + 0.03f, R + 0.06f, 5f, 175f, MatSlot.Paint, 12);

            // rear lights, exhaust, mirrors
            foreach (var s in Sides)
                mb.Block(new Vector3(s * (halfW - 0.1f), belt - 0.1f, zB + 0.03f), new Vector3(0.12f, 0.08f, 0.08f), 0.02f, MatSlot.TailLight);
            mb.Cylinder(new Vector3(-halfW * 0.5f, d.groundClearance + 0.05f, zRA), new Vector3(-halfW * 0.5f, d.groundClearance + 0.05f, zB - 0.06f), 0.03f, MatSlot.Chrome, 8);
            if (d.mirrors)
                foreach (var s in Sides)
                {
                    var head = new Vector3(s * (wsX + 0.16f), belt + 0.6f, wsZ + 0.02f);
                    mb.Beam(new Vector3(s * wsX, belt + 0.5f, wsZ), head, 0.02f, 0.02f, MatSlot.Trim);
                    mb.Block(head, new Vector3(0.05f, 0.1f, 0.08f), 0.02f, MatSlot.Trim);
                }

            // wheels: 1 front (steered), 2 rear (driven)
            float trackR = halfW - ww * 0.5f - 0.02f;
            res.wheels.Add(new WheelSpec { position = wheelC, radius = R, width = ww, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, steer = true });
            foreach (var s in Sides)
                res.wheels.Add(new WheelSpec { position = new Vector3(s * trackR, Rr, zRA), radius = Rr, width = ww, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, drive = true, left = s < 0 });

            res.AddCollider(new Vector3(0f, (d.groundClearance + 0.05f + belt) * 0.5f, 0f), new Vector3(W * 0.95f, belt - d.groundClearance - 0.05f, L * 0.98f));
            res.AddCollider(new Vector3(0f, (belt + roofY) * 0.5f, (rz0 + rz1) * 0.5f), new Vector3(W, roofY - belt, rz1 - rz0));
            res.centerOfMassHeight = d.groundClearance + 0.2f;
        }
    }
}
