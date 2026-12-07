using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Builds four-wheel road vehicles: sedan, hatchback, coupe, sports, SUV, pickup, van, minibus, box truck.</summary>
    public static class CarBodyBuilder
    {
        public static void Build(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            var t = d.type;
            bool pickup = t == VehicleType.Pickup;
            bool truck = t == VehicleType.BoxTruck;
            bool van = t == VehicleType.Van || t == VehicleType.Minibus;
            bool utility = pickup || truck || van || t == VehicleType.SUV;

            float L = d.length, W = d.width, H = d.height;
            float R = d.wheelRadius, Rr = d.wheelRadius * d.rearWheelScale;
            float halfW = W * 0.5f, zF = L * 0.5f, zB = -L * 0.5f;
            float wb = L * d.wheelbase;
            float fo = (L - wb) * d.frontOverhang;
            float zFA = zF - fo, zRA = zFA - wb;
            float round = d.bodyRoundness;

            float flare = d.fenderFlares ? 0.025f : 0f;
            float archF = R * 1.12f + flare, archR = Rr * 1.12f + flare;
            float archTopF = R + 0.02f + archF, archTopR = Rr + 0.02f + archR;
            float belt = Mathf.Max(H * d.beltline, Mathf.Max(archTopF, archTopR) + 0.12f);
            float hood = Mathf.Max(belt * d.hoodHeight, archTopF + 0.1f);
            float deck = Mathf.Max(belt - 0.02f + d.wedge * 0.08f, archTopR + 0.1f);
            float roof = Mathf.Max(H, belt + 0.38f);

            // ---------------------------------------------------------------- cabin placement
            float cl = L * d.cabinLength;
            if (pickup && d.variant == 1) cl *= 1.45f;
            float zc = zB + L * d.cabinPosition;
            float zc0 = zc - cl * 0.5f, zc1 = zc + cl * 0.5f;
            if (truck || pickup) { zc1 = Mathf.Min(zc1, zFA - (truck ? -0.1f : R * 0.6f)); zc0 = zc1 - cl; }
            zc0 = Mathf.Max(zc0, zB + 0.03f);
            zc1 = Mathf.Min(zc1, zF - 0.3f);
            cl = zc1 - zc0;
            float cabRoof = truck ? Mathf.Min(roof - 0.3f, belt + 1.2f) : roof;
            float fr = Mathf.Clamp(d.windshieldRake, 0.03f, 0.6f), rr = Mathf.Clamp(d.rearRake, 0.02f, 0.6f);
            if (fr + rr > 0.85f) { float k = 0.85f / (fr + rr); fr *= k; rr *= k; }

            // ---------------------------------------------------------------- lower body
            float planRF = halfW * Mathf.Lerp(0.1f, 0.62f, d.planRounding) * (truck ? 0.5f : 1f);
            float planRR = halfW * Mathf.Lerp(0.06f, 0.5f, d.planRounding) * (utility ? 0.45f : 1f);
            var body = new BodyShape
            {
                lowPoly = mb.lowPoly,
                zB = zB, zF = zF, clearance = d.groundClearance,
                halfWidth = BodyShape.RoundedPlan(zB, zF, halfW, planRF, planRR),
                topRadius = Mathf.Lerp(0.04f, 0.24f, round),
                bottomRadius = Mathf.Lerp(0.02f, 0.06f, round),
                endRiseFront = Mathf.Lerp(0.04f, 0.14f, round) + (utility ? 0.05f : 0f),
                endRiseRear = Mathf.Lerp(0.03f, 0.1f, round) + (utility ? 0.05f : 0f),
            };
            body.arches.Add(new Vector3(zFA, R + 0.02f, archF));
            body.arches.Add(new Vector3(zRA, Rr + 0.02f, archR));

            float noseDrop = Mathf.Lerp(0.03f, 0.17f, round);
            float tailDrop = Mathf.Lerp(0.02f, 0.12f, round);
            float bedFloor = 0f, chassisTop = 0f, zBedEnd = 0f;
            if (pickup)
            {
                bedFloor = Mathf.Max(archTopR + 0.06f, belt - 0.45f);
                zBedEnd = zc0 - 0.05f;
                body.top.Add(zB, bedFloor).Add(zBedEnd - 0.01f, bedFloor).Add(zBedEnd + 0.04f, belt);
            }
            else if (truck)
            {
                chassisTop = archTopR + 0.1f;
                body.top.Add(zB, chassisTop).Add(zc0 - 0.12f, chassisTop).Add(zc0 - 0.02f, belt);
            }
            else
            {
                body.top.Add(zB, deck - tailDrop);
                if (zc0 - zB > 0.35f) body.top.Add(zB + Mathf.Min(0.28f, (zc0 - zB) * 0.4f), deck);
            }
            body.top.Add(zc0 + 0.02f, belt).Add(zc1, belt);
            float cowl = Mathf.Min(0.15f, (zF - zc1) * 0.3f);
            body.top.Add(zc1 + cowl, Mathf.Lerp(belt, hood, 0.7f));
            body.top.Add(Mathf.Lerp(zc1 + cowl, zF, 0.6f), hood);
            body.top.Add(zF, hood - noseDrop);
            body.extraZ.AddRange(new[] { zc0, zc1, zc0 + 0.02f, zc1 + cowl, zBedEnd - 0.01f, zBedEnd + 0.04f, zc0 - 0.12f, zc0 - 0.02f });
            body.Build(mb, MatSlot.Paint, planRF, planRR);

            // ---------------------------------------------------------------- cabin with windows
            float cabBase = belt - 0.035f;
            Func<float, float> cabTop = z =>
            {
                if (z <= zc0 || z >= zc1) return cabBase;
                float u = (z - zc0) / cl;
                float f = 1f;
                if (u < rr) f = Mathf.Sin(u / rr * Mathf.PI * 0.5f);
                else if (u > 1f - fr) f = Mathf.Sin((1f - u) / fr * Mathf.PI * 0.5f);
                return cabBase + (cabRoof - cabBase) * Mathf.Pow(Mathf.Clamp01(f), 0.85f);
            };

            // side glass reaches into the raked areas; the sloped roof line then shapes the window corners
            float sideZ0 = zc0 + rr * cl * (van || truck ? 1f : 0.45f) + 0.05f;
            float sideZ1 = zc1 - fr * cl * (van || truck ? 1f : 0.3f) - 0.03f;
            var pillars = new List<float>();
            bool fourDoor = t == VehicleType.Sedan || t == VehicleType.Hatchback || t == VehicleType.SUV || (pickup && d.variant == 1);
            if (fourDoor && sideZ1 - sideZ0 > 1.2f) pillars.Add(Mathf.Lerp(sideZ0, sideZ1, 0.5f));
            if (t == VehicleType.Van)
            {
                float frontWin = Mathf.Min(0.95f, (sideZ1 - sideZ0) * 0.4f);
                if (d.variant == 0) sideZ0 = sideZ1 - frontWin;
                else
                {
                    pillars.Add(sideZ1 - frontWin);
                    int n = Mathf.Max(1, Mathf.RoundToInt((sideZ1 - frontWin - sideZ0) / 1.0f));
                    for (int i = 1; i < n; i++) pillars.Add(Mathf.Lerp(sideZ0, sideZ1 - frontWin, i / (float)n));
                }
            }
            if (t == VehicleType.Minibus)
            {
                int n = Mathf.Max(2, Mathf.RoundToInt((sideZ1 - sideZ0) / 0.85f));
                for (int i = 1; i < n; i++) pillars.Add(Mathf.Lerp(sideZ0, sideZ1, i / (float)n));
            }
            const float pillarHalf = 0.045f;
            bool twoTone = d.twoToneRoof;
            Func<Vector3, Vector3, MatSlot> sel = (c, n) =>
            {
                if (n.y > 0.8f) return twoTone ? MatSlot.Accent : MatSlot.Paint;
                if (Mathf.Abs(n.z) > 0.45f)
                {
                    // windshield / rear window: faces on the raked top of the cabin
                    if (truck && n.z < 0f) return MatSlot.Paint;
                    return (c.y > belt + 0.05f && c.y < cabRoof - 0.05f) ? MatSlot.Glass : MatSlot.Paint;
                }
                float topY = cabTop(c.z);
                if (c.y < belt + 0.03f || c.y > topY - 0.045f) return MatSlot.Paint;
                if (c.z < sideZ0 || c.z > sideZ1) return MatSlot.Paint;
                foreach (var p in pillars) if (Mathf.Abs(c.z - p) < pillarHalf) return MatSlot.Paint;
                return MatSlot.Glass;
            };
            var czs = new List<float>();
            int cabN = mb.lowPoly ? 8 : 34, rakeN = mb.lowPoly ? 2 : 6;
            for (int i = 0; i <= cabN; i++) czs.Add(Mathf.Lerp(zc0, zc1, i / (float)cabN));
            czs.Add(zc0 + rr * cl); czs.Add(zc1 - fr * cl); czs.Add(sideZ0); czs.Add(sideZ1);
            for (int i = 1; i < rakeN; i++) { czs.Add(zc0 + rr * cl * i / (float)rakeN); czs.Add(zc1 - fr * cl * i / (float)rakeN); }
            foreach (var p in pillars) { czs.Add(p - pillarHalf); czs.Add(p + pillarHalf); }
            czs = BodyShape.Clean(czs, zc0, zc1);
            var cabSecs = new List<Section>();
            float cabR = Mathf.Lerp(0.05f, 0.18f, round);
            foreach (var z in czs)
            {
                float hw = body.HalfW(z) * 0.955f;
                cabSecs.Add(new Section(z, cabBase, cabTop(z), hw, hw * d.tumblehome, 0f, cabR));
            }
            mb.Loft(cabSecs, 3, MatSlot.Paint, false, false, sel);

            float roofZ0 = zc0 + rr * cl, roofZ1 = zc1 - fr * cl;
            float roofMid = (roofZ0 + roofZ1) * 0.5f;
            float roofHalfW = body.HalfW(roofMid) * 0.955f * d.tumblehome - cabR;

            // ---------------------------------------------------------------- pickup bed / truck box
            if (pickup)
            {
                float wallT = 0.06f, zb0 = zB + 0.01f, zb1 = zBedEnd;
                float hgt = belt - bedFloor + 0.02f, yc = (belt + bedFloor) * 0.5f - 0.01f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    float x = sx * (body.HalfW((zb0 + zb1) * 0.5f) - wallT * 0.5f);
                    mb.Block(new Vector3(x, yc, (zb0 + zb1) * 0.5f), new Vector3(wallT, hgt, zb1 - zb0), 0.02f, MatSlot.Paint);
                }
                float tw = 2f * body.HalfW(zB + 0.03f);
                mb.Block(new Vector3(0f, yc, zB + wallT * 0.5f + 0.005f), new Vector3(tw, hgt, wallT), 0.02f, MatSlot.Paint);
                mb.Box(new Vector3(0f, bedFloor + 0.004f, (zb0 + zb1) * 0.5f), new Vector3(2f * body.HalfW(0f) - wallT * 2f, 0.01f, zb1 - zb0 - wallT), MatSlot.Trim);
            }
            if (truck)
            {
                float bz0 = zB + 0.02f, bz1 = zc0 - 0.09f;
                var boxC = new Vector3(0f, (chassisTop - 0.02f + roof) * 0.5f, (bz0 + bz1) * 0.5f);
                var boxS = new Vector3(W * 0.995f, roof - chassisTop + 0.02f, bz1 - bz0);
                mb.Block(boxC, boxS, 0.05f, MatSlot.Accent);
                // rear door seam + handles
                mb.Box(new Vector3(0f, boxC.y, bz0 - 0.004f), new Vector3(0.02f, boxS.y * 0.92f, 0.01f), MatSlot.Trim);
                foreach (float sx in new[] { -0.12f, 0.12f })
                    mb.Beam(new Vector3(sx, chassisTop + 0.2f, bz0 - 0.02f), new Vector3(sx, roof - 0.25f, bz0 - 0.02f), 0.025f, 0.025f, MatSlot.Chrome);
                res.AddCollider(boxC, boxS);
                // exhaust stack behind the cab
                var sp = new Vector3(halfW - 0.18f, chassisTop, zc0 - 0.05f);
                mb.Cylinder(sp, sp + Vector3.up * (cabRoof - chassisTop + 0.35f), 0.055f, MatSlot.Chrome, 10);
            }

            // ---------------------------------------------------------------- front details
            float hf = body.HalfW(zF), yTopF = body.Top(zF), yBotF = body.Bottom(zF);
            float frontH = yTopF - yBotF;
            MatSlot bumperSlot = d.blackBumpers ? MatSlot.Trim : MatSlot.Paint;
            float bumpH = Mathf.Clamp(frontH * 0.28f, 0.12f, 0.24f);
            float bumpY = yBotF + bumpH * 0.5f + 0.01f;
            mb.Block(new Vector3(0f, bumpY, zF - 0.03f), new Vector3(hf * 2f + 0.04f, bumpH, 0.16f), 0.05f, bumperSlot);
            mb.Box(new Vector3(0f, bumpY, zF + 0.052f), new Vector3(0.44f, 0.11f, 0.012f), MatSlot.Chrome); // plate

            float hlW = Mathf.Clamp(W * 0.16f, 0.16f, 0.34f);
            float hlH = t == VehicleType.SportsCar ? 0.065f : (truck || van ? 0.16f : 0.1f);
            float hlY = Mathf.Min(Mathf.Lerp(yBotF, yTopF, 0.74f), yTopF - hlH * 0.5f - 0.025f);
            float hlX = Mathf.Max(hlW * 0.5f + 0.08f, hf - hlW * 0.5f - 0.05f);
            foreach (float sx in new[] { -1f, 1f })
            {
                var p = new Vector3(sx * hlX, hlY, zF - 0.05f);
                mb.Block(p, new Vector3(hlW, hlH, 0.12f), Mathf.Min(hlH * 0.45f, 0.04f), MatSlot.HeadLight);
                res.headlights.Add(p + Vector3.forward * 0.07f);
            }
            float grW = Mathf.Max(0.25f, 2f * (hlX - hlW * 0.5f) - 0.12f);
            float grY = (bumpY + bumpH * 0.5f + hlY) * 0.5f + (truck || van ? 0.05f : 0f);
            float grH = Mathf.Clamp((hlY - bumpY) * 0.7f, 0.06f, truck ? 0.45f : 0.22f);
            mb.Block(new Vector3(0f, grY, zF - 0.04f), new Vector3(grW, grH, 0.1f), 0.02f, MatSlot.Trim);

            // ---------------------------------------------------------------- rear details
            float hr = body.HalfW(zB), yTopR = truck ? chassisTop : body.Top(zB), yBotR = body.Bottom(zB);
            mb.Block(new Vector3(0f, yBotR + bumpH * 0.5f + 0.01f, zB + 0.03f), new Vector3(hr * 2f + 0.04f, bumpH, 0.16f), 0.05f, bumperSlot);
            mb.Box(new Vector3(0f, yBotR + bumpH * 0.5f + 0.01f, zB - 0.052f), new Vector3(0.44f, 0.11f, 0.012f), MatSlot.Chrome);
            bool tallLights = van || t == VehicleType.SUV || pickup;
            foreach (float sx in new[] { -1f, 1f })
            {
                Vector3 size = tallLights ? new Vector3(0.1f, 0.3f, 0.1f) : new Vector3(Mathf.Clamp(W * 0.14f, 0.15f, 0.3f), 0.09f, 0.1f);
                float y = truck ? yBotR + bumpH + 0.1f : Mathf.Min(Mathf.Lerp(yBotR, yTopR, tallLights ? 0.62f : 0.76f), yTopR - size.y * 0.5f - 0.03f);
                if (pickup) y = Mathf.Min(belt - size.y * 0.5f - 0.04f, y + 0.1f);
                float x = sx * (hr - size.x * 0.5f - (pickup ? 0.0f : 0.04f));
                mb.Block(new Vector3(x, y, zB + 0.04f), size, 0.025f, MatSlot.TailLight);
            }

            // exhaust
            if (!truck)
            {
                float ex = halfW * 0.55f;
                var xs = d.dualExhaust ? new[] { -ex, ex } : new[] { -ex };
                foreach (var x in xs)
                {
                    float y = yBotR + 0.04f;
                    mb.Cylinder(new Vector3(x, y, zB + 0.25f), new Vector3(x, y, zB - 0.05f), d.dualExhaust ? 0.04f : 0.035f, MatSlot.Chrome, 10);
                }
            }

            // ---------------------------------------------------------------- sides: mirrors, handles, skirts, flares
            if (d.mirrors)
            {
                float mz = zc1 - fr * cl * 0.3f;
                float my = belt + (truck || van ? 0.25f : 0.1f);
                float mhw = body.HalfW(mz) * 0.95f;
                Vector3 ms = truck || van ? new Vector3(0.05f, 0.3f, 0.12f) : new Vector3(0.07f, 0.09f, 0.15f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    var head = new Vector3(sx * (mhw + 0.14f), my, mz);
                    mb.Block(head, ms, 0.025f, d.blackBumpers ? MatSlot.Trim : MatSlot.Paint);
                    mb.Beam(new Vector3(sx * (mhw - 0.02f), my - 0.03f, mz), head, 0.03f, 0.03f, MatSlot.Trim);
                }
            }
            {
                float hy = belt - Mathf.Max(body.topRadius, 0.06f) - 0.04f;
                var handleZ = new List<float> { sideZ1 - 0.35f };
                if (pillars.Count > 0 && !van && t != VehicleType.Minibus) handleZ.Add(pillars[0] - 0.3f);
                foreach (var hz in handleZ)
                    foreach (float sx in new[] { -1f, 1f })
                        mb.Box(new Vector3(sx * (body.HalfW(hz) + 0.004f), hy, hz), new Vector3(0.03f, 0.028f, 0.13f), MatSlot.Chrome);
            }
            if (d.sideSkirts)
            {
                float z0 = zRA + archR + 0.04f, z1 = zFA - archF - 0.04f;
                if (z1 > z0)
                    foreach (float sx in new[] { -1f, 1f })
                        mb.Block(new Vector3(sx * (halfW - 0.035f), d.groundClearance + 0.07f, (z0 + z1) * 0.5f), new Vector3(0.1f, 0.13f, z1 - z0), 0.03f, MatSlot.Accent);
            }
            if (d.fenderFlares)
            {
                foreach (var a in body.arches)
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        float hw = body.HalfW(a.x);
                        float ax0 = sx > 0 ? hw - 0.08f : -hw - 0.035f, ax1 = sx > 0 ? hw + 0.035f : -hw + 0.08f;
                        mb.ArcBand(new Vector3(0f, a.y, a.x), ax0, ax1, a.z - 0.01f, a.z + 0.07f, -8f, 188f, MatSlot.Trim, 16);
                    }
            }

            // ---------------------------------------------------------------- top extras
            if (d.racingStripes)
            {
                float sw = Mathf.Clamp(W * 0.07f, 0.09f, 0.16f), off = sw * 0.75f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    var secs = new List<Section>();
                    foreach (var z in body.Samples(40, planRF, planRR))
                    {
                        float y = body.Top(z);
                        secs.Add(new Section(z, y - 0.03f, y + 0.006f, sw * 0.5f, sw * 0.5f, 0f, 0f, sx * off));
                    }
                    mb.Loft(secs, 1, MatSlot.Accent, true, true);
                    if (roofZ1 - roofZ0 > 0.2f && !truck)
                        mb.Box(new Vector3(sx * off, cabRoof + 0.003f, (roofZ0 + roofZ1) * 0.5f), new Vector3(sw, 0.012f, roofZ1 - roofZ0 + 0.08f), MatSlot.Accent);
                }
            }

            if (d.hoodScoop && zF - zc1 > 0.6f)
            {
                float sz = Mathf.Lerp(zc1, zF, 0.42f);
                float sy = body.Top(sz);
                mb.Block(new Vector3(0f, sy + 0.035f, sz), new Vector3(W * 0.26f, 0.11f, Mathf.Min(0.55f, (zF - zc1) * 0.4f)), 0.04f, MatSlot.Paint, 0.75f);
                mb.Box(new Vector3(0f, sy + 0.05f, sz + Mathf.Min(0.55f, (zF - zc1) * 0.4f) * 0.5f + 0.001f), new Vector3(W * 0.2f, 0.06f, 0.01f), MatSlot.Trim);
            }

            if (d.spoiler && !truck)
            {
                if (zc0 - zB < 0.45f || van || pickup)
                {
                    // roof spoiler lip at top of the rear window
                    mb.Block(new Vector3(0f, cabRoof - 0.02f, zc0 + rr * cl - 0.05f), new Vector3(roofHalfW * 2f + cabR, 0.04f, 0.3f), 0.015f, MatSlot.Accent);
                }
                else
                {
                    float wz = zB + Mathf.Min(0.22f, (zc0 - zB) * 0.35f);
                    float dy = body.Top(wz);
                    float sh = Mathf.Lerp(0.05f, 0.17f, Mathf.Clamp01((d.powerScale - 0.6f) * 0.6f));
                    float ww = W * 0.86f;
                    foreach (float sx in new[] { -1f, 1f })
                        mb.Box(new Vector3(sx * ww * 0.32f, dy + sh * 0.5f, wz), new Vector3(0.04f, sh + 0.04f, 0.12f), Quaternion.Euler(-8f, 0f, 0f), MatSlot.Trim);
                    mb.Block(new Vector3(0f, dy + sh + 0.02f, wz - 0.03f), new Vector3(ww, 0.035f, 0.24f), 0.015f, Quaternion.Euler(-6f, 0f, 0f), MatSlot.Accent);
                    foreach (float sx in new[] { -1f, 1f })
                        mb.Box(new Vector3(sx * ww * 0.5f, dy + sh + 0.02f, wz - 0.03f), new Vector3(0.012f, 0.1f, 0.26f), MatSlot.Accent);
                }
            }

            if (d.roofRack && roofZ1 - roofZ0 > 0.4f && !truck)
            {
                float ry = cabRoof + 0.06f;
                float rx = roofHalfW * 0.85f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    mb.Beam(new Vector3(sx * rx, ry, roofZ0 + 0.05f), new Vector3(sx * rx, ry, roofZ1 - 0.05f), 0.035f, 0.03f, MatSlot.Trim);
                    foreach (var z in new[] { roofZ0 + 0.1f, roofZ1 - 0.1f })
                        mb.Box(new Vector3(sx * rx, ry - 0.035f, z), new Vector3(0.04f, 0.07f, 0.06f), MatSlot.Trim);
                }
                int bars = (roofZ1 - roofZ0) > 1.4f ? 3 : 2;
                for (int i = 0; i < bars; i++)
                {
                    float z = Mathf.Lerp(roofZ0 + 0.2f, roofZ1 - 0.2f, bars == 1 ? 0.5f : i / (float)(bars - 1));
                    mb.Beam(new Vector3(-rx, ry + 0.025f, z), new Vector3(rx, ry + 0.025f, z), 0.04f, 0.025f, MatSlot.Chrome);
                }
            }

            if (d.lightBar)
            {
                float lz = roofZ1 - 0.08f, ly = cabRoof + 0.07f;
                float lw = Mathf.Min(roofHalfW * 1.7f, 1.3f);
                mb.Block(new Vector3(0f, ly, lz), new Vector3(lw, 0.08f, 0.09f), 0.02f, MatSlot.Trim);
                int n = 5;
                for (int i = 0; i < n; i++)
                {
                    var p = new Vector3(Mathf.Lerp(-lw * 0.4f, lw * 0.4f, i / (float)(n - 1)), ly, lz + 0.045f);
                    mb.Box(p, new Vector3(lw * 0.15f, 0.05f, 0.01f), MatSlot.HeadLight);
                }
                foreach (float sx in new[] { -1f, 1f })
                    mb.Box(new Vector3(sx * lw * 0.35f, cabRoof + 0.02f, lz), new Vector3(0.04f, 0.05f, 0.05f), MatSlot.Trim);
            }

            if (d.bullBar)
            {
                float bz = zF + 0.1f;
                float by0 = bumpY - bumpH * 0.3f, by1 = Mathf.Max(hlY + 0.1f, bumpY + 0.3f);
                float bx = Mathf.Min(hf * 0.55f, 0.45f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    mb.Tube(new[] { new Vector3(sx * bx, by0, bz), new Vector3(sx * bx, by1 - 0.06f, bz), new Vector3(sx * bx * 0.6f, by1, bz) }, 0.032f, MatSlot.Trim, 8);
                    mb.Cylinder(new Vector3(sx * bx, bumpY, bz), new Vector3(sx * bx, bumpY, zF - 0.02f), 0.028f, MatSlot.Trim, 8, false);
                }
                mb.Cylinder(new Vector3(-bx * 0.6f, by1, bz), new Vector3(bx * 0.6f, by1, bz), 0.032f, MatSlot.Trim, 8);
                mb.Cylinder(new Vector3(-bx, by0 + (by1 - by0) * 0.45f, bz), new Vector3(bx, by0 + (by1 - by0) * 0.45f, bz), 0.026f, MatSlot.Trim, 8);
            }

            if (d.spareWheel && !truck)
            {
                var spare = new WheelSpec { radius = Rr * 0.92f, width = d.wheelWidth, rimFactor = d.rimSize, style = d.rimStyle == RimStyle.Wire ? RimStyle.Steelie : d.rimStyle, spokes = d.spokeCount, knobby = d.offroadTires };
                float sy = pickup ? 0f : Mathf.Max((yBotR + belt) * 0.5f + 0.05f, yBotR + spare.radius + 0.05f);
                if (pickup)
                {
                    // lying in the bed
                    mb.Push(new Vector3(0f, bedFloor + spare.width * 0.5f + 0.01f, (zB + zBedEnd) * 0.5f), Quaternion.Euler(0f, 0f, 90f));
                }
                else mb.Push(new Vector3(0f, sy, zB - d.wheelWidth * 0.5f - 0.03f), Quaternion.Euler(0f, 90f, 0f));
                WheelMesh.Build(mb, spare, 18);
                mb.Pop();
            }

            // ---------------------------------------------------------------- wheels & colliders
            AddFourWheels(d, res, zFA, zRA, R, Rr, halfW + (d.fenderFlares ? 0.03f : 0f));
            float cb = d.groundClearance + 0.04f;
            res.AddCollider(new Vector3(0f, (cb + belt) * 0.5f, 0f), new Vector3(W * 0.98f, belt - cb, L * 0.98f));
            res.AddCollider(new Vector3(0f, (belt + cabRoof) * 0.5f, (zc0 + zc1) * 0.5f), new Vector3(W * d.tumblehome * 0.95f, cabRoof - belt, cl * 0.85f));
            res.centerOfMassHeight = d.groundClearance + (belt - d.groundClearance) * 0.35f;
        }

        internal static void AddFourWheels(VehicleDefinition d, VehicleBuildResult res, float zFA, float zRA, float R, float Rr, float outerHalf)
        {
            float ww = d.wheelWidth;
            float track = outerHalf - ww * 0.5f - 0.015f;
            bool fd = d.drive != DriveType.Rear, rd = d.drive != DriveType.Front;
            foreach (float sx in new[] { -1f, 1f })
            {
                res.wheels.Add(new WheelSpec { position = new Vector3(sx * track, R, zFA), radius = R, width = ww, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, steer = true, drive = fd, left = sx < 0, knobby = d.offroadTires });
                res.wheels.Add(new WheelSpec { position = new Vector3(sx * track, Rr, zRA), radius = Rr, width = ww * (d.rearWheelScale > 1.05f ? 1.2f : 1f), rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, steer = false, drive = rd, left = sx < 0, knobby = d.offroadTires });
            }
        }
    }
}
