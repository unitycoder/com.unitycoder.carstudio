using UnityEditor;
using UnityEngine;

namespace UnityCoder.CarStudio.EditorTools
{
    [CustomEditor(typeof(GeneratedVehicle))]
    public class GeneratedVehicleEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var gv = (GeneratedVehicle)target;
            bool isAsset = EditorUtility.IsPersistent(gv);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open in Car Studio", GUILayout.Height(24))) CarStudioWindow.OpenWith(gv.definition);
                using (new EditorGUI.DisabledScope(isAsset || targets.Length > 1))
                {
                    if (GUILayout.Button("Regenerate", GUILayout.Height(24))) CarStudioWindow.ReplaceInScene(gv, gv.definition);
                }
            }
            using (new EditorGUI.DisabledScope(isAsset || targets.Length > 1))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Randomize:", GUILayout.Width(70));
                    if (GUILayout.Button("Colors", EditorStyles.miniButtonLeft)) Reroll(gv, RandomizeParts.Colors);
                    if (GUILayout.Button("Shape", EditorStyles.miniButtonMid)) Reroll(gv, RandomizeParts.Shape);
                    if (GUILayout.Button("Extras", EditorStyles.miniButtonMid)) Reroll(gv, RandomizeParts.Extras);
                    if (GUILayout.Button("All", EditorStyles.miniButtonRight)) Reroll(gv, RandomizeParts.AllButType);
                }
                if (GUILayout.Button("Save as Prefab...")) CarStudioWindow.SaveAsPrefab(gv.definition, new VehicleBuildOptions
                {
                    physics = gv.GetComponent<Rigidbody>() != null,
                    controller = gv.GetComponent<VehicleController>() != null,
                    playerInput = gv.GetComponent<PlayerVehicleInput>() != null,
                    headlights = gv.headlights != null && gv.headlights.Length > 0,
                    audio = gv.GetComponent<VehicleAudio>() != null
                });
            }
            if (isAsset) EditorGUILayout.HelpBox("Open in Car Studio, then use 'Save as Prefab' to create a new version of this prefab.", MessageType.Info);
            EditorGUILayout.Space(6);
            DrawDefaultInspector();
        }

        static void Reroll(GeneratedVehicle gv, RandomizeParts parts)
        {
            var d = gv.definition.Clone();
            VehicleRandomizer.Randomize(d, Random.Range(0, int.MaxValue), parts);
            CarStudioWindow.ReplaceInScene(gv, d);
        }
    }
}
