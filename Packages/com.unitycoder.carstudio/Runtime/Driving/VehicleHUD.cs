using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Minimal on-screen speedometer + control help for testing (IMGUI, no setup needed).</summary>
    [AddComponentMenu("Car Studio/Vehicle HUD")]
    public class VehicleHUD : MonoBehaviour
    {
        public VehicleCamera vehicleCamera;
        public bool showHelp = true;
        GUIStyle big, small;

        void OnGUI()
        {
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
                small = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            }
            if (vehicleCamera == null) vehicleCamera = FindFirstObjectByType<VehicleCamera>();
            Transform t = vehicleCamera != null ? vehicleCamera.target : null;
            if (t == null) return;
            var vc = t.GetComponent<VehicleController>();
            if (vc == null) return;

            GUI.Label(new Rect(Screen.width - 330, Screen.height - 80, 310, 60), $"{vc.SpeedKmh:0} km/h", big);
            GUI.Label(new Rect(Screen.width - 330, Screen.height - 110, 310, 30), t.name, new GUIStyle(small) { alignment = TextAnchor.LowerRight });
            if (showHelp)
                GUI.Label(new Rect(12, 12, 420, 120),
                    "WASD / Arrows: drive    Space: handbrake    H: horn\nR: reset    L: lights    C: camera    Tab: next vehicle\nTank: Q/E turret, Z/X barrel, F fire\nGamepad: triggers, left stick, A, Y, X, LB, RB, B fire, right stick turret", small);
        }
    }
}
