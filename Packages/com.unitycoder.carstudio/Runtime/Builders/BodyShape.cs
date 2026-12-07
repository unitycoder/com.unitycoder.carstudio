using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// Describes a lofted lower body: top & bottom height along Z, plan half width, wheel arches.
    /// Shared by car-like vehicles and the tuk-tuk.
    /// </summary>
    public class BodyShape
    {
        public float zB, zF;                 // rear / front end
        public Profile top = new Profile();
        public float clearance;
        public float endRiseFront = 0.08f, endRiseRear = 0.06f;
        public float topRadius = 0.12f, bottomRadius = 0.03f;
        public float topNarrow = 0.97f;
        public Func<float, float> halfWidth;
        public readonly List<Vector3> arches = new List<Vector3>(); // (z, centerY, radius)
        public readonly List<float> extraZ = new List<float>();

        public float Top(float z) => top.Eval(z);
        public float HalfW(float z) => halfWidth(z);

        public float Bottom(float z)
        {
            float b = clearance;
            float span = Mathf.Min(0.4f, (zF - zB) * 0.12f);
            b += endRiseFront * Smooth((z - (zF - span)) / span);
            b += endRiseRear * Smooth(((zB + span) - z) / span);
            foreach (var a in arches)
            {
                float dz = Mathf.Abs(z - a.x);
                if (dz < a.z) b = Mathf.Max(b, a.y + Mathf.Sqrt(a.z * a.z - dz * dz));
            }
            return Mathf.Min(b, Top(z) - 0.08f);
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        public static Func<float, float> RoundedPlan(float zB, float zF, float halfW, float rFront, float rRear)
        {
            return z =>
            {
                float s = 0f;
                float dF = zF - z;
                if (dF < rFront) { float e = rFront - dF; s = Mathf.Max(s, rFront - Mathf.Sqrt(Mathf.Max(0f, rFront * rFront - e * e))); }
                float dR = z - zB;
                if (dR < rRear) { float e = rRear - dR; s = Mathf.Max(s, rRear - Mathf.Sqrt(Mathf.Max(0f, rRear * rRear - e * e))); }
                return halfW - s;
            };
        }

        public bool lowPoly;

        public List<float> Samples(int uniform, float planRF, float planRR)
        {
            int planN = lowPoly ? 3 : 7, spanN = lowPoly ? 2 : 4, archN = lowPoly ? 6 : 14;
            if (lowPoly) uniform = Mathf.Max(8, uniform / 3);
            var zs = new List<float>();
            for (int i = 0; i <= uniform; i++) zs.Add(Mathf.Lerp(zB, zF, i / (float)uniform));
            for (int i = 1; i < planN; i++)
            {
                float k = 1f - Mathf.Cos(i / (float)planN * Mathf.PI * 0.5f);
                zs.Add(zF - planRF * k);
                zs.Add(zB + planRR * k);
            }
            float span = Mathf.Min(0.4f, (zF - zB) * 0.12f);
            for (int i = 1; i < spanN; i++) { zs.Add(zF - span * i / (float)spanN); zs.Add(zB + span * i / (float)spanN); }
            foreach (var a in arches)
            {
                const float eps = 0.004f;
                zs.Add(a.x - a.z - eps); zs.Add(a.x + a.z + eps);
                zs.Add(a.x - a.z + eps); zs.Add(a.x + a.z - eps);
                for (int i = 1; i < archN; i++)
                {
                    float ang = Mathf.Lerp(0f, Mathf.PI, i / (float)archN);
                    zs.Add(a.x - Mathf.Cos(ang) * a.z);
                }
            }
            zs.AddRange(extraZ);
            return Clean(zs, zB, zF);
        }

        public static List<float> Clean(List<float> zs, float min, float max)
        {
            zs.Sort();
            var o = new List<float>();
            foreach (var z in zs)
            {
                if (z < min - 1e-5f || z > max + 1e-5f) continue;
                if (o.Count > 0 && z - o[o.Count - 1] < 0.003f) continue;
                o.Add(Mathf.Clamp(z, min, max));
            }
            if (o.Count > 0 && Mathf.Abs(o[o.Count - 1] - max) > 1e-4f) o.Add(max);
            return o;
        }

        public void Build(MeshBuilder mb, MatSlot slot, float planRF, float planRR, int cornerSeg = 4)
        {
            lowPoly = mb.lowPoly;
            var secs = new List<Section>();
            foreach (var z in Samples(44, planRF, planRR))
            {
                float hw = HalfW(z);
                float y1 = Top(z), y0 = Bottom(z);
                secs.Add(new Section(z, y0, y1, hw, hw * topNarrow, bottomRadius, topRadius));
            }
            mb.Loft(secs, cornerSeg, slot, true, true);
        }
    }
}
