using System.Collections.Generic;
using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Headlights (spot lights + emissive glow) and brake / reverse light glow.</summary>
    [AddComponentMenu("Car Studio/Vehicle Lights")]
    public class VehicleLights : MonoBehaviour
    {
        public bool headlightsOn;
        public float headlightGlow = 3f;
        public float headlightOffGlow = 0.3f;
        public float tailGlow = 0.5f;
        public float brakeGlow = 4f;

        VehicleController vc;
        GeneratedVehicle gv;
        Material headMat, tailMat;
        Color headBase = new Color(1f, 0.95f, 0.8f), tailBase = new Color(1f, 0.05f, 0.03f);
        float tailCurrent = -1f;
        bool lastReverse;

        void Start()
        {
            vc = GetComponent<VehicleController>();
            gv = GetComponent<GeneratedVehicle>();
            if (gv == null) return;
            // per-instance copies so saved material assets are never modified in play mode
            var src = gv.GetMaterial(MatSlot.HeadLight);
            var srcTail = gv.GetMaterial(MatSlot.TailLight);
            if (src != null) headMat = new Material(src);
            if (srcTail != null) tailMat = new Material(srcTail);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (src != null && mats[i] == src) { mats[i] = headMat; changed = true; }
                    else if (srcTail != null && mats[i] == srcTail) { mats[i] = tailMat; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
            Apply();
        }

        void OnDestroy()
        {
            if (headMat != null) Destroy(headMat);
            if (tailMat != null) Destroy(tailMat);
        }

        public void ToggleHeadlights() { headlightsOn = !headlightsOn; Apply(); }

        public void SetHeadlights(bool on) { headlightsOn = on; Apply(); }

        void Apply()
        {
            if (gv != null && gv.headlights != null)
                foreach (var l in gv.headlights) if (l != null) l.enabled = headlightsOn;
            if (headMat != null) VehicleMaterials.SetEmission(headMat, headBase * (headlightsOn ? headlightGlow : headlightOffGlow));
        }

        void Update()
        {
            if (tailMat == null) return;
            float target = (headlightsOn ? tailGlow * 2f : tailGlow);
            if (vc != null && vc.IsBraking) target = brakeGlow;
            bool rev = vc != null && vc.IsReversing && !vc.IsBraking;
            if (Mathf.Abs(target - tailCurrent) > 0.01f || rev != lastReverse)
            {
                tailCurrent = target;
                lastReverse = rev;
                VehicleMaterials.SetEmission(tailMat, rev ? Color.white * 1.5f : tailBase * tailCurrent);
            }
        }
    }
}
