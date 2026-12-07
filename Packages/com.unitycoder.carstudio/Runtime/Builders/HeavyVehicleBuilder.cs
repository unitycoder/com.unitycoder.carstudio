using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Builds heavy vehicles: tank (tracks + turret), cab-over truck (semi / dump / flatbed / tanker) and farm tractor.</summary>
    public static class HeavyVehicleBuilder
    {
        static readonly float[] Sides = { -1f, 1f };

        // ================================================================== TANK
        public static void BuildTank(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            bool classic = d.variant == 1;
            float L = d.length, W = d.width, tw = d.wheelWidth;
            int n = classic ? 5 : 6;
            float Rw = d.wheelRadius * (classic ? 1.15f : 1f);
            const float bt = 0.08f; // track thickness
            float zF = L * 0.5f, zB = -L * 0.5f;
            float xT = W * 0.5f - tw * 0.5f;
            float wy = Rw + bt;
            float clr = Mathf.Max(d.groundClearance, 0.25f);
            float s = W / 3.5f; // turret scale

            // ---- running gear
            float zFirst = zF - 0.75f - Rw * 0.6f, zLast = zB + 0.75f + Rw * 0.6f;
            var idler = new Vector3(zF - 0.4f, wy + 0.22f, Rw * 0.72f);    // (z, y, r)
            var sprocket = new Vector3(zB + 0.4f, wy + 0.26f, Rw * 0.85f);
            var circles = new List<Vector3> { idler, sprocket };
            for (int i = 0; i < n; i++) circles.Add(new Vector3(Mathf.Lerp(zFirst, zLast, i / (float)(n - 1)), wy, Rw));
            var pts = new List<Vector2>();
            foreach (var c in circles)
                for (int k = 0; k < 32; k++)
                {
                    float a = k / 32f * Mathf.PI * 2f;
                    pts.Add(new Vector2(c.x + Mathf.Cos(a) * (c.z + bt * 0.5f), c.y + Mathf.Sin(a) * (c.z + bt * 0.5f)));
                }
            var path = ConvexHull(pts);
            float trackTop = Mathf.Max(idler.y + idler.z, sprocket.y + sprocket.z) + bt;

            foreach (var sx in Sides)
            {
                float x = sx * xT;
                TrackBelt(mb, path, x - tw * 0.5f, x + tw * 0.5f, bt, MatSlot.Trim, 0.17f);
                // idler + sprocket (static)
                var idlerProf = MeshBuilder.RoundRectProfile(-tw * 0.32f, tw * 0.32f, 0.02f, idler.z - 0.01f, 0.02f, 1);
                mb.Lathe(idlerProf, true, new Vector3(x, idler.y, idler.x), Quaternion.identity, MatSlot.Rim, 16);
                var sprProf = MeshBuilder.RoundRectProfile(-tw * 0.25f, tw * 0.25f, 0.02f, sprocket.z - 0.05f, 0.02f, 1);
                var sc = new Vector3(x, sprocket.y, sprocket.x);
                mb.Lathe(sprProf, true, sc, Quaternion.identity, MatSlot.Rim, 16);
                for (int k = 0; k < 11; k++)
                {
                    var rot = Quaternion.AngleAxis(k * 360f / 11f, Vector3.right);
                    mb.Box(sc + rot * new Vector3(0f, 0f, sprocket.z - 0.02f), new Vector3(tw * 0.3f, 0.07f, 0.09f), rot, MatSlot.Trim);
                }
                mb.Cylinder(sc - Vector3.right * 0.1f * sx, sc + Vector3.right * (tw * 0.3f) * sx, 0.1f, MatSlot.Chrome, 10);
                if (!classic)
                    for (int k = 0; k < 3; k++)
                    {
                        float z = Mathf.Lerp(zFirst - 0.4f, zLast + 0.4f, (k + 0.5f) / 3f);
                        var rc = new Vector3(x, trackTop - bt - 0.09f, z);
                        mb.Cylinder(rc - Vector3.right * tw * 0.25f, rc + Vector3.right * tw * 0.25f, 0.09f, MatSlot.Rim, 10);
                    }
            }
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Lerp(zFirst, zLast, i / (float)(n - 1));
                foreach (var sx in Sides)
                    res.wheels.Add(new WheelSpec
                    {
                        position = new Vector3(sx * xT, wy, z), radius = Rw, colliderRadius = Rw + bt, width = tw * 0.72f,
                        rimFactor = 0.8f, style = RimStyle.Solid, drive = true, left = sx < 0
                    });
            }

            // ---- hull
            float deck = trackTop + (classic ? 0.42f : 0.34f);
            float hullR = classic ? 0.1f : 0.025f;
            float inner = W * 0.5f - tw - 0.04f;
            var lower = new List<Section>
            {
                new Section(zB + 0.15f, clr + 0.25f, trackTop + 0.05f, inner, inner, 0.03f, 0.02f),
                new Section(zB + 0.7f, clr, trackTop + 0.05f, inner, inner, 0.03f, 0.02f),
                new Section(zF - 1.0f, clr, trackTop + 0.05f, inner, inner, 0.03f, 0.02f),
                new Section(zF - 0.12f, clr + 0.5f, trackTop + 0.05f, inner, inner, 0.03f, 0.02f),
            };
            mb.Loft(lower, 2, MatSlot.Paint, true, true);
            float hw = W * 0.5f + 0.02f, y0 = trackTop + 0.02f;
            float topK = classic ? 0.9f : 0.97f;
            var upper = new List<Section>
            {
                new Section(zB + 0.02f, y0, deck - 0.1f, hw, hw * topK, 0.01f, hullR),
                new Section(zB + 0.3f, y0, deck, hw, hw * topK, 0.01f, hullR),
                new Section(zF - 1.5f, y0, deck, hw, hw * topK, 0.01f, hullR),
                new Section(zF - 0.03f, y0, y0 + 0.13f, hw, hw * topK, 0.01f, Mathf.Min(hullR, 0.04f)),
            };
            mb.Loft(upper, classic ? 3 : 1, MatSlot.Paint, true, true);

            // hull details
            foreach (var sx in Sides)
            {
                var hl = new Vector3(sx * (W * 0.5f - 0.4f), y0 + 0.24f, zF - 0.35f);
                mb.Block(hl, new Vector3(0.2f, 0.13f, 0.1f), 0.03f, MatSlot.HeadLight);
                mb.Box(hl + new Vector3(0f, 0.09f, -0.02f), new Vector3(0.26f, 0.02f, 0.16f), MatSlot.Trim);
                res.headlights.Add(hl + Vector3.forward * 0.06f);
                mb.Block(new Vector3(sx * (W * 0.5f - 0.2f), deck - 0.18f, zB + 0.02f), new Vector3(0.14f, 0.08f, 0.04f), 0.01f, MatSlot.TailLight);
                mb.Cylinder(new Vector3(sx * 0.6f, y0 - 0.1f, zB + 0.1f), new Vector3(sx * 0.6f, y0 - 0.1f, zB - 0.12f), 0.06f, MatSlot.Trim, 8);
            }
            mb.Box(new Vector3(0f, deck + 0.006f, zB + 1.0f), new Vector3(W * 0.55f, 0.02f, 1.3f), MatSlot.Trim);
            int grilles = d.dualExhaust ? 2 : 1;
            for (int g = 0; g < grilles; g++)
            {
                float gx = grilles == 1 ? 0f : (g == 0 ? -0.55f : 0.55f);
                mb.Box(new Vector3(gx, deck - 0.22f, zB + 0.005f), new Vector3(grilles == 1 ? W * 0.45f : 0.8f, 0.2f, 0.03f), MatSlot.Trim);
            }
            if (d.sideSkirts)
            {
                int panels = 5;
                float z0 = zB + 0.55f, z1 = zF - 0.55f, pl = (z1 - z0) / panels;
                foreach (var sx in Sides)
                    for (int i = 0; i < panels; i++)
                        mb.Block(new Vector3(sx * (W * 0.5f + 0.04f), trackTop - 0.24f, z0 + pl * (i + 0.5f)), new Vector3(0.05f, 0.5f, pl - 0.03f), 0.01f, MatSlot.Paint);
            }
            if (d.spareWheel)
            {
                var spare = new WheelSpec { radius = Rw, width = tw * 0.5f, rimFactor = 0.8f, style = RimStyle.Solid };
                foreach (var sx in Sides)
                {
                    mb.Push(new Vector3(sx * 0.8f, deck - 0.05f - Rw * 0.3f, zB - spare.width * 0.5f - 0.01f), Quaternion.Euler(0f, 90f, 0f));
                    WheelMesh.Build(mb, spare, 16);
                    mb.Pop();
                }
            }

            // ---- turret
            float zT = zB + L * (classic ? 0.5f : 0.53f);
            res.SetTurretPivot(new Vector3(0f, deck, zT));
            var tb = res.turret;
            float mantZ;
            if (classic)
            {
                tb.Block(new Vector3(0f, deck + 0.42f * s, zT), new Vector3(2.0f * s, 0.85f * s, 2.3f * s), 0.4f * s, MatSlot.Paint, 0.8f);
                mantZ = zT + 1.1f * s;
                tb.Cylinder(new Vector3(-0.45f * s, deck + 0.42f * s, mantZ), new Vector3(0.45f * s, deck + 0.42f * s, mantZ), 0.25f * s, MatSlot.Paint, 14);
                var cup = new Vector3(0.45f * s, deck + 0.82f * s, zT - 0.3f * s);
                tb.Cylinder(cup, cup + Vector3.up * 0.2f, 0.28f * s, MatSlot.Paint, 12);
                tb.Cylinder(cup + Vector3.up * 0.2f, cup + Vector3.up * 0.24f, 0.26f * s, MatSlot.Trim, 12);
            }
            else
            {
                var ts = new List<Section>
                {
                    new Section(zT - 1.8f * s, deck - 0.02f, deck + 0.6f * s, 1.1f * s, 1.0f * s, 0.01f, 0.04f),
                    new Section(zT - 1.0f * s, deck - 0.02f, deck + 0.78f * s, 1.5f * s, 1.35f * s, 0.01f, 0.04f),
                    new Section(zT + 0.7f * s, deck - 0.02f, deck + 0.78f * s, 1.5f * s, 1.35f * s, 0.01f, 0.04f),
                    new Section(zT + 1.4f * s, deck + 0.12f, deck + 0.45f * s, 0.8f * s, 0.7f * s, 0.01f, 0.03f),
                };
                tb.Loft(ts, 1, MatSlot.Paint, true, true);
                mantZ = zT + 1.3f * s;
                tb.Block(new Vector3(0f, deck + 0.42f * s, mantZ), new Vector3(0.75f * s, 0.5f * s, 0.35f), 0.03f, MatSlot.Paint);
                var cup = new Vector3(0.5f * s, deck + 0.78f * s, zT - 0.3f * s);
                tb.Cylinder(cup, cup + Vector3.up * 0.18f, 0.3f * s, MatSlot.Paint, 10);
                tb.Cylinder(cup + Vector3.up * 0.18f, cup + Vector3.up * 0.22f, 0.28f * s, MatSlot.Trim, 10);
                tb.Cylinder(cup + new Vector3(0f, 0.32f, 0.1f), cup + new Vector3(0f, 0.34f, 0.8f), 0.025f, MatSlot.Trim, 6);
                tb.Box(cup + new Vector3(0f, 0.28f, 0.2f), new Vector3(0.1f, 0.12f, 0.35f), MatSlot.Trim);
                var hatch = new Vector3(-0.5f * s, deck + 0.78f * s, zT - 0.2f * s);
                tb.Cylinder(hatch, hatch + Vector3.up * 0.05f, 0.28f * s, MatSlot.Paint, 10);
                var sight = new Vector3(-0.75f * s, deck + 0.9f * s, zT + 0.55f * s);
                tb.Block(sight, new Vector3(0.3f, 0.26f, 0.38f), 0.02f, MatSlot.Trim);
                tb.Box(sight + new Vector3(0f, 0.02f, 0.19f), new Vector3(0.22f, 0.12f, 0.01f), MatSlot.Glass);
                foreach (var sx in Sides)
                    for (int k = 0; k < 4; k++)
                    {
                        var p0 = new Vector3(sx * 1.32f * s, deck + 0.5f * s + k * 0.09f, zT + 0.3f * s);
                        tb.Cylinder(p0, p0 + new Vector3(sx * 0.12f, 0.05f, 0.18f), 0.04f, MatSlot.Trim, 6);
                    }
            }
            foreach (var sx in Sides)
                tb.Cylinder(new Vector3(sx * 0.8f * s, deck + 0.6f * s, zT - 1.55f * s), new Vector3(sx * 0.8f * s, deck + 2.1f, zT - 1.65f * s), 0.012f, MatSlot.Trim, 4);
            if (d.roofRack)
            {
                float bz0 = zT - 1.75f * s, bz1 = bz0 - 0.4f, by = deck + 0.12f, bh = 0.35f, bw = 1.0f * s;
                foreach (var y in new[] { by, by + bh })
                    tb.Tube(new[] { new Vector3(-bw, y, bz0), new Vector3(-bw, y, bz1), new Vector3(bw, y, bz1), new Vector3(bw, y, bz0) }, 0.02f, MatSlot.Trim, 5);
                foreach (var x in new[] { -bw, -bw * 0.33f, bw * 0.33f, bw })
                    tb.Cylinder(new Vector3(x, by, bz1), new Vector3(x, by + bh, bz1), 0.018f, MatSlot.Trim, 5);
                tb.Block(new Vector3(0.3f * s, by + 0.15f, (bz0 + bz1) * 0.5f), new Vector3(0.6f, 0.26f, 0.32f), 0.05f, MatSlot.Seat);
            }

            // ---- barrel
            var bp = new Vector3(0f, deck + 0.42f * s, mantZ + (classic ? 0.15f : 0.1f));
            res.SetBarrelPivot(bp);
            float bl = L * (classic ? 0.5f : 0.72f);
            var bb = res.barrel;
            bb.Cylinder(bp - Vector3.forward * 0.1f, bp + Vector3.forward * bl, 0.1f * s, MatSlot.Paint, 12, true, 0.08f * s);
            if (!classic) bb.Cylinder(bp + Vector3.forward * bl * 0.45f, bp + Vector3.forward * (bl * 0.45f + 0.5f), 0.15f * s, MatSlot.Paint, 12);
            if (classic) bb.Block(bp + Vector3.forward * (bl + 0.1f), new Vector3(0.32f * s, 0.2f * s, 0.32f), 0.03f, MatSlot.Trim);
            else bb.Cylinder(bp + Vector3.forward * (bl - 0.05f), bp + Vector3.forward * (bl + 0.15f), 0.11f * s, MatSlot.Trim, 12);
            res.muzzle = bp + Vector3.forward * (bl + 0.3f);

            res.skidSteer = true;
            res.AddCollider(new Vector3(0f, (clr + 0.05f + deck) * 0.5f, 0f), new Vector3(W, deck - clr - 0.05f, L * 0.96f));
            res.AddCollider(new Vector3(0f, deck + 0.4f * s, zT), new Vector3(2.4f * s, 0.8f * s, 2.8f * s));
            res.centerOfMassHeight = clr + 0.35f;
        }

        /// <summary>Monotone chain convex hull (counter-clockwise).</summary>
        static List<Vector2> ConvexHull(List<Vector2> p)
        {
            p.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var h = new List<Vector2>();
            float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            foreach (var pt in p) { while (h.Count >= 2 && Cross(h[h.Count - 2], h[h.Count - 1], pt) <= 1e-7f) h.RemoveAt(h.Count - 1); h.Add(pt); }
            int lower = h.Count + 1;
            for (int i = p.Count - 2; i >= 0; i--) { var pt = p[i]; while (h.Count >= lower && Cross(h[h.Count - 2], h[h.Count - 1], pt) <= 1e-7f) h.RemoveAt(h.Count - 1); h.Add(pt); }
            h.RemoveAt(h.Count - 1);
            return h;
        }

        /// <summary>Sweeps a rectangle along a closed (z, y) path to make a track belt, with cleats every 'spacing' meters.</summary>
        static void TrackBelt(MeshBuilder mb, List<Vector2> path, float x0, float x1, float thick, MatSlot slot, float spacing)
        {
            int n = path.Count;
            var nrm = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 e0 = path[i] - path[(i - 1 + n) % n], e1 = path[(i + 1) % n] - path[i];
                Vector2 n0 = new Vector2(e0.y, -e0.x), n1 = new Vector2(e1.y, -e1.x);
                Vector2 a = (n0 / Mathf.Max(1e-5f, n0.magnitude)) + (n1 / Mathf.Max(1e-5f, n1.magnitude));
                nrm[i] = a / Mathf.Max(1e-5f, a.magnitude);
            }
            Vector3 P(Vector2 p, float x) => new Vector3(x, p.y, p.x);
            var oA = new int[n]; var oB = new int[n]; var iA = new int[n]; var iB = new int[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 o = path[i] + nrm[i] * thick * 0.5f, inn = path[i] - nrm[i] * thick * 0.5f;
                oA[i] = mb.V(P(o, x0)); oB[i] = mb.V(P(o, x1));
                iA[i] = mb.V(P(inn, x0)); iB[i] = mb.V(P(inn, x1));
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 nm = (nrm[i] + nrm[j]) * 0.5f;
                var hint = new Vector3(0f, nm.y, nm.x);
                mb.Quad(slot, oA[i], oB[i], oB[j], oA[j], hint);
                mb.Quad(slot, iA[i], iB[i], iB[j], iA[j], -hint);
                mb.Quad(slot, oA[i], oA[j], iA[j], iA[i], Vector3.left);
                mb.Quad(slot, oB[i], oB[j], iB[j], iB[i], Vector3.right);
            }
            // cleats
            float total = 0f;
            var seg = new float[n];
            for (int i = 0; i < n; i++) { seg[i] = (path[(i + 1) % n] - path[i]).magnitude; total += seg[i]; }
            int count = Mathf.Max(8, Mathf.RoundToInt(total / spacing));
            float step = total / count, acc = 0f;
            int k = 0;
            for (int c = 0; c < count; c++)
            {
                float target = c * step;
                while (k < n - 1 && acc + seg[k] < target) { acc += seg[k]; k++; }
                float t = seg[k] > 1e-5f ? (target - acc) / seg[k] : 0f;
                Vector2 p = Vector2.Lerp(path[k], path[(k + 1) % n], t);
                Vector2 tn = path[(k + 1) % n] - path[k];
                tn = tn / Mathf.Max(1e-5f, tn.magnitude);
                Vector2 nm = new Vector2(tn.y, -tn.x);
                var center = P(p + nm * (thick * 0.5f + 0.015f), (x0 + x1) * 0.5f);
                var rot = Quaternion.LookRotation(new Vector3(0f, tn.y, tn.x), new Vector3(0f, nm.y, nm.x));
                mb.Box(center, new Vector3((x1 - x0) * 0.96f, 0.03f, 0.06f), rot, slot);
            }
        }

        // ================================================================== TRUCK
        public static void BuildTruck(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            int v = d.variant; // 0 semi, 1 dump, 2 flatbed, 3 tanker
            float L = d.length, W = d.width, H = d.height, R = d.wheelRadius, Rr = R * d.rearWheelScale, ww = d.wheelWidth;
            float zF = L * 0.5f, zB = -L * 0.5f, halfW = W * 0.5f;
            float zFA = zF - Mathf.Max(R + 0.55f, L * 0.17f);
            float zR2 = zB + Rr + 0.6f, zR1 = zR2 + 2f * Rr + 0.25f;
            float cabLen = Mathf.Clamp(L * (v == 0 ? 0.36f : 0.26f), 1.6f, 2.5f);
            float cz1 = zF - 0.1f, cz0 = cz1 - cabLen;
            float cb = 2f * R + 0.08f;
            float round = d.bodyRoundness;
            MatSlot bump = d.blackBumpers ? MatSlot.Trim : MatSlot.Paint;
            float frameTop = R + 0.3f;
            float bodyBase = 2f * Rr + 0.14f;

            // chassis
            foreach (var sx in Sides)
                mb.Box(new Vector3(sx * 0.45f, R + 0.15f, (zB + 0.15f + cz1 - 0.4f) * 0.5f), new Vector3(0.12f, 0.3f, cz1 - 0.4f - zB - 0.15f), MatSlot.Trim);
            for (float z = zB + 0.4f; z < cz1 - 0.5f; z += 1.2f)
                mb.Box(new Vector3(0f, R + 0.15f, z), new Vector3(0.9f, 0.1f, 0.08f), MatSlot.Trim);
            mb.Block(new Vector3(0f, (R * 0.7f + cb) * 0.5f, (cz0 + cz1) * 0.5f - 0.2f), new Vector3(W * 0.42f, cb - R * 0.7f, cabLen * 0.8f), 0.05f, MatSlot.Trim);

            // cab
            float ch = H - cb;
            mb.Block(new Vector3(0f, (cb + H) * 0.5f, (cz0 + cz1) * 0.5f), new Vector3(W, ch, cabLen), Mathf.Lerp(0.05f, 0.3f, round), MatSlot.Paint, 0.96f);
            float wsY = cb + ch * 0.6f, wsH = ch * 0.36f;
            mb.Box(new Vector3(0f, wsY, cz1 + 0.01f), new Vector3(W * 0.84f, wsH, 0.03f), MatSlot.Glass);
            foreach (var sx in Sides)
            {
                mb.Box(new Vector3(sx * (halfW + 0.003f), wsY, cz1 - 0.55f), new Vector3(0.03f, ch * 0.32f, Mathf.Min(1.0f, cabLen * 0.42f)), MatSlot.Glass);
                if (v == 0) mb.Box(new Vector3(sx * (halfW + 0.003f), wsY + 0.05f, cz0 + 0.45f), new Vector3(0.03f, 0.2f, 0.4f), MatSlot.Glass);
                mb.Box(new Vector3(sx * (halfW - 0.005f), cb + ch * 0.35f, cz1 - 0.55f), new Vector3(0.02f, 0.03f, 0.18f), MatSlot.Chrome);
            }
            mb.Box(new Vector3(0f, cb + ch * 0.2f, cz1 + 0.01f), new Vector3(W * 0.56f, ch * 0.27f, 0.03f), MatSlot.Trim);
            for (int i = 0; i < 4; i++) mb.Box(new Vector3(0f, cb + ch * (0.1f + i * 0.065f), cz1 + 0.03f), new Vector3(W * 0.52f, 0.025f, 0.02f), MatSlot.Chrome);
            mb.Block(new Vector3(0f, cb + ch * 0.82f, cz1 + 0.12f), new Vector3(W * 0.9f, 0.06f, 0.3f), 0.02f, Quaternion.Euler(8f, 0f, 0f), MatSlot.Trim);

            // front: bumper, lights, fenders, steps, mirrors
            mb.Block(new Vector3(0f, R + 0.05f, zF - 0.18f), new Vector3(W, 0.5f, 0.36f), 0.05f, bump);
            foreach (var sx in Sides)
            {
                var hl = new Vector3(sx * (halfW - 0.32f), R + 0.12f, zF - 0.01f);
                mb.Block(hl, new Vector3(0.38f, 0.16f, 0.06f), 0.03f, MatSlot.HeadLight);
                res.headlights.Add(hl + Vector3.forward * 0.05f);
                float track = halfW - ww * 0.5f - 0.03f;
                mb.ArcBand(new Vector3(0f, R, zFA), sx * track - ww * 0.55f - 0.03f, sx * track + ww * 0.55f + 0.03f, R + 0.06f, R + 0.11f, -5f, 185f, MatSlot.Paint, 12);
                float stepZ = Mathf.Max(cz0 + 0.25f, zFA - R - 0.3f);
                for (int k = 0; k < 2; k++) mb.Box(new Vector3(sx * (halfW - 0.18f), 0.5f + k * 0.32f, stepZ), new Vector3(0.36f, 0.04f, 0.42f), MatSlot.Trim);
                if (d.mirrors)
                {
                    var head = new Vector3(sx * (halfW + 0.28f), cb + ch * 0.5f, cz1 - 0.05f);
                    mb.Block(head, new Vector3(0.06f, 0.45f, 0.18f), 0.02f, MatSlot.Trim);
                    mb.Beam(new Vector3(sx * (halfW - 0.05f), head.y + 0.18f, cz1 - 0.08f), head + Vector3.up * 0.18f, 0.03f, 0.03f, MatSlot.Trim);
                    mb.Beam(new Vector3(sx * (halfW - 0.05f), head.y - 0.18f, cz1 - 0.08f), head - Vector3.up * 0.18f, 0.03f, 0.03f, MatSlot.Trim);
                }
            }
            if (d.bullBar)
                mb.Tube(new[] { new Vector3(-halfW + 0.2f, R - 0.15f, zF + 0.08f), new Vector3(-halfW + 0.25f, R + 0.45f, zF + 0.12f), new Vector3(halfW - 0.25f, R + 0.45f, zF + 0.12f), new Vector3(halfW - 0.2f, R - 0.15f, zF + 0.08f) }, 0.04f, MatSlot.Chrome);
            if (d.spoiler)
                Slab(mb, new Vector3(0f, H - 0.02f, cz1 - 0.35f), new Vector3(0f, H + 0.6f, cz0 + 0.25f), W * 0.9f, 0.05f, 0.02f, MatSlot.Paint, 0.92f);
            if (d.lightBar)
                for (int i = 0; i < 5; i++)
                    mb.Block(new Vector3(Mathf.Lerp(-W * 0.35f, W * 0.35f, i / 4f), H + 0.06f, cz1 - 0.15f), new Vector3(0.18f, 0.1f, 0.08f), 0.02f, MatSlot.HeadLight);

            // exhaust stacks, fuel tanks / skirts
            var stackX = d.dualExhaust ? Sides : new[] { 1f };
            foreach (var sx in stackX)
            {
                var b = new Vector3(sx * (halfW - 0.16f), cb - 0.2f, cz0 - 0.12f);
                mb.Cylinder(b, b + Vector3.up * (H - cb + 0.6f), 0.07f, MatSlot.Chrome, 10);
            }
            float tz0 = zFA - R - 0.25f, tz1 = zR1 + Rr + 0.2f;
            if (tz0 - tz1 > 0.5f)
            {
                if (d.sideSkirts)
                {
                    foreach (var sx in Sides)
                        mb.Block(new Vector3(sx * (halfW - 0.05f), R * 0.9f, (tz0 + tz1) * 0.5f), new Vector3(0.06f, R * 1.1f, tz0 - tz1), 0.02f, MatSlot.Paint);
                }
                else
                {
                    float tl = Mathf.Min(1.4f, tz0 - tz1);
                    mb.Cylinder(new Vector3(halfW - 0.33f, R + 0.05f, tz0), new Vector3(halfW - 0.33f, R + 0.05f, tz0 - tl), 0.3f, MatSlot.Chrome, 16);
                    mb.Block(new Vector3(-(halfW - 0.33f), R + 0.05f, tz0 - 0.4f), new Vector3(0.5f, 0.5f, 0.7f), 0.03f, MatSlot.Trim);
                }
            }

            // rear end
            mb.Box(new Vector3(0f, R + 0.2f, zB + 0.12f), new Vector3(W * 0.98f, 0.14f, 0.12f), MatSlot.Trim);
            foreach (var sx in Sides)
            {
                mb.Block(new Vector3(sx * (halfW - 0.18f), R + 0.2f, zB + 0.05f), new Vector3(0.26f, 0.1f, 0.06f), 0.02f, MatSlot.TailLight);
                float trackR = halfW - ww * 0.78f - 0.03f;
                mb.Box(new Vector3(sx * trackR, 0.5f, zR2 - Rr - 0.18f), new Vector3(ww * 1.6f, 0.55f, 0.02f), MatSlot.Trim);
            }

            // ---- rear body by variant
            float bz0 = zB + 0.05f, bz1 = cz0 - 0.25f, blen = bz1 - bz0;
            if (v == 0)
            {
                float fz = (zR1 + zR2) * 0.5f + 0.25f;
                mb.Block(new Vector3(0f, (frameTop + bodyBase) * 0.5f - 0.05f, fz), new Vector3(1.0f, bodyBase - frameTop + 0.1f, 1.0f), 0.03f, MatSlot.Trim);
                mb.Cylinder(new Vector3(0f, bodyBase - 0.05f, fz), new Vector3(0f, bodyBase + 0.04f, fz), 0.55f, MatSlot.Trim, 16);
                mb.Box(new Vector3(0f, bodyBase + 0.045f, fz - 0.35f), new Vector3(0.18f, 0.01f, 0.5f), MatSlot.Chrome);
                foreach (var sx in Sides)
                {
                    float trackR = halfW - ww * 0.78f - 0.03f;
                    foreach (var az in new[] { zR1, zR2 })
                        mb.ArcBand(new Vector3(0f, Rr, az), sx * trackR - ww * 0.85f, sx * trackR + ww * 0.85f, Rr + 0.08f, Rr + 0.12f, 35f, 145f, MatSlot.Trim, 8);
                }
                mb.Box(new Vector3(0f, frameTop + 0.02f, cz0 - 0.35f), new Vector3(W * 0.5f, 0.03f, 0.5f), MatSlot.Chrome);
            }
            else if (v == 1)
            {
                float bh = 1.05f, bw = W * 0.98f, wt = 0.08f;
                mb.Box(new Vector3(0f, bodyBase + 0.05f, bz0 + blen * 0.5f), new Vector3(bw, 0.1f, blen), MatSlot.Accent);
                foreach (var sx in Sides)
                {
                    mb.Block(new Vector3(sx * (bw * 0.5f - wt * 0.5f), bodyBase + bh * 0.5f, bz0 + blen * 0.5f), new Vector3(wt, bh, blen), 0.02f, MatSlot.Accent);
                    for (float z = bz0 + 0.4f; z < bz1 - 0.2f; z += 0.8f)
                        mb.Box(new Vector3(sx * (bw * 0.5f + 0.02f), bodyBase + bh * 0.5f, z), new Vector3(0.04f, bh, 0.1f), MatSlot.Accent);
                }
                mb.Block(new Vector3(0f, bodyBase + (bh + 0.25f) * 0.5f, bz1 - wt * 0.5f), new Vector3(bw, bh + 0.25f, wt), 0.02f, MatSlot.Accent);
                mb.Box(new Vector3(0f, bodyBase + bh + 0.22f, bz1 + 0.25f), new Vector3(bw * 0.9f, 0.05f, 0.5f), MatSlot.Accent);
                mb.Block(new Vector3(0f, bodyBase + bh * 0.5f, bz0 + wt * 0.5f), new Vector3(bw, bh, wt), 0.02f, MatSlot.Accent);
                mb.Cylinder(new Vector3(0f, frameTop, bz1 - 0.15f), new Vector3(0f, bodyBase + 0.05f, bz1 - 0.35f), 0.09f, MatSlot.Chrome, 10);
                res.AddCollider(new Vector3(0f, bodyBase + bh * 0.5f, bz0 + blen * 0.5f), new Vector3(bw, bh, blen));
            }
            else if (v == 2)
            {
                mb.Box(new Vector3(0f, bodyBase + 0.07f, bz0 + blen * 0.5f), new Vector3(W, 0.14f, blen), MatSlot.Accent);
                foreach (var sx in Sides)
                    for (float z = bz0 + 0.15f; z < bz1; z += 0.6f)
                        mb.Box(new Vector3(sx * (halfW - 0.03f), bodyBase + 0.3f, z), new Vector3(0.05f, 0.45f, 0.05f), MatSlot.Trim);
                float rh = 1.2f;
                foreach (var sx in Sides) mb.Box(new Vector3(sx * (halfW - 0.06f), bodyBase + rh * 0.5f, bz1 - 0.05f), new Vector3(0.1f, rh, 0.1f), MatSlot.Trim);
                for (int i = 1; i <= 4; i++) mb.Box(new Vector3(0f, bodyBase + rh * i / 4f, bz1 - 0.05f), new Vector3(W - 0.15f, 0.06f, 0.06f), MatSlot.Trim);
                // a load
                mb.Block(new Vector3(0f, bodyBase + 0.14f + 0.45f, bz0 + blen * 0.45f), new Vector3(W * 0.8f, 0.9f, blen * 0.55f), 0.1f, MatSlot.Seat);
                res.AddCollider(new Vector3(0f, bodyBase + 0.5f, bz0 + blen * 0.5f), new Vector3(W, 1.0f, blen));
            }
            else
            {
                float tr = Mathf.Min(halfW * 0.92f, (H - bodyBase) * 0.45f + 0.2f);
                float cap = tr * 0.35f;
                var prof = new List<Vector2>();
                for (int i = 0; i <= 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 0.5f;
                    prof.Add(new Vector2(-blen * 0.5f + cap * (1f - Mathf.Cos(a)), Mathf.Max(0.001f, tr * Mathf.Sin(a))));
                }
                for (int i = 6; i >= 0; i--)
                {
                    float a = i / 6f * Mathf.PI * 0.5f;
                    prof.Add(new Vector2(blen * 0.5f - cap * (1f - Mathf.Cos(a)), Mathf.Max(0.001f, tr * Mathf.Sin(a))));
                }
                var tc = new Vector3(0f, bodyBase + tr + 0.05f, bz0 + blen * 0.5f);
                mb.Lathe(prof, true, tc, Quaternion.Euler(0f, 90f, 0f), MatSlot.Accent, 20);
                for (int i = 0; i < 3; i++)
                {
                    float z = Mathf.Lerp(bz0 + 0.5f, bz1 - 0.5f, i / 2f);
                    mb.Block(new Vector3(0f, bodyBase + 0.15f, z), new Vector3(W * 0.6f, 0.3f, 0.2f), 0.02f, MatSlot.Trim);
                    mb.Cylinder(new Vector3(0f, tc.y + tr - 0.02f, z), new Vector3(0f, tc.y + tr + 0.08f, z), 0.25f, MatSlot.Trim, 10);
                }
                mb.Box(new Vector3(0f, tc.y + tr + 0.03f, tc.z), new Vector3(0.45f, 0.03f, blen * 0.8f), MatSlot.Trim);
                res.AddCollider(tc, new Vector3(tr * 2f, tr * 2f, blen));
            }

            // wheels: steered front axle, driven rear tandem
            float trackF = halfW - ww * 0.5f - 0.03f, trackRr = halfW - ww * 0.78f - 0.03f;
            foreach (var sx in Sides)
            {
                res.wheels.Add(new WheelSpec { position = new Vector3(sx * trackF, R, zFA), radius = R, width = ww, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, steer = true, drive = d.drive == DriveType.All, left = sx < 0, knobby = d.offroadTires });
                foreach (var az in new[] { zR1, zR2 })
                    res.wheels.Add(new WheelSpec { position = new Vector3(sx * trackRr, Rr, az), radius = Rr, width = ww * 1.55f, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, drive = true, left = sx < 0, knobby = d.offroadTires });
            }
            res.AddCollider(new Vector3(0f, (cb + H) * 0.5f, (cz0 + cz1) * 0.5f), new Vector3(W, H - cb, cabLen));
            res.AddCollider(new Vector3(0f, (R * 0.6f + frameTop) * 0.5f + 0.1f, (zB + cz1) * 0.5f), new Vector3(W * 0.5f, frameTop - R * 0.6f, cz1 - zB));
            res.centerOfMassHeight = R + 0.4f;
        }

        // ================================================================== TRACTOR
        public static void BuildTractor(VehicleDefinition d, VehicleBuildResult res)
        {
            var mb = res.body;
            bool cab = d.variant == 0;
            float L = d.length, W = d.width, H = d.height;
            float Rf = d.wheelRadius, Rr = d.wheelRadius * 1.75f * d.rearWheelScale;
            float wwF = d.wheelWidth, wwR = d.wheelWidth * 1.8f;
            float zF = L * 0.5f, zB = -L * 0.5f;
            float zRA = zB + Rr + 0.2f, zFA = zF - Rf - 0.35f;
            float trackR = W * 0.5f - wwR * 0.5f, trackF = Mathf.Min(W * 0.36f, trackR - 0.05f);
            float innerR = trackR - wwR * 0.5f;
            float hoodY = Rf + 0.72f, hoodH = 0.55f;
            float floorY = Rr + 0.12f;

            // engine block / chassis
            mb.Block(new Vector3(0f, Rf + 0.15f, (zRA + 0.3f + zF - 0.2f) * 0.5f), new Vector3(0.5f, 0.55f, zF - 0.5f - zRA), 0.05f, MatSlot.Trim);
            // hood
            float hz0 = zRA + 0.8f, hz1 = zF - 0.08f;
            mb.Block(new Vector3(0f, hoodY, (hz0 + hz1) * 0.5f), new Vector3(0.78f, hoodH, hz1 - hz0), Mathf.Lerp(0.04f, 0.16f, d.bodyRoundness), MatSlot.Paint, 0.9f);
            mb.Box(new Vector3(0f, hoodY - 0.02f, hz1 + 0.005f), new Vector3(0.6f, hoodH * 0.75f, 0.02f), MatSlot.Trim);
            for (int i = 0; i < 5; i++) mb.Box(new Vector3(0f, hoodY - hoodH * 0.3f + i * hoodH * 0.14f, hz1 + 0.018f), new Vector3(0.56f, 0.02f, 0.01f), MatSlot.Chrome);
            foreach (var sx in Sides)
            {
                var hl = new Vector3(sx * 0.3f, hoodY + 0.12f, hz1 + 0.01f);
                mb.Block(hl, new Vector3(0.12f, 0.08f, 0.05f), 0.02f, MatSlot.HeadLight);
                res.headlights.Add(hl + Vector3.forward * 0.04f);
                mb.Box(new Vector3(sx * 0.395f, hoodY, (hz0 + hz1) * 0.5f), new Vector3(0.01f, hoodH * 0.35f, (hz1 - hz0) * 0.6f), MatSlot.Trim);
            }
            // front axle, weights
            mb.Beam(new Vector3(-trackF + wwF * 0.4f, Rf, zFA), new Vector3(trackF - wwF * 0.4f, Rf, zFA), 0.14f, 0.14f, MatSlot.Trim);
            mb.Block(new Vector3(0f, Rf + 0.05f, zFA), new Vector3(0.4f, 0.3f, 0.35f), 0.03f, MatSlot.Trim);
            if (d.bullBar)
            {
                for (int i = 0; i < 6; i++) mb.Box(new Vector3(0f, Rf + 0.05f, zF + 0.03f + i * 0.07f), new Vector3(0.95f, 0.36f, 0.055f), MatSlot.Trim);
            }
            else mb.Block(new Vector3(0f, Rf + 0.02f, zF - 0.02f), new Vector3(0.6f, 0.2f, 0.1f), 0.02f, MatSlot.Trim);
            if (d.fenders)
                foreach (var sx in Sides)
                    mb.ArcBand(new Vector3(0f, Rf, zFA), sx * trackF - wwF * 0.6f, sx * trackF + wwF * 0.6f, Rf + 0.06f, Rf + 0.09f, 20f, 160f, MatSlot.Paint, 10);

            // rear axle housing + fenders + floor
            mb.Block(new Vector3(0f, Rr, zRA), new Vector3(0.85f, 0.65f, 0.7f), 0.08f, MatSlot.Trim);
            foreach (var sx in Sides)
            {
                mb.Cylinder(new Vector3(sx * 0.4f, Rr, zRA), new Vector3(sx * (innerR - 0.02f), Rr, zRA), 0.1f, MatSlot.Trim, 10, true, 0.08f);
                mb.ArcBand(new Vector3(0f, Rr, zRA), sx > 0 ? innerR - 0.04f : -trackR - wwR * 0.5f - 0.05f, sx > 0 ? trackR + wwR * 0.5f + 0.05f : -innerR + 0.04f,
                           Rr + 0.07f, Rr + 0.11f, 0f, 180f, MatSlot.Paint, 14);
                mb.Box(new Vector3(sx * (innerR - 0.02f), Rr + 0.3f, zRA), new Vector3(0.03f, 0.6f, 2f * Rr * 0.9f), MatSlot.Paint);
            }
            mb.Box(new Vector3(0f, floorY, zRA + 0.15f), new Vector3(2f * innerR - 0.1f, 0.06f, 1.4f), MatSlot.Trim);

            // seat, dash, steering wheel
            var seat = new Vector3(0f, floorY + 0.45f, zRA - 0.05f);
            mb.Block(seat, new Vector3(0.5f, 0.12f, 0.45f), 0.04f, MatSlot.Seat);
            mb.Block(seat + new Vector3(0f, 0.3f, -0.25f), new Vector3(0.5f, 0.5f, 0.1f), 0.04f, Quaternion.Euler(-10f, 0f, 0f), MatSlot.Seat);
            mb.Cylinder(new Vector3(0f, floorY, seat.z), seat - Vector3.up * 0.05f, 0.05f, MatSlot.Trim, 8);
            mb.Block(new Vector3(0f, floorY + 0.4f, hz0 - 0.05f), new Vector3(0.6f, 0.7f, 0.25f), 0.05f, MatSlot.Paint, 0.85f);
            var colBase = new Vector3(0f, floorY + 0.55f, hz0 - 0.15f);
            var colTop = new Vector3(0f, floorY + 0.95f, seat.z + 0.45f);
            mb.Cylinder(colBase, colTop, 0.025f, MatSlot.Trim, 8);
            res.SetSteerPivot(colTop, -(colTop - colBase).normalized, Vector3.up);
            OpenVehicleBuilder.SteeringWheel(res, colTop, 0.2f);

            // exhaust + air intake
            var ex = new Vector3(0.25f, hoodY + hoodH * 0.45f, hz0 + 0.35f);
            mb.Cylinder(ex, new Vector3(ex.x, H - (cab ? 0.05f : 0.3f), ex.z), 0.05f, MatSlot.Chrome, 10);
            mb.Cylinder(new Vector3(ex.x, H - (cab ? 0.05f : 0.3f), ex.z), new Vector3(ex.x, H + 0.05f - (cab ? 0.05f : 0.3f), ex.z - 0.05f), 0.055f, MatSlot.Trim, 10);
            mb.Cylinder(new Vector3(-0.25f, hoodY + hoodH * 0.45f, hz0 + 0.35f), new Vector3(-0.25f, hoodY + hoodH * 0.45f + 0.4f, hz0 + 0.35f), 0.07f, MatSlot.Trim, 10);
            if (d.dualExhaust) mb.Cylinder(new Vector3(-0.25f, hoodY + hoodH * 0.45f + 0.4f, hz0 + 0.35f), new Vector3(-0.25f, hoodY + hoodH * 0.45f + 0.5f, hz0 + 0.35f), 0.09f, MatSlot.Chrome, 10);

            // 3-point hitch
            foreach (var sx in Sides) mb.Beam(new Vector3(sx * 0.25f, Rr - 0.25f, zRA - 0.3f), new Vector3(sx * 0.4f, 0.45f, zB - 0.05f), 0.06f, 0.06f, MatSlot.Trim);
            mb.Beam(new Vector3(0f, Rr + 0.2f, zRA - 0.35f), new Vector3(0f, Rr + 0.05f, zB - 0.05f), 0.06f, 0.06f, MatSlot.Trim);
            foreach (var sx in Sides) mb.Block(new Vector3(sx * (innerR - 0.2f), Rr + 0.45f, zB + 0.18f), new Vector3(0.1f, 0.08f, 0.04f), 0.01f, MatSlot.TailLight);

            // cab or roll bar
            float cw = Mathf.Min(W * 0.5f - 0.12f, innerR + 0.25f);
            float cz0 = zRA - 0.55f, cz1 = zRA + 0.85f;
            if (cab)
            {
                float postR = 0.04f;
                var corners = new[] { new Vector3(-cw, 0, cz0), new Vector3(cw, 0, cz0), new Vector3(-cw, 0, cz1), new Vector3(cw, 0, cz1) };
                foreach (var c in corners) mb.Cylinder(new Vector3(c.x, floorY, c.z), new Vector3(c.x, H - 0.12f, c.z), postR, MatSlot.Trim, 8);
                MatSlot roofSlot = d.twoToneRoof ? MatSlot.Paint : MatSlot.Accent;
                mb.Block(new Vector3(0f, H - 0.07f, (cz0 + cz1) * 0.5f), new Vector3(2f * cw + 0.2f, 0.14f, cz1 - cz0 + 0.22f), 0.06f, roofSlot);
                float gTop = H - 0.14f;
                float fBot = floorY + 0.15f, sBot = Mathf.Max(floorY + 0.35f, 2f * Rr + 0.14f);
                mb.Box(new Vector3(0f, (fBot + gTop) * 0.5f, cz1), new Vector3(2f * cw - 0.06f, gTop - fBot, 0.02f), MatSlot.Glass);
                mb.Box(new Vector3(0f, (sBot + gTop) * 0.5f, cz0), new Vector3(2f * cw - 0.06f, gTop - sBot, 0.02f), MatSlot.Glass);
                foreach (var sx in Sides) mb.Box(new Vector3(sx * cw, (sBot + gTop) * 0.5f, (cz0 + cz1) * 0.5f), new Vector3(0.02f, gTop - sBot, cz1 - cz0 - 0.06f), MatSlot.Glass);
                if (d.lightBar)
                    foreach (var sx in Sides)
                        foreach (var z in new[] { cz1 + 0.1f, cz0 - 0.1f })
                            mb.Block(new Vector3(sx * cw * 0.6f, H - 0.07f, z), new Vector3(0.14f, 0.1f, 0.06f), 0.02f, MatSlot.HeadLight);
                if (d.mirrors)
                    foreach (var sx in Sides)
                    {
                        var head = new Vector3(sx * (cw + 0.32f), H - 0.55f, cz1 - 0.05f);
                        mb.Beam(new Vector3(sx * cw, H - 0.45f, cz1), head, 0.025f, 0.025f, MatSlot.Trim);
                        mb.Block(head, new Vector3(0.04f, 0.22f, 0.14f), 0.02f, MatSlot.Trim);
                    }
                res.AddCollider(new Vector3(0f, (floorY + H) * 0.5f, (cz0 + cz1) * 0.5f), new Vector3(2f * cw, H - floorY, cz1 - cz0));
            }
            else
            {
                float rx = cw * 0.75f, rz = zRA - 0.45f;
                mb.Tube(new[] { new Vector3(-rx, floorY, rz), new Vector3(-rx, H - 0.4f, rz), new Vector3(-rx + 0.15f, H - 0.3f, rz), new Vector3(rx - 0.15f, H - 0.3f, rz), new Vector3(rx, H - 0.4f, rz), new Vector3(rx, floorY, rz) }, 0.045f, MatSlot.Accent);
                if (d.lightBar) foreach (var sx in Sides) mb.Block(new Vector3(sx * rx * 0.6f, H - 0.3f, rz + 0.07f), new Vector3(0.14f, 0.1f, 0.06f), 0.02f, MatSlot.HeadLight);
            }

            res.wheels.Add(new WheelSpec { position = new Vector3(-trackF, Rf, zFA), radius = Rf, width = wwF, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, steer = true, drive = d.drive == DriveType.All, left = true, knobby = true });
            res.wheels.Add(new WheelSpec { position = new Vector3(trackF, Rf, zFA), radius = Rf, width = wwF, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, steer = true, drive = d.drive == DriveType.All, knobby = true });
            res.wheels.Add(new WheelSpec { position = new Vector3(-trackR, Rr, zRA), radius = Rr, width = wwR, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, drive = true, left = true, knobby = true });
            res.wheels.Add(new WheelSpec { position = new Vector3(trackR, Rr, zRA), radius = Rr, width = wwR, rimFactor = d.rimSize, style = d.rimStyle, spokes = d.spokeCount, drive = true, knobby = true });

            res.AddCollider(new Vector3(0f, (Rf * 0.5f + hoodY + hoodH * 0.5f) * 0.5f, (zRA - 0.4f + zF) * 0.5f), new Vector3(0.85f, hoodY + hoodH * 0.5f - Rf * 0.5f, zF - zRA + 0.4f));
            res.centerOfMassHeight = Rf + 0.25f;
        }

        static void Slab(MeshBuilder mb, Vector3 a, Vector3 b, float width, float thick, float radius, MatSlot s, float topScale = 1f)
        {
            Vector3 along = b - a;
            float len = along.magnitude;
            along /= len;
            Vector3 perp = Vector3.Cross(Vector3.right, along).normalized;
            mb.Block((a + b) * 0.5f, new Vector3(width, len, thick), radius, Quaternion.LookRotation(perp, along), s, topScale);
        }
    }
}
