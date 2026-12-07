using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Builds a wheel (tire + rim) around the local X axis, outer face toward +X.</summary>
    public static class WheelMesh
    {
        public static void Build(MeshBuilder mb, WheelSpec w, int seg = 22)
        {
            float R = w.radius, hw = w.width * 0.5f;
            bool wire = w.style == RimStyle.Wire;
            float rr = R * Mathf.Clamp(w.rimFactor, 0.3f, 0.95f);
            float rimDepth = wire ? Mathf.Max(0.012f, R * 0.045f) : R * 0.07f;

            // ---- tire
            float corner = Mathf.Min(hw, (R - rr) * 0.5f) * (w.knobby ? 0.75f : 0.6f);
            var tire = MeshBuilder.RoundRectProfile(-hw, hw, rr - 0.004f, R, corner, 3);
            mb.Lathe(tire, true, Vector3.zero, Quaternion.identity, MatSlot.Tire, seg);
            if (w.knobby)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * R / 0.075f), 10, 60);
                for (int i = 0; i < n; i++)
                {
                    var rot = Quaternion.AngleAxis(i * 360f / n, Vector3.right);
                    float ax = (i % 2 == 0 ? 1f : -1f) * hw * 0.42f;
                    mb.Box(rot * new Vector3(ax, 0f, R), new Vector3(hw * 0.75f, 0.045f, 0.028f), rot, MatSlot.Tire);
                }
            }

            // ---- rim barrel
            float barrelHalf = wire ? Mathf.Max(hw * 0.7f, 0.008f) : hw * 0.86f;
            var barrel = MeshBuilder.RoundRectProfile(-barrelHalf, barrelHalf, rr - rimDepth, rr + 0.006f, rimDepth * 0.25f, 1);
            mb.Lathe(barrel, true, Vector3.zero, Quaternion.identity, wire ? MatSlot.Chrome : MatSlot.Rim, seg);

            float af = hw * 0.55f; // axial position of the visible face
            float inner = rr - rimDepth * 0.8f;

            switch (w.style)
            {
                case RimStyle.Solid:
                    Disc(mb, af, inner, 0.035f, MatSlot.Rim, seg, 0.4f);
                    mb.Sphere(new Vector3(af + 0.005f, 0, 0), new Vector3(0.02f, rr * 0.22f, rr * 0.22f), Quaternion.identity, MatSlot.Chrome, 10);
                    break;

                case RimStyle.Steelie:
                    Disc(mb, af - 0.01f, inner, 0.03f, MatSlot.Rim, seg, 0.25f);
                    int holes = 8;
                    for (int i = 0; i < holes; i++)
                    {
                        float a = (i + 0.5f) / holes * Mathf.PI * 2f;
                        var p = new Vector3(af + 0.004f, Mathf.Sin(a) * inner * 0.68f, Mathf.Cos(a) * inner * 0.68f);
                        mb.Cylinder(p - Vector3.right * 0.01f, p, inner * 0.09f, MatSlot.Trim, 8);
                    }
                    mb.Sphere(new Vector3(af + 0.004f, 0, 0), new Vector3(0.025f, rr * 0.3f, rr * 0.3f), Quaternion.identity, MatSlot.Chrome, 12);
                    break;

                case RimStyle.Deep:
                case RimStyle.Spokes:
                {
                    bool deep = w.style == RimStyle.Deep;
                    float sa = deep ? af - hw * 0.65f : af - 0.012f;
                    int n = Mathf.Clamp(w.spokes, 3, 12);
                    float hubR = rr * 0.24f;
                    mb.Cylinder(new Vector3(sa - 0.05f, 0, 0), new Vector3(sa + 0.012f, 0, 0), hubR, MatSlot.Rim, 12);
                    for (int i = 0; i < n; i++)
                    {
                        float a = i / (float)n * Mathf.PI * 2f;
                        var dir = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));
                        mb.Beam(new Vector3(sa, 0, 0) + dir * hubR * 0.8f, new Vector3(sa - 0.005f, 0, 0) + dir * (inner + 0.004f),
                                0.024f, Mathf.Max(0.018f, rr * (deep ? 0.12f : 0.17f)), MatSlot.Rim);
                    }
                    mb.Sphere(new Vector3(sa + 0.014f, 0, 0), new Vector3(0.015f, hubR * 0.6f, hubR * 0.6f), Quaternion.identity, MatSlot.Chrome, 10);
                    if (deep)
                    {
                        var lip = MeshBuilder.RoundRectProfile(af - 0.02f, af + 0.006f, rr - R * 0.09f, rr + 0.008f, 0.006f, 1);
                        mb.Lathe(lip, true, Vector3.zero, Quaternion.identity, MatSlot.Chrome, seg);
                    }
                    break;
                }

                case RimStyle.Wire:
                {
                    float hub = w.hubWidth > 0f ? w.hubWidth * 0.5f : Mathf.Max(hw, 0.05f);
                    float hubR = Mathf.Max(0.014f, R * 0.05f);
                    mb.Cylinder(new Vector3(-hub, 0, 0), new Vector3(hub, 0, 0), hubR, MatSlot.Chrome, 8);
                    float flange = hubR * 1.9f;
                    int n = Mathf.Clamp(w.spokes, 8, 40);
                    float spokeR = Mathf.Max(0.0018f, R * 0.007f);
                    for (int i = 0; i < n; i++)
                    {
                        float a = i / (float)n * Mathf.PI * 2f;
                        float side = (i % 2 == 0) ? 1f : -1f;
                        float a2 = a + side * 0.18f;
                        var p0 = new Vector3(side * hub * 0.8f, Mathf.Sin(a2) * flange, Mathf.Cos(a2) * flange);
                        var p1 = new Vector3(0f, Mathf.Sin(a) * inner, Mathf.Cos(a) * inner);
                        mb.Cylinder(p0, p1, spokeR, MatSlot.Chrome, 3, false);
                    }
                    break;
                }
            }

            if (w.style != RimStyle.Wire && R > 0.2f && w.width < 0.2f)
            {
                // brake disc on the inner side for motorbikes / mopeds
                var disc = MeshBuilder.RoundRectProfile(-hw * 0.45f - 0.004f, -hw * 0.45f + 0.004f, rr * 0.3f, rr * 0.8f, 0.001f, 1);
                mb.Lathe(disc, true, Vector3.zero, Quaternion.identity, MatSlot.Chrome, seg);
            }
        }

        /// <summary>Slightly dished closed disc at axial position af facing +X.</summary>
        static void Disc(MeshBuilder mb, float af, float radius, float thick, MatSlot s, int seg, float dish)
        {
            var prof = new List<Vector2>
            {
                new Vector2(af - thick * dish, 0.001f),
                new Vector2(af, radius * 0.45f),
                new Vector2(af - thick * 0.3f, radius),
                new Vector2(af - thick, radius),
                new Vector2(af - thick - thick * 0.3f, radius * 0.45f),
                new Vector2(af - thick * (1f + dish), 0.001f),
            };
            mb.Lathe(prof, true, Vector3.zero, Quaternion.identity, s, seg);
        }
    }
}
