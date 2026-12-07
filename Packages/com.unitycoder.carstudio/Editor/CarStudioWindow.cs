using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace UnityCoder.CarStudio.EditorTools
{
    /// <summary>Car Designer Studio: procedural vehicle generator window with live preview.</summary>
    public class CarStudioWindow : EditorWindow
    {
        CarStudioState state;
        SerializedObject so;
        Vector2 scroll;

        PreviewRenderUtility preview;
        GameObject previewVehicle, previewGround;
        Material groundMat;
        bool dirty = true;
        float yaw = 145f, pitch = 18f, zoom = 1f;
        bool turntable;
        double lastTime;
        Bounds previewBounds;

        static bool foldDims = true, foldBody = true, foldWheels = true, foldColors = true, foldExtras = true, foldDrive, foldTypes, foldBuild = true;

        static readonly string[] CarBodyFields = { "beltline", "hoodHeight", "cabinLength", "cabinPosition", "windshieldRake", "rearRake", "tumblehome", "bodyRoundness", "planRounding", "wedge" };
        static readonly string[] CarExtras = { "spoiler", "roofRack", "bullBar", "hoodScoop", "sideSkirts", "lightBar", "spareWheel", "dualExhaust", "mirrors", "racingStripes", "fenderFlares", "offroadTires", "twoToneRoof", "blackBumpers", "transparentGlass" };
        static readonly string[] BuggyExtras = { "bullBar", "lightBar", "spareWheel", "dualExhaust", "fenders", "offroadTires" };
        static readonly string[] KartExtras = { "offroadTires" };
        static readonly string[] TukTukExtras = { "mirrors", "transparentGlass" };
        static readonly string[] BikeExtras = { "fenders", "basket", "rearRack", "offroadTires" };
        static readonly string[] MotorExtras = { "fenders", "windscreen", "rearRack", "mirrors", "dualExhaust", "basket", "offroadTires", "transparentGlass" };
        static readonly string[] TankExtras = { "sideSkirts", "roofRack", "spareWheel", "dualExhaust" };
        static readonly string[] TruckExtras = { "spoiler", "lightBar", "bullBar", "dualExhaust", "mirrors", "sideSkirts", "blackBumpers", "offroadTires", "transparentGlass" };
        static readonly string[] TractorExtras = { "lightBar", "mirrors", "fenders", "bullBar", "dualExhaust", "twoToneRoof", "transparentGlass" };

        static readonly GUIContent RandomizeContent = new GUIContent("Randomize", "New random seed: randomizes the parts toggled below");
        static readonly GUIContent PrevSeedContent = new GUIContent("< Seed", "Previous seed (seed - 1): step back through variations with the same toggles");
        static readonly GUIContent NextSeedContent = new GUIContent("Seed >", "Next seed (seed + 1): step forward through variations with the same toggles");

        public const string WindowTitle = "Car Designer Studio";

        [MenuItem("Tools/Car Studio/Car Designer Studio", priority = 0)]
        static void OpenMenu() { Open(); }

        public static CarStudioWindow Open()
        {
            var w = GetWindow<CarStudioWindow>();
            w.titleContent = new GUIContent(WindowTitle);
            w.minSize = new Vector2(720, 520);
            w.Show();
            return w;
        }

        public static void OpenWith(VehicleDefinition d)
        {
            var w = Open();
            Undo.RecordObject(w.state, "Load vehicle");
            w.state.definition = d.Clone();
            w.dirty = true;
            w.Repaint();
        }

        void OnEnable()
        {
            EnsureState();
            Undo.undoRedoPerformed += OnUndoRedo;
            EditorApplication.update += OnEditorUpdate;
            dirty = true;
        }

        void EnsureState()
        {
            if (state == null)
            {
                state = CreateInstance<CarStudioState>();
                state.hideFlags = HideFlags.DontSave;
                string json = EditorPrefs.GetString(PrefsKey, "");
                if (!string.IsNullOrEmpty(json)) { try { JsonUtility.FromJsonOverwrite(json, state); } catch { } }
                if (state.allowedTypes == null || state.allowedTypes.Length != Enum.GetValues(typeof(VehicleType)).Length)
                    state.allowedTypes = Enumerable.Repeat(true, Enum.GetValues(typeof(VehicleType)).Length).ToArray();
            }
            if (so == null || so.targetObject != state) so = new SerializedObject(state);
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorApplication.update -= OnEditorUpdate;
            if (state != null) EditorPrefs.SetString(PrefsKey, JsonUtility.ToJson(state));
            DestroyPreviewVehicle();
            if (previewGround != null)
            {
                var mf = previewGround.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) DestroyImmediate(mf.sharedMesh);
                DestroyImmediate(previewGround);
            }
            if (groundMat != null) DestroyImmediate(groundMat);
            if (preview != null) { preview.Cleanup(); preview = null; }
        }

        void OnDestroy()
        {
            if (state != null) DestroyImmediate(state);
        }

        const string PrefsKey = "UnityCoder.CarStudio.State";

        void OnUndoRedo() { dirty = true; Repaint(); }

        void OnEditorUpdate()
        {
            if (!turntable) return;
            double t = EditorApplication.timeSinceStartup;
            float dt = (float)(t - lastTime);
            lastTime = t;
            if (dt > 0.1f) dt = 0.016f;
            yaw += dt * 25f;
            Repaint();
        }

        VehicleDefinition Def => state.definition;

        // ====================================================================== GUI
        void OnGUI()
        {
            if (state == null || so == null) { EnsureState(); dirty = true; }
            so.Update();

            var rightRect = new Rect(350, 0, position.width - 350, position.height);
            var leftRect = new Rect(0, 0, 350, position.height);

            GUILayout.BeginArea(leftRect);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawToolbar();
            EditorGUI.BeginChangeCheck();
            DrawParameters();
            if (EditorGUI.EndChangeCheck())
            {
                so.ApplyModifiedProperties();
                dirty = true;
            }
            DrawActions();
            EditorGUILayout.Space(8);
            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();

            DrawPreview(rightRect);
        }

        void DrawToolbar()
        {
            EditorGUILayout.Space(6);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.backgroundColor = new Color(0.55f, 0.85f, 1f);
                if (GUILayout.Button(RandomizeContent, GUILayout.Height(34))) RandomizeWith(UnityEngine.Random.Range(0, int.MaxValue), Parts());
                GUI.backgroundColor = Color.white;
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(80)))
                {
                    if (GUILayout.Button(PrevSeedContent, EditorStyles.miniButton)) RandomizeWith(Def.seed - 1, Parts());
                    if (GUILayout.Button(NextSeedContent, EditorStyles.miniButton)) RandomizeWith(Def.seed + 1, Parts());
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                state.randType = GUILayout.Toggle(state.randType, new GUIContent("Type", "Randomize picks a new vehicle type (see type filter)"), EditorStyles.miniButtonLeft);
                state.randShape = GUILayout.Toggle(state.randShape, new GUIContent("Shape", "Randomize changes size, proportions and style"), EditorStyles.miniButtonMid);
                state.randColors = GUILayout.Toggle(state.randColors, new GUIContent("Colors", "Randomize changes paint, accent, rims, seats, glass"), EditorStyles.miniButtonMid);
                state.randWheels = GUILayout.Toggle(state.randWheels, new GUIContent("Wheels", "Randomize changes rim style, spokes and rim size"), EditorStyles.miniButtonMid);
                state.randExtras = GUILayout.Toggle(state.randExtras, new GUIContent("Extras", "Randomize toggles spoilers, racks, lights and other extras"), EditorStyles.miniButtonRight);
                if (EditorGUI.EndChangeCheck()) so.Update();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Only:", "Randomize just one part, keeping everything else"), EditorStyles.miniLabel, GUILayout.Width(32));
                if (GUILayout.Button("Colors", EditorStyles.miniButtonLeft)) RandomizeWith(UnityEngine.Random.Range(0, int.MaxValue), RandomizeParts.Colors);
                if (GUILayout.Button("Shape", EditorStyles.miniButtonMid)) RandomizeWith(UnityEngine.Random.Range(0, int.MaxValue), RandomizeParts.Shape);
                if (GUILayout.Button("Wheels", EditorStyles.miniButtonMid)) RandomizeWith(UnityEngine.Random.Range(0, int.MaxValue), RandomizeParts.Wheels);
                if (GUILayout.Button("Extras", EditorStyles.miniButtonRight)) RandomizeWith(UnityEngine.Random.Range(0, int.MaxValue), RandomizeParts.Extras);
            }

            foldTypes = EditorGUILayout.Foldout(foldTypes, "Random type filter", true);
            if (foldTypes)
            {
                EditorGUI.indentLevel++;
                var names = Enum.GetNames(typeof(VehicleType));
                for (int i = 0; i < names.Length; i += 2)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        state.allowedTypes[i] = EditorGUILayout.ToggleLeft(names[i], state.allowedTypes[i], GUILayout.Width(150));
                        if (i + 1 < names.Length) state.allowedTypes[i + 1] = EditorGUILayout.ToggleLeft(names[i + 1], state.allowedTypes[i + 1], GUILayout.Width(150));
                    }
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("All", EditorStyles.miniButtonLeft)) SetTypes(t => true);
                    if (GUILayout.Button("Cars", EditorStyles.miniButtonMid)) SetTypes(t => t <= VehicleType.BoxTruck);
                    if (GUILayout.Button("Heavy", EditorStyles.miniButtonMid)) SetTypes(t => t == VehicleType.BoxTruck || t == VehicleType.Truck || t == VehicleType.Tractor || t == VehicleType.Tank);
                    if (GUILayout.Button("2-3 wheels", EditorStyles.miniButtonRight)) SetTypes(t => t >= VehicleType.TukTuk && t <= VehicleType.Motorcycle);
                }
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.Space(4);
        }

        void SetTypes(Func<VehicleType, bool> f)
        {
            for (int i = 0; i < state.allowedTypes.Length; i++) state.allowedTypes[i] = f((VehicleType)i);
            so.Update();
        }

        RandomizeParts Parts()
        {
            var p = RandomizeParts.None;
            if (state.randType) p |= RandomizeParts.Type;
            if (state.randShape) p |= RandomizeParts.Shape;
            if (state.randColors) p |= RandomizeParts.Colors;
            if (state.randWheels) p |= RandomizeParts.Wheels;
            if (state.randExtras) p |= RandomizeParts.Extras;
            return p;
        }

        VehicleType[] AllowedTypes()
        {
            var list = new List<VehicleType>();
            for (int i = 0; i < state.allowedTypes.Length; i++) if (state.allowedTypes[i]) list.Add((VehicleType)i);
            return list.Count > 0 ? list.ToArray() : null;
        }

        void RandomizeWith(int seed, RandomizeParts parts)
        {
            if (seed < 0) seed = 0;
            Undo.RecordObject(state, "Randomize vehicle");
            if ((parts & RandomizeParts.Type) != 0)
            {
                var allowed = AllowedTypes();
                VehicleRandomizer.Randomize(Def, seed, parts, allowed);
            }
            else VehicleRandomizer.Randomize(Def, seed, parts);
            so.Update();
            dirty = true;
            GUI.FocusControl(null);
            Repaint();
        }

        void DrawParameters()
        {
            var defProp = so.FindProperty("definition");
            var d = Def;

            EditorGUILayout.PropertyField(defProp.FindPropertyRelative("vehicleName"), new GUIContent("Name"));

            // type change resets proportions to the new type's defaults (colors kept)
            EditorGUI.BeginChangeCheck();
            var newType = (VehicleType)EditorGUILayout.EnumPopup("Type", d.type);
            if (EditorGUI.EndChangeCheck() && newType != d.type)
            {
                Undo.RecordObject(state, "Change vehicle type");
                var keep = d.Clone();
                VehicleRandomizer.CopyFrom(d, VehicleDefinition.CreateDefault(newType));
                VehicleRandomizer.CopyColors(d, keep);
                d.seed = keep.seed;
                d.lowPoly = keep.lowPoly;
                so.Update();
                dirty = true;
            }
            var variants = VehicleDefinition.GetVariantNames(d.type);
            if (variants.Length > 1)
            {
                var vp = defProp.FindPropertyRelative("variant");
                int nv = EditorGUILayout.Popup("Style", Mathf.Clamp(vp.intValue, 0, variants.Length - 1), variants);
                if (nv != vp.intValue) vp.intValue = nv;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(defProp.FindPropertyRelative("seed"));
                if (GUILayout.Button(new GUIContent("Reroll", "Re-randomize the toggled parts with this exact seed"), EditorStyles.miniButton, GUILayout.Width(52))) RandomizeWith(defProp.FindPropertyRelative("seed").intValue, Parts());
            }
            var lp = defProp.FindPropertyRelative("lowPoly");
            lp.boolValue = EditorGUILayout.ToggleLeft(new GUIContent("Low poly (sharp edges, flat shaded)", lp.tooltip), lp.boolValue);

            foldDims = Section("Dimensions", foldDims);
            if (foldDims)
            {
                Slider(defProp, "length", 0.8f, 12f);
                Slider(defProp, "width", 0.3f, 3f);
                Slider(defProp, "height", 0.4f, 4.5f);
                Slider(defProp, "groundClearance", 0f, 0.6f);
                Fields(defProp, "wheelbase", "frontOverhang");
                if (GUILayout.Button("Scale all x1.1 / x0.9  (click / shift+click)", EditorStyles.miniButton)) ScaleAll(Event.current.shift ? 0.9f : 1.1f);
            }

            bool carBody = d.IsCarBody;
            if (carBody || d.type == VehicleType.Buggy || d.type == VehicleType.TukTuk || d.IsHeavy)
            {
                foldBody = Section("Body Style", foldBody);
                if (foldBody)
                {
                    if (carBody) Fields(defProp, CarBodyFields);
                    else if (d.IsHeavy) Fields(defProp, "bodyRoundness");
                    else Fields(defProp, "bodyRoundness", "planRounding");
                }
            }

            foldWheels = Section("Wheels", foldWheels);
            if (foldWheels)
            {
                Slider(defProp, "wheelRadius", 0.08f, 1f);
                Slider(defProp, "wheelWidth", 0.02f, 0.6f);
                Fields(defProp, "rearWheelScale", "rimStyle", "spokeCount", "rimSize");
            }

            foldColors = Section("Colors & Materials", foldColors);
            if (foldColors)
            {
                Fields(defProp, "paintColor", "accentColor", "trimColor", "rimColor", "seatColor", "glassColor", "paintMetallic", "paintSmoothness");
            }

            foldExtras = Section("Extras", foldExtras);
            if (foldExtras)
            {
                string[] extras;
                switch (d.type)
                {
                    case VehicleType.Buggy: extras = BuggyExtras; break;
                    case VehicleType.Kart: extras = KartExtras; break;
                    case VehicleType.TukTuk: extras = TukTukExtras; break;
                    case VehicleType.Bicycle: case VehicleType.Tricycle: extras = BikeExtras; break;
                    case VehicleType.Moped: case VehicleType.Motorcycle: extras = MotorExtras; break;
                    case VehicleType.Tank: extras = TankExtras; break;
                    case VehicleType.Truck: extras = TruckExtras; break;
                    case VehicleType.Tractor: extras = TractorExtras; break;
                    default: extras = CarExtras; break;
                }
                for (int i = 0; i < extras.Length; i += 2)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        ToggleLeft(defProp, extras[i]);
                        if (i + 1 < extras.Length) ToggleLeft(defProp, extras[i + 1]);
                    }
                }
            }

            foldDrive = Section("Driving", foldDrive);
            if (foldDrive) Fields(defProp, "drive", "powerScale", "massOverride");
        }

        static bool Section(string label, bool open)
        {
            EditorGUILayout.Space(2);
            bool result = EditorGUILayout.BeginFoldoutHeaderGroup(open, label);
            EditorGUILayout.EndFoldoutHeaderGroup();
            return result;
        }

        static void Fields(SerializedProperty parent, params string[] names)
        {
            foreach (var n in names)
            {
                var p = parent.FindPropertyRelative(n);
                if (p != null) EditorGUILayout.PropertyField(p);
            }
        }

        static void Slider(SerializedProperty parent, string name, float min, float max)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) EditorGUILayout.Slider(p, min, max);
        }

        static void ToggleLeft(SerializedProperty parent, string name)
        {
            var p = parent.FindPropertyRelative(name);
            if (p == null) return;
            p.boolValue = EditorGUILayout.ToggleLeft(new GUIContent(p.displayName, p.tooltip), p.boolValue, GUILayout.Width(160));
        }

        void ScaleAll(float k)
        {
            Undo.RecordObject(state, "Scale vehicle");
            var d = Def;
            d.length *= k; d.width *= k; d.height *= k; d.wheelRadius *= k; d.wheelWidth *= k; d.groundClearance *= k;
            so.Update();
            dirty = true;
        }

        // ====================================================================== actions
        void DrawActions()
        {
            EditorGUILayout.Space(6);
            foldBuild = Section("Build", foldBuild);
            if (foldBuild)
            {
                state.addPhysics = EditorGUILayout.ToggleLeft("Physics + driving scripts", state.addPhysics);
                using (new EditorGUI.DisabledScope(!state.addPhysics))
                {
                    EditorGUI.indentLevel++;
                    state.addPlayerInput = EditorGUILayout.ToggleLeft("Player input (keyboard / gamepad)", state.addPlayerInput);
                    state.addHeadlights = EditorGUILayout.ToggleLeft("Headlight spot lights", state.addHeadlights);
                    state.addAudio = EditorGUILayout.ToggleLeft(new GUIContent("Procedural audio", "Engine, tires, horn, impacts - synthesized, no audio files"), state.addAudio);
                    EditorGUI.indentLevel--;
                }
            }

            EditorGUILayout.Space(4);
            GUI.backgroundColor = new Color(0.6f, 1f, 0.6f);
            if (GUILayout.Button("Create in Scene", GUILayout.Height(28))) CreateInScene();
            GUI.backgroundColor = Color.white;

            var selected = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<GeneratedVehicle>() : null;
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(selected == null))
                {
                    if (GUILayout.Button(new GUIContent("Update Selected", "Rebuild the selected vehicle with these settings"))) ReplaceInScene(selected, Def);
                    if (GUILayout.Button(new GUIContent("Load Selected", "Copy the selected vehicle's settings into the studio"))) OpenWith(selected.definition);
                }
            }
            if (GUILayout.Button("Save as Prefab...")) SaveAsPrefab(Def, BuildOptions());

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Copy JSON", EditorStyles.miniButtonLeft)) EditorGUIUtility.systemCopyBuffer = JsonUtility.ToJson(Def, true);
                if (GUILayout.Button("Paste JSON", EditorStyles.miniButtonRight))
                {
                    try
                    {
                        Undo.RecordObject(state, "Paste vehicle");
                        JsonUtility.FromJsonOverwrite(EditorGUIUtility.systemCopyBuffer, Def);
                        so.Update(); dirty = true;
                    }
                    catch (Exception e) { Debug.LogWarning("Car Studio: clipboard does not contain a vehicle definition. " + e.Message); }
                }
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Scene helpers", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                state.fleetColumns = EditorGUILayout.IntSlider(state.fleetColumns, 1, 10);
                GUILayout.Label("x", GUILayout.Width(10));
                state.fleetRows = EditorGUILayout.IntSlider(state.fleetRows, 1, 10);
            }
            state.fleetUseAI = EditorGUILayout.ToggleLeft("Fleet drives the test track waypoints (AI)", state.fleetUseAI);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Spawn Random Fleet")) SpawnFleet(state.fleetColumns, state.fleetRows, AllowedTypes(), state.fleetUseAI, BuildOptions());
                if (GUILayout.Button("Create Test Track")) CarStudioSceneTools.CreateTestTrack();
            }
            EditorGUILayout.HelpBox("Play mode: WASD/arrows drive, Space handbrake, R reset, L lights, H horn, C camera, Tab next vehicle. Tanks: Q/E turret, Z/X barrel, F fire.", MessageType.None);
        }

        VehicleBuildOptions BuildOptions()
        {
            return new VehicleBuildOptions
            {
                physics = state.addPhysics,
                controller = state.addPhysics,
                playerInput = state.addPhysics && state.addPlayerInput,
                headlights = state.addHeadlights,
                audio = state.addPhysics && state.addAudio
            };
        }

        void CreateInScene()
        {
            var go = VehicleFactory.Create(Def, BuildOptions());
            go.transform.position = CarStudioSceneTools.GroundPointInView();
            Undo.RegisterCreatedObjectUndo(go, "Create vehicle");
            CarStudioSceneTools.DisableOtherPlayers(go);
            Selection.activeGameObject = go;
        }

        public static GameObject ReplaceInScene(GeneratedVehicle old, VehicleDefinition d)
        {
            if (old == null) return null;
            var opts = new VehicleBuildOptions
            {
                physics = old.GetComponent<Rigidbody>() != null,
                controller = old.GetComponent<VehicleController>() != null,
                playerInput = old.GetComponent<PlayerVehicleInput>() != null,
                headlights = old.headlights != null && old.headlights.Length > 0,
                audio = old.GetComponent<VehicleAudio>() != null
            };
            var go = VehicleFactory.Create(d, opts);
            go.transform.SetParent(old.transform.parent, false);
            go.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation);
            go.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
            var oldInput = old.GetComponent<PlayerVehicleInput>();
            var newInput = go.GetComponent<PlayerVehicleInput>();
            if (oldInput != null && newInput != null) newInput.inputEnabled = oldInput.inputEnabled;
            var oldAi = old.GetComponent<SimpleWaypointDriver>();
            if (oldAi != null && go.GetComponent<VehicleController>() != null)
            {
                var ai = go.AddComponent<SimpleWaypointDriver>();
                ai.waypointParent = oldAi.waypointParent;
                ai.waypoints = oldAi.waypoints;
            }
            Undo.RegisterCreatedObjectUndo(go, "Update vehicle");
            Undo.DestroyObjectImmediate(old.gameObject);
            Selection.activeGameObject = go;
            return go;
        }

        public static void SpawnFleet(int cols, int rows, VehicleType[] allowed, bool useAI, VehicleBuildOptions opts)
        {
            var parent = new GameObject("Car Studio Fleet");
            Undo.RegisterCreatedObjectUndo(parent, "Spawn fleet");
            parent.transform.position = CarStudioSceneTools.GroundPointInView();
            Transform waypoints = useAI ? CarStudioSceneTools.FindWaypoints() : null;
            bool hasPlayer = CarStudioSceneTools.HasActivePlayer();
            int baseSeed = UnityEngine.Random.Range(0, 1000000);
            float spacingX = 0f, spacingZ = 0f;
            var defs = new List<VehicleDefinition>();
            for (int i = 0; i < cols * rows; i++)
            {
                var r = new System.Random(baseSeed + i * 101);
                VehicleType? t = allowed != null ? allowed[r.Next(allowed.Length)] : (VehicleType?)null;
                var d = VehicleRandomizer.Create(baseSeed + i * 101, t);
                defs.Add(d);
                spacingX = Mathf.Max(spacingX, d.width + 1.5f);
                spacingZ = Mathf.Max(spacingZ, d.length + 2f);
            }
            for (int i = 0; i < defs.Count; i++)
            {
                int cx = i % cols, cz = i / cols;
                var go = VehicleFactory.Create(defs[i], opts);
                go.transform.SetParent(parent.transform, false);
                go.transform.localPosition = new Vector3((cx - (cols - 1) * 0.5f) * spacingX, 0f, (cz - (rows - 1) * 0.5f) * spacingZ);
                var input = go.GetComponent<PlayerVehicleInput>();
                if (input != null) { input.inputEnabled = !hasPlayer; hasPlayer = true; }
                if (waypoints != null && go.GetComponent<VehicleController>() != null && (input == null || !input.inputEnabled))
                {
                    var ai = go.AddComponent<SimpleWaypointDriver>();
                    ai.waypointParent = waypoints;
                    ai.cruiseThrottle = UnityEngine.Random.Range(0.45f, 0.8f);
                }
            }
            Selection.activeGameObject = parent;
        }

        public static string SaveAsPrefab(VehicleDefinition d, VehicleBuildOptions opts, string path = null)
        {
            if (string.IsNullOrEmpty(path))
                path = EditorUtility.SaveFilePanelInProject("Save Vehicle Prefab", SafeName(d.vehicleName), "prefab", "Choose where to save the vehicle prefab. Meshes and materials are saved next to it.");
            if (string.IsNullOrEmpty(path)) return null;

            var go = VehicleFactory.Create(d, opts);
            try
            {
                string dir = Path.GetDirectoryName(path).Replace('\\', '/');
                string baseName = Path.GetFileNameWithoutExtension(path);
                string assetDir = dir + "/" + baseName + "_Assets";
                if (!AssetDatabase.IsValidFolder(assetDir)) AssetDatabase.CreateFolder(dir, baseName + "_Assets");
                var gv = go.GetComponent<GeneratedVehicle>();
                foreach (var m in gv.meshes)
                {
                    m.name = SafeName(m.name);
                    AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(assetDir + "/" + m.name + ".asset"));
                }
                foreach (var m in gv.materials)
                {
                    m.name = SafeName(m.name);
                    AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(assetDir + "/" + m.name + ".mat"));
                }
                go.name = baseName;
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, path, out bool ok);
                AssetDatabase.SaveAssets();
                if (ok) { EditorGUIUtility.PingObject(prefab); Debug.Log($"Car Studio: saved {path}"); }
                return ok ? path : null;
            }
            finally
            {
                DestroyImmediate(go);
            }
        }

        static string SafeName(string s)
        {
            s = Regex.Replace(s ?? "Vehicle", @"[^A-Za-z0-9 _\-]", "");
            return string.IsNullOrWhiteSpace(s) ? "Vehicle" : s.Trim();
        }

        // ====================================================================== preview
        void EnsurePreview()
        {
            if (preview != null) return;
            preview = new PreviewRenderUtility();
            preview.camera.fieldOfView = 30f;
            preview.camera.nearClipPlane = 0.05f;
            preview.camera.farClipPlane = 500f;
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = new Color(0.2f, 0.22f, 0.25f);
            preview.lights[0].intensity = 1.3f;
            preview.lights[0].transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            preview.lights[1].intensity = 0.6f;
            preview.lights[1].transform.rotation = Quaternion.Euler(20f, 150f, 0f);
            preview.ambientColor = new Color(0.35f, 0.37f, 0.4f);

            var mb = new MeshBuilder();
            mb.Block(new Vector3(0f, -0.03f, 0f), new Vector3(16f, 0.06f, 16f), 0.03f, MatSlot.Paint);
            var mesh = mb.ToMesh("CarStudioGround", out _);
            previewGround = new GameObject("Ground") { hideFlags = HideFlags.HideAndDontSave };
            previewGround.AddComponent<MeshFilter>().sharedMesh = mesh;
            groundMat = VehicleMaterials.Make("CarStudioGround", new Color(0.42f, 0.44f, 0.46f), 0f, 0.2f);
            groundMat.hideFlags = HideFlags.HideAndDontSave;
            previewGround.AddComponent<MeshRenderer>().sharedMaterial = groundMat;
            preview.AddSingleGO(previewGround);
        }

        void RebuildPreview()
        {
            DestroyPreviewVehicle();
            previewVehicle = VehicleFactory.Create(Def, VehicleBuildOptions.VisualOnly);
            SetHideFlagsRecursive(previewVehicle, HideFlags.HideAndDontSave);
            preview.AddSingleGO(previewVehicle);
            previewBounds = new Bounds(Vector3.up * Def.height * 0.5f, Vector3.zero);
            foreach (var r in previewVehicle.GetComponentsInChildren<Renderer>()) previewBounds.Encapsulate(r.bounds);
            float s = Mathf.Max(previewBounds.size.x, previewBounds.size.y, previewBounds.size.z) / 4.5f;
            previewGround.transform.localScale = new Vector3(Mathf.Max(1f, s), 1f, Mathf.Max(1f, s));
            dirty = false;
        }

        static void SetHideFlagsRecursive(GameObject go, HideFlags f)
        {
            go.hideFlags = f;
            foreach (Transform c in go.transform) SetHideFlagsRecursive(c.gameObject, f);
        }

        void DestroyPreviewVehicle()
        {
            if (previewVehicle == null) return;
            var gv = previewVehicle.GetComponent<GeneratedVehicle>();
            if (gv != null) gv.DestroyGeneratedAssets();
            DestroyImmediate(previewVehicle);
            previewVehicle = null;
        }

        void DrawPreview(Rect rect)
        {
            if (rect.width < 10 || rect.height < 10) return;
            EnsurePreview();
            if (dirty || previewVehicle == null)
            {
                try { RebuildPreview(); }
                catch (Exception e) { Debug.LogException(e); dirty = false; }
            }

            HandlePreviewInput(rect);
            if (Event.current.type != EventType.Repaint) { DrawPreviewOverlay(rect); return; }

            float radius = Mathf.Max(0.5f, previewBounds.extents.magnitude);
            float dist = radius / Mathf.Sin(preview.camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.95f * zoom;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            var center = previewBounds.center;
            preview.camera.transform.position = center - rot * Vector3.forward * dist;
            preview.camera.transform.rotation = rot;
            preview.camera.farClipPlane = dist * 4f + 50f;

            preview.BeginPreview(rect, GUIStyle.none);
            preview.Render(true);
            var tex = preview.EndPreview();
            GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill, false);
            DrawPreviewOverlay(rect);
        }

        void DrawPreviewOverlay(Rect rect)
        {
            var d = Def;
            var label = new GUIStyle(EditorStyles.whiteBoldLabel) { fontSize = 14 };
            GUI.Label(new Rect(rect.x + 10, rect.y + 8, rect.width - 20, 22), d.vehicleName, label);
            var mini = new GUIStyle(EditorStyles.whiteMiniLabel);
            string variant = VehicleDefinition.GetVariantNames(d.type)[Mathf.Clamp(d.variant, 0, VehicleDefinition.GetVariantNames(d.type).Length - 1)];
            GUI.Label(new Rect(rect.x + 10, rect.y + 28, rect.width - 20, 18),
                $"{d.type} ({variant})   {d.length:0.00} x {d.width:0.00} x {d.height:0.00} m   seed {d.seed}", mini);
            GUI.Label(new Rect(rect.x + 10, rect.yMax - 22, 300, 18), "Drag: orbit   Scroll: zoom   Double-click: reset view", mini);
            turntable = GUI.Toggle(new Rect(rect.xMax - 92, rect.y + 8, 84, 18), turntable, "Turntable", EditorStyles.miniButton);
            if (turntable) lastTime = lastTime == 0 ? EditorApplication.timeSinceStartup : lastTime;
        }

        void HandlePreviewInput(Rect rect)
        {
            var e = Event.current;
            if (!rect.Contains(e.mousePosition)) return;
            if (e.type == EventType.MouseDrag)
            {
                yaw += e.delta.x * 0.5f;
                pitch = Mathf.Clamp(pitch + e.delta.y * 0.4f, -5f, 85f);
                e.Use(); Repaint();
            }
            else if (e.type == EventType.ScrollWheel)
            {
                zoom = Mathf.Clamp(zoom * (1f + e.delta.y * 0.04f), 0.3f, 3f);
                e.Use(); Repaint();
            }
            else if (e.type == EventType.MouseDown && e.clickCount == 2)
            {
                yaw = 145f; pitch = 18f; zoom = 1f;
                e.Use(); Repaint();
            }
        }
    }
}
