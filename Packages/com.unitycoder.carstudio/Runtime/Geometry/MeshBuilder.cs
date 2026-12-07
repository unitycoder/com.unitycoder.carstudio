using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityCoder.CarStudio
{
    /// <summary>Material slots used by every generated vehicle mesh.</summary>
    public enum MatSlot { Paint, Accent, Glass, Trim, Chrome, Tire, Rim, HeadLight, TailLight, Seat }

    /// <summary>One cross-section of a loft (rounded, optionally tapered rectangle in the XY plane at depth z).</summary>
    public struct Section
    {
        public float z;      // position along loft axis
        public float x;      // horizontal center offset
        public float y0, y1; // bottom / top
        public float wb, wt; // half width at bottom / top
        public float rb, rt; // corner radius bottom / top

        public Section(float z, float y0, float y1, float wb, float wt, float rb, float rt, float x = 0f)
        {
            this.z = z; this.y0 = y0; this.y1 = y1; this.wb = wb; this.wt = wt; this.rb = rb; this.rt = rt; this.x = x;
        }
    }

    /// <summary>
    /// Small procedural mesh builder: primitives (box, rounded block, cylinder, sphere, loft, lathe)
    /// written into per-material triangle lists. Faces are auto-oriented outward using hints.
    /// </summary>
    public class MeshBuilder
    {
        public const int SlotCount = 10;

        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int>[] tris = new List<int>[SlotCount];
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        public Matrix4x4 matrix = Matrix4x4.identity;

        /// <summary>Low poly mode: fewer segments, chamfered instead of rounded corners and flat shading.</summary>
        public bool lowPoly;

        /// <summary>Segment count adjusted for low poly mode.</summary>
        public int Seg(int seg) => lowPoly ? Mathf.Max(Mathf.Min(seg, 5), seg / 2) : seg;

        public MeshBuilder()
        {
            for (int i = 0; i < SlotCount; i++) tris[i] = new List<int>();
        }

        public int VertexCount => verts.Count;
        public bool IsEmpty => verts.Count == 0;

        // ------------------------------------------------------------------ transform stack
        public void Push(Matrix4x4 m) { stack.Push(matrix); matrix = matrix * m; }
        public void Push(Vector3 pos, Quaternion rot) { Push(Matrix4x4.TRS(pos, rot, Vector3.one)); }
        public void Pop() { matrix = stack.Pop(); }

        // ------------------------------------------------------------------ low level
        public int V(Vector3 localPos)
        {
            Vector3 w = matrix.MultiplyPoint3x4(localPos);
            verts.Add(w);
            uvs.Add(new Vector2(w.z + w.x * 0.5f, w.y + w.x * 0.5f));
            return verts.Count - 1;
        }

        /// <summary>Adds a triangle, flipping it if its normal points away from the (local space) hint.</summary>
        public void Tri(MatSlot s, int a, int b, int c, Vector3 localHint)
        {
            Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            Vector3 h = matrix.MultiplyVector(localHint);
            var l = tris[(int)s];
            if (Vector3.Dot(n, h) >= 0f) { l.Add(a); l.Add(b); l.Add(c); }
            else { l.Add(a); l.Add(c); l.Add(b); }
        }

        public void Quad(MatSlot s, int a, int b, int c, int d, Vector3 localHint)
        {
            Tri(s, a, b, c, localHint);
            Tri(s, a, c, d, localHint);
        }

        // ------------------------------------------------------------------ box
        public void Box(Vector3 center, Vector3 size, Quaternion rot, MatSlot s)
        {
            Push(center, rot);
            Vector3 h = size * 0.5f;
            Face(new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z), s);
            Face(new Vector3(-h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z), s);
            Face(new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), s);
            Face(new Vector3(0, -h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), s);
            Face(new Vector3(0, 0, h.z), new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), s);
            Face(new Vector3(0, 0, -h.z), new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), s);
            Pop();
        }

        public void Box(Vector3 center, Vector3 size, MatSlot s) { Box(center, size, Quaternion.identity, s); }

        void Face(Vector3 c, Vector3 u, Vector3 v, MatSlot s)
        {
            int a = V(c - u - v), b = V(c - u + v), d = V(c + u + v), e = V(c + u - v);
            Quad(s, a, b, d, e, c);
        }

        /// <summary>Thin box between two points (beam / strut) with a square cross-section.</summary>
        public void Beam(Vector3 a, Vector3 b, float thickX, float thickY, MatSlot s)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-5f) return;
            Box((a + b) * 0.5f, new Vector3(thickX, thickY, len), Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.95f ? Vector3.forward : Vector3.up), s);
        }

        // ------------------------------------------------------------------ rounded block
        /// <summary>
        /// Box with rounded edges and corners (built as a loft along local Z).
        /// topScale narrows the top width (tapered seats, tanks, cabins).
        /// </summary>
        public void Block(Vector3 center, Vector3 size, float radius, Quaternion rot, MatSlot s, float topScale = 1f, int seg = 3)
        {
            if (lowPoly) seg = 1;
            Vector3 h = size * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(h.x * Mathf.Min(1f, topScale), Mathf.Min(h.y, h.z)));
            r = Mathf.Max(0f, r);
            var secs = new List<Section>();
            if (r < 1e-4f)
            {
                secs.Add(new Section(-h.z, -h.y, h.y, h.x, h.x * topScale, 0, 0));
                secs.Add(new Section(h.z, -h.y, h.y, h.x, h.x * topScale, 0, 0));
            }
            else
            {
                for (int i = 0; i <= seg; i++) secs.Add(BlockSection(-h.z + r * (1f - Mathf.Cos(i / (float)seg * Mathf.PI * 0.5f)), h, r, topScale));
                for (int i = seg; i >= 0; i--) secs.Add(BlockSection(h.z - r * (1f - Mathf.Cos(i / (float)seg * Mathf.PI * 0.5f)), h, r, topScale));
            }
            Push(center, rot);
            Loft(secs, seg, s, true, true);
            Pop();
        }

        public void Block(Vector3 center, Vector3 size, float radius, MatSlot s, float topScale = 1f)
        {
            Block(center, size, radius, Quaternion.identity, s, topScale);
        }

        static Section BlockSection(float z, Vector3 h, float r, float topScale)
        {
            float dz = h.z - Mathf.Abs(z);           // distance to the nearest end
            float e = Mathf.Max(0f, r - dz);
            float shrink = r - Mathf.Sqrt(Mathf.Max(0f, r * r - e * e));
            float cr = Mathf.Max(0f, r - shrink);
            return new Section(z, -h.y + shrink, h.y - shrink, h.x - shrink, h.x * topScale - shrink, cr, cr);
        }

        // ------------------------------------------------------------------ loft
        /// <summary>Ring of points for a section (counter-clockwise starting at bottom right).</summary>
        public static void SectionRing(Section sc, int cornerSeg, List<Vector2> outPts)
        {
            outPts.Clear();
            float y0 = sc.y0, y1 = Mathf.Max(sc.y1, sc.y0);
            float hgt = y1 - y0;
            float wb = Mathf.Max(0f, sc.wb), wt = Mathf.Max(0f, sc.wt);
            float rb = Mathf.Clamp(sc.rb, 0f, Mathf.Min(wb, hgt * 0.5f));
            float rt = Mathf.Clamp(sc.rt, 0f, Mathf.Min(wt, hgt * 0.5f));
            if (rb + rt > hgt) { float k = hgt / (rb + rt + 1e-6f); rb *= k; rt *= k; }
            Arc(outPts, sc.x + wb - rb, y0 + rb, rb, -90f, 0f, cornerSeg);
            Arc(outPts, sc.x + wt - rt, y1 - rt, rt, 0f, 90f, cornerSeg);
            Arc(outPts, sc.x - wt + rt, y1 - rt, rt, 90f, 180f, cornerSeg);
            Arc(outPts, sc.x - wb + rb, y0 + rb, rb, 180f, 270f, cornerSeg);
        }

        static void Arc(List<Vector2> pts, float cx, float cy, float r, float a0, float a1, int seg)
        {
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad;
                pts.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r));
            }
        }

        /// <summary>
        /// Lofts a list of sections along Z. Optional selector picks a material per triangle
        /// from its local centroid and outward normal (used for windows on cabins).
        /// </summary>
        public void Loft(IList<Section> secs, int cornerSeg, MatSlot s, bool capStart, bool capEnd,
                         Func<Vector3, Vector3, MatSlot> selector = null)
        {
            if (secs.Count < 2) return;
            if (lowPoly) cornerSeg = 1;
            int ringN = 4 * (cornerSeg + 1);
            var ring = new List<Vector2>(ringN);
            var idx = new int[secs.Count, ringN];
            var pts = new Vector3[secs.Count, ringN];
            for (int i = 0; i < secs.Count; i++)
            {
                SectionRing(secs[i], cornerSeg, ring);
                for (int k = 0; k < ringN; k++)
                {
                    var p = new Vector3(ring[k].x, ring[k].y, secs[i].z);
                    pts[i, k] = p;
                    idx[i, k] = V(p);
                }
            }

            for (int i = 0; i < secs.Count - 1; i++)
            {
                var sa = secs[i]; var sb = secs[i + 1];
                var axis = new Vector3((sa.x + sb.x) * 0.5f, (sa.y0 + sa.y1 + sb.y0 + sb.y1) * 0.25f, 0f);
                for (int k = 0; k < ringN; k++)
                {
                    int k2 = (k + 1) % ringN;
                    Vector3 c = (pts[i, k] + pts[i, k2] + pts[i + 1, k] + pts[i + 1, k2]) * 0.25f;
                    Vector3 hint = new Vector3(c.x - axis.x, c.y - axis.y, 0f);
                    if (hint.sqrMagnitude < 1e-10f) hint = Vector3.up;
                    MatSlot slot = s;
                    if (selector != null)
                    {
                        Vector3 n = Vector3.Cross(pts[i + 1, k] - pts[i, k], pts[i, k2] - pts[i, k]);
                        if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(pts[i + 1, k2] - pts[i, k2], pts[i, k2] - pts[i + 1, k]);
                        if (Vector3.Dot(n, hint) < 0f) n = -n;
                        slot = selector(c, n.normalized);
                    }
                    Quad(slot, idx[i, k], idx[i, k2], idx[i + 1, k2], idx[i + 1, k], hint);
                }
            }

            if (capStart) Cap(secs[0], cornerSeg, s, new Vector3(0, 0, secs[0].z - secs[1].z));
            if (capEnd) Cap(secs[secs.Count - 1], cornerSeg, s, new Vector3(0, 0, secs[secs.Count - 1].z - secs[secs.Count - 2].z));
        }

        void Cap(Section sc, int cornerSeg, MatSlot s, Vector3 hint)
        {
            var ring = new List<Vector2>();
            SectionRing(sc, cornerSeg, ring);
            int c = V(new Vector3(sc.x, (sc.y0 + sc.y1) * 0.5f, sc.z));
            int first = verts.Count;
            for (int k = 0; k < ring.Count; k++) V(new Vector3(ring[k].x, ring[k].y, sc.z));
            for (int k = 0; k < ring.Count; k++) Tri(s, c, first + k, first + (k + 1) % ring.Count, hint);
        }

        // ------------------------------------------------------------------ cylinder / tube
        public void Cylinder(Vector3 a, Vector3 b, float r, MatSlot s, int seg = 8, bool caps = true, float r2 = -1f)
        {
            if (r2 < 0f) r2 = r;
            seg = Seg(seg);
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-5f) return;
            d /= len;
            Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 v = Vector3.Cross(d, u);
            int baseA = verts.Count;
            for (int i = 0; i < seg; i++)
            {
                float t = i / (float)seg * Mathf.PI * 2f;
                Vector3 o = u * Mathf.Cos(t) + v * Mathf.Sin(t);
                V(a + o * r);
                V(b + o * r2);
            }
            for (int i = 0; i < seg; i++)
            {
                int j = (i + 1) % seg;
                float t = (i + 0.5f) / seg * Mathf.PI * 2f;
                Vector3 o = u * Mathf.Cos(t) + v * Mathf.Sin(t);
                Quad(s, baseA + i * 2, baseA + j * 2, baseA + j * 2 + 1, baseA + i * 2 + 1, o);
            }
            if (!caps) return;
            DiscCap(a, u, v, r, seg, -d, s);
            DiscCap(b, u, v, r2, seg, d, s);
        }

        void DiscCap(Vector3 c, Vector3 u, Vector3 v, float r, int seg, Vector3 n, MatSlot s)
        {
            int ci = V(c);
            int first = verts.Count;
            for (int i = 0; i < seg; i++)
            {
                float t = i / (float)seg * Mathf.PI * 2f;
                V(c + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * r);
            }
            for (int i = 0; i < seg; i++) Tri(s, ci, first + i, first + (i + 1) % seg, n);
        }

        /// <summary>Polyline tube through points (handlebars, exhaust pipes, roll cages).</summary>
        public void Tube(IList<Vector3> pts, float r, MatSlot s, int seg = 8)
        {
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Cylinder(pts[i], pts[i + 1], r, s, seg, false);
                if (i > 0) Sphere(pts[i], Vector3.one * r, Quaternion.identity, s, seg); // joint
            }
            // end caps
            if (pts.Count >= 2)
            {
                Sphere(pts[0], Vector3.one * r, Quaternion.identity, s, seg);
                Sphere(pts[pts.Count - 1], Vector3.one * r, Quaternion.identity, s, seg);
            }
        }

        // ------------------------------------------------------------------ sphere / ellipsoid
        public void Sphere(Vector3 c, Vector3 radii, Quaternion rot, MatSlot s, int seg = 10)
        {
            seg = Mathf.Max(4, Seg(seg));
            int rings = Mathf.Max(2, seg / 2);
            Push(c, rot);
            int first = verts.Count;
            for (int y = 0; y <= rings; y++)
            {
                float phi = y / (float)rings * Mathf.PI;
                for (int x = 0; x <= seg; x++)
                {
                    float th = x / (float)seg * Mathf.PI * 2f;
                    V(new Vector3(Mathf.Sin(phi) * Mathf.Cos(th) * radii.x, Mathf.Cos(phi) * radii.y, Mathf.Sin(phi) * Mathf.Sin(th) * radii.z));
                }
            }
            int row = seg + 1;
            for (int y = 0; y < rings; y++)
            {
                for (int x = 0; x < seg; x++)
                {
                    int a = first + y * row + x;
                    float phi = (y + 0.5f) / rings * Mathf.PI, th = (x + 0.5f) / seg * Mathf.PI * 2f;
                    var hint = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    Quad(s, a, a + 1, a + row + 1, a + row, hint);
                }
            }
            Pop();
        }

        // ------------------------------------------------------------------ lathe (revolve around local X)
        /// <summary>
        /// Revolves a 2D profile (x = axial position along local X, y = radius) around the local X axis.
        /// Angles are degrees, 0 = +Z (forward), 90 = +Y (up). Partial revolutions get end caps if closed.
        /// For closed profiles orientation is automatic; open profiles face the "left" side of travel
        /// unless flip is set.
        /// </summary>
        public void Lathe(IList<Vector2> profile, bool closed, Vector3 center, Quaternion rot, MatSlot s,
                          int seg = 16, float a0 = 0f, float a1 = 360f, bool flip = false)
        {
            int n = profile.Count;
            if (n < 2) return;
            bool full = Mathf.Abs(a1 - a0) >= 359.9f;
            int steps = full ? Seg(seg) : Mathf.Max(2, Seg(seg));
            int cols = full ? steps : steps + 1;

            float sign = flip ? -1f : 1f;
            if (closed)
            {
                float area = 0f;
                for (int i = 0; i < n; i++) { var p = profile[i]; var q = profile[(i + 1) % n]; area += p.x * q.y - q.x * p.y; }
                sign = area > 0f ? -1f : 1f; // make left-normals point outward
            }

            Push(center, rot);
            int first = verts.Count;
            for (int c = 0; c < cols; c++)
            {
                float a = Mathf.Lerp(a0, a1, c / (float)steps) * Mathf.Deg2Rad;
                float sa = Mathf.Sin(a), ca = Mathf.Cos(a);
                for (int i = 0; i < n; i++) V(new Vector3(profile[i].x, profile[i].y * sa, profile[i].y * ca));
            }
            int edges = closed ? n : n - 1;
            for (int c = 0; c < steps; c++)
            {
                int c2 = full ? (c + 1) % steps : c + 1;
                float am = Mathf.Lerp(a0, a1, (c + 0.5f) / steps) * Mathf.Deg2Rad;
                for (int i = 0; i < edges; i++)
                {
                    int i2 = (i + 1) % n;
                    Vector2 e = profile[i2] - profile[i];
                    Vector2 n2 = new Vector2(-e.y, e.x) * sign; // left normal (axial, radial)
                    var hint = new Vector3(n2.x, n2.y * Mathf.Sin(am), n2.y * Mathf.Cos(am));
                    // radial-only edges at radius 0 degenerate; still fine
                    Quad(s, first + c * n + i, first + c * n + i2, first + c2 * n + i2, first + c2 * n + i, hint);
                }
            }
            if (!full && closed)
            {
                LatheCap(profile, a0, s, -1f);
                LatheCap(profile, a1, s, 1f);
            }
            Pop();
        }

        void LatheCap(IList<Vector2> profile, float angle, MatSlot s, float dir)
        {
            float a = angle * Mathf.Deg2Rad;
            float sa = Mathf.Sin(a), ca = Mathf.Cos(a);
            // tangent direction of increasing angle
            var tangent = new Vector3(0f, ca, -sa) * dir;
            Vector2 cen = Vector2.zero;
            foreach (var p in profile) cen += p;
            cen /= profile.Count;
            int ci = V(new Vector3(cen.x, cen.y * sa, cen.y * ca));
            int first = verts.Count;
            foreach (var p in profile) V(new Vector3(p.x, p.y * sa, p.y * ca));
            for (int i = 0; i < profile.Count; i++) Tri(s, ci, first + i, first + (i + 1) % profile.Count, tangent);
        }

        /// <summary>Rounded rectangle profile in (axial, radial) space; handy for tires and fenders.</summary>
        public static List<Vector2> RoundRectProfile(float a0, float a1, float r0, float r1, float corner, int seg = 3)
        {
            var sc = new Section(0f, r0, r1, (a1 - a0) * 0.5f, (a1 - a0) * 0.5f, corner, corner, (a0 + a1) * 0.5f);
            var pts = new List<Vector2>();
            SectionRing(sc, seg, pts);
            return pts;
        }

        /// <summary>Partial ring band around local X (fenders, wheel arch flares).</summary>
        public void ArcBand(Vector3 center, float axialMin, float axialMax, float rIn, float rOut, float a0, float a1, MatSlot s, int seg = 12)
        {
            var prof = RoundRectProfile(axialMin, axialMax, rIn, rOut, Mathf.Min(rOut - rIn, axialMax - axialMin) * 0.3f, 2);
            Lathe(prof, true, center, Quaternion.identity, s, seg, a0, a1);
        }

        // ------------------------------------------------------------------ output
        /// <summary>Creates a Mesh with one submesh per used material slot. usedSlots maps submesh index → slot.</summary>
        public Mesh ToMesh(string name, out MatSlot[] usedSlots)
        {
            var mesh = new Mesh { name = name };
            var used = new List<MatSlot>();
            for (int i = 0; i < SlotCount; i++) if (tris[i].Count > 0) used.Add((MatSlot)i);
            List<Vector3> v = verts;
            List<Vector2> uv = uvs;
            var subTris = new List<int>[used.Count];
            for (int j = 0; j < used.Count; j++) subTris[j] = tris[(int)used[j]];
            if (lowPoly)
            {
                // flat shading: every triangle gets its own vertices
                v = new List<Vector3>(); uv = new List<Vector2>();
                for (int j = 0; j < used.Count; j++)
                {
                    var src = subTris[j];
                    var dst = new List<int>(src.Count);
                    foreach (int idx in src) { dst.Add(v.Count); v.Add(verts[idx]); uv.Add(uvs[idx]); }
                    subTris[j] = dst;
                }
            }
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = used.Count;
            for (int j = 0; j < used.Count; j++) mesh.SetTriangles(subTris[j], j, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            usedSlots = used.ToArray();
            return mesh;
        }

        /// <summary>Raw access for tests / exporters.</summary>
        public List<Vector3> Vertices => verts;
        public List<int> Triangles(MatSlot s) => tris[(int)s];

        public Bounds GetBounds()
        {
            if (verts.Count == 0) return new Bounds();
            var b = new Bounds(verts[0], Vector3.zero);
            foreach (var v in verts) b.Encapsulate(v);
            return b;
        }
    }
}
