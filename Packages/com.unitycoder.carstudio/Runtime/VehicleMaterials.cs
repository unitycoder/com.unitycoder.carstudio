using UnityEngine;
using UnityEngine.Rendering;

namespace UnityCoder.CarStudio
{
    /// <summary>Creates one URP Lit material per MatSlot for a vehicle (falls back to Standard if URP is missing).</summary>
    public static class VehicleMaterials
    {
        static Shader cached;

        public static Shader LitShader
        {
            get
            {
                if (cached != null) return cached;
                cached = Shader.Find("Universal Render Pipeline/Lit");
                if (cached == null) cached = Shader.Find("Standard");
                return cached;
            }
        }

        public static Material[] Create(VehicleDefinition d)
        {
            var m = new Material[MeshBuilder.SlotCount];
            string n = d.vehicleName;
            m[(int)MatSlot.Paint] = Make(n + "_Paint", d.paintColor, d.paintMetallic, d.paintSmoothness);
            m[(int)MatSlot.Accent] = Make(n + "_Accent", d.accentColor, d.paintMetallic * 0.5f, Mathf.Max(0.5f, d.paintSmoothness - 0.1f));
            m[(int)MatSlot.Glass] = Make(n + "_Glass", d.glassColor, 0.1f, 0.95f);
            if (d.transparentGlass) MakeTransparent(m[(int)MatSlot.Glass]);
            m[(int)MatSlot.Trim] = Make(n + "_Trim", d.trimColor, 0f, 0.35f);
            m[(int)MatSlot.Chrome] = Make(n + "_Chrome", new Color(0.86f, 0.87f, 0.9f), 1f, 0.9f);
            m[(int)MatSlot.Tire] = Make(n + "_Tire", new Color(0.035f, 0.035f, 0.035f), 0f, 0.18f);
            Color.RGBToHSV(d.rimColor, out _, out float rs, out _);
            m[(int)MatSlot.Rim] = Make(n + "_Rim", d.rimColor, rs < 0.2f ? 0.85f : 0.4f, 0.75f);
            m[(int)MatSlot.HeadLight] = Make(n + "_HeadLight", new Color(1f, 0.97f, 0.88f), 0f, 0.95f);
            SetEmission(m[(int)MatSlot.HeadLight], new Color(1f, 0.95f, 0.8f) * 0.4f);
            m[(int)MatSlot.TailLight] = Make(n + "_TailLight", new Color(0.65f, 0.02f, 0.02f), 0f, 0.9f);
            SetEmission(m[(int)MatSlot.TailLight], new Color(1f, 0.05f, 0.03f) * 0.3f);
            m[(int)MatSlot.Seat] = Make(n + "_Seat", d.seatColor, 0f, 0.3f);
            return m;
        }

        public static Material Make(string name, Color c, float metallic, float smoothness)
        {
            var mat = new Material(LitShader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            return mat;
        }

        public static void SetEmission(Material mat, Color emission)
        {
            if (!mat.HasProperty("_EmissionColor")) return;
            mat.SetColor("_EmissionColor", emission);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        public static void MakeTransparent(Material mat)
        {
            if (mat.HasProperty("_Surface"))
            {
                // URP Lit
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                // Built-in Standard
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
        }
    }
}
