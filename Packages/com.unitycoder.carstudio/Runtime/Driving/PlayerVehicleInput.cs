using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>Feeds keyboard / gamepad input into a VehicleController. Only one vehicle should have inputEnabled at a time.</summary>
    [RequireComponent(typeof(VehicleController))]
    [AddComponentMenu("Car Studio/Player Vehicle Input")]
    public class PlayerVehicleInput : MonoBehaviour
    {
        public bool inputEnabled = true;
        [Tooltip("Hold handbrake while no input is active (keeps parked vehicles still)")]
        public bool parkWhenDisabled = true;

        VehicleController vc;
        VehicleLights lights;

        void Awake()
        {
            vc = GetComponent<VehicleController>();
            lights = GetComponent<VehicleLights>();
        }

        void Update()
        {
            if (!inputEnabled)
            {
                vc.throttle = 0f; vc.steer = 0f; vc.brake = 0f; vc.handbrake = parkWhenDisabled;
                return;
            }
            vc.throttle = CarStudioInput.Throttle;
            vc.steer = CarStudioInput.Steer;
            vc.handbrake = CarStudioInput.Handbrake;
            vc.brake = 0f;
            if (CarStudioInput.ResetPressed) vc.ResetUpright();
            if (CarStudioInput.LightsPressed && lights != null) lights.ToggleHeadlights();
        }
    }
}
