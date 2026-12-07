using UnityEngine;

namespace UnityCoder.CarStudio.EditorTools
{
    /// <summary>Holds the definition edited in the Car Studio window (gives us SerializedProperty drawing + Undo).</summary>
    public class CarStudioState : ScriptableObject
    {
        public VehicleDefinition definition = VehicleDefinition.CreateDefault(VehicleType.Sedan);

        [Header("Randomize")]
        public bool randType = true;
        public bool randShape = true;
        public bool randColors = true;
        public bool randWheels = true;
        public bool randExtras = true;
        public bool[] allowedTypes = new bool[0]; // filled to the VehicleType count by the window

        [Header("Build")]
        public bool addPhysics = true;
        public bool addPlayerInput = true;
        public bool addHeadlights = true;
        public bool addAudio = true;

        [Header("Fleet")]
        public int fleetColumns = 5;
        public int fleetRows = 3;
        public bool fleetUseAI = false;
    }
}
