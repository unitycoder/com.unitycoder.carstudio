using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// 1D key profile with smoothstep interpolation between keys (no overshoot, flat at keys).
    /// Used for body side profiles (top/bottom heights along the vehicle).
    /// </summary>
    public class Profile
    {
        readonly List<Vector2> keys = new List<Vector2>();

        public Profile Add(float t, float v)
        {
            int i = 0;
            while (i < keys.Count && keys[i].x < t) i++;
            if (i < keys.Count && Mathf.Abs(keys[i].x - t) < 1e-5f) keys[i] = new Vector2(t, v);
            else keys.Insert(i, new Vector2(t, v));
            return this;
        }

        public float Eval(float t)
        {
            if (keys.Count == 0) return 0f;
            if (t <= keys[0].x) return keys[0].y;
            for (int i = 0; i < keys.Count - 1; i++)
            {
                var a = keys[i]; var b = keys[i + 1];
                if (t <= b.x)
                {
                    float s = Mathf.InverseLerp(a.x, b.x, t);
                    s = s * s * (3f - 2f * s);
                    return Mathf.Lerp(a.y, b.y, s);
                }
            }
            return keys[keys.Count - 1].y;
        }

        public IReadOnlyList<Vector2> Keys => keys;
    }
}
