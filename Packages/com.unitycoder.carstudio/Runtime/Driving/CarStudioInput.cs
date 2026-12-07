using UnityEngine;
#if CARSTUDIO_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// Tiny input abstraction: uses the Input System package when installed and active,
    /// otherwise the legacy Input Manager. Keyboard: WASD/arrows, Space handbrake, R reset,
    /// L lights, Tab next vehicle, C camera mode, H horn, Q/E turret, Z/X barrel, F fire.
    /// Gamepad: triggers, left stick, A, Y, X, RB, LB, left stick press (horn), right stick (turret), B (fire).
    /// </summary>
    public static class CarStudioInput
    {
        public static float Throttle
        {
            get
            {
                float v = 0f;
#if CARSTUDIO_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
                }
                var gp = Gamepad.current;
                if (gp != null) v += gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
                v = Input.GetAxis("Vertical");
#endif
                return Mathf.Clamp(v, -1f, 1f);
            }
        }

        public static float Steer
        {
            get
            {
                float v = 0f;
#if CARSTUDIO_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v += 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v -= 1f;
                }
                var gp = Gamepad.current;
                if (gp != null) v += gp.leftStick.x.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
                v = Input.GetAxis("Horizontal");
#endif
                return Mathf.Clamp(v, -1f, 1f);
            }
        }

        public static bool Handbrake
        {
            get
            {
#if CARSTUDIO_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
                return (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) ||
                       (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKey(KeyCode.Space);
#else
                return false;
#endif
            }
        }

        public static bool HornHeld
        {
            get
            {
#if CARSTUDIO_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
                return (Keyboard.current != null && Keyboard.current.hKey.isPressed) ||
                       (Gamepad.current != null && Gamepad.current.leftStickButton.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKey(KeyCode.H);
#else
                return false;
#endif
            }
        }

        /// <summary>Turret rotation -1..1 (Q/E or right stick X).</summary>
        public static float TurretYaw => Axis(KeyAxis.Turret);
        /// <summary>Barrel elevation -1..1 (Z/X or right stick Y).</summary>
        public static float TurretPitch => Axis(KeyAxis.Barrel);
        public static bool FirePressed => Pressed(4);

        enum KeyAxis { Turret, Barrel }

        static float Axis(KeyAxis a)
        {
            float v = 0f;
#if CARSTUDIO_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (a == KeyAxis.Turret) { if (kb.eKey.isPressed) v += 1f; if (kb.qKey.isPressed) v -= 1f; }
                else { if (kb.xKey.isPressed) v += 1f; if (kb.zKey.isPressed) v -= 1f; }
            }
            var gp = Gamepad.current;
            if (gp != null) v += a == KeyAxis.Turret ? gp.rightStick.x.ReadValue() : gp.rightStick.y.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (a == KeyAxis.Turret) { if (Input.GetKey(KeyCode.E)) v += 1f; if (Input.GetKey(KeyCode.Q)) v -= 1f; }
            else { if (Input.GetKey(KeyCode.X)) v += 1f; if (Input.GetKey(KeyCode.Z)) v -= 1f; }
#endif
            return Mathf.Clamp(v, -1f, 1f);
        }

        public static bool ResetPressed => Pressed(0);
        public static bool LightsPressed => Pressed(1);
        public static bool NextVehiclePressed => Pressed(2);
        public static bool CameraPressed => Pressed(3);

        static bool Pressed(int action)
        {
#if CARSTUDIO_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            switch (action)
            {
                case 0: return (kb != null && kb.rKey.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame);
                case 1: return (kb != null && kb.lKey.wasPressedThisFrame) || (gp != null && gp.buttonWest.wasPressedThisFrame);
                case 2: return (kb != null && kb.tabKey.wasPressedThisFrame) || (gp != null && gp.rightShoulder.wasPressedThisFrame);
                case 4: return (kb != null && kb.fKey.wasPressedThisFrame) || (gp != null && gp.buttonEast.wasPressedThisFrame);
                default: return (kb != null && kb.cKey.wasPressedThisFrame) || (gp != null && gp.leftShoulder.wasPressedThisFrame);
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            switch (action)
            {
                case 0: return Input.GetKeyDown(KeyCode.R);
                case 1: return Input.GetKeyDown(KeyCode.L);
                case 2: return Input.GetKeyDown(KeyCode.Tab);
                case 4: return Input.GetKeyDown(KeyCode.F);
                default: return Input.GetKeyDown(KeyCode.C);
            }
#else
            return false;
#endif
        }
    }
}
