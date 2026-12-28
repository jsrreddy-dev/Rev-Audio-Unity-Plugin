using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RevAudio
{
    [CustomEditor(typeof(RevEngine)), CanEditMultipleObjects]
    internal sealed class RevEngineEditor : Editor
    {
        static bool advanced;
        RevCarSound[] cars;

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        void OnEnable() => FindCars();

        void OnDisable()
        {
            if (target is RevEngine engine) engine.Testing = false; // never leave a car stuck in test mode
        }

        void FindCars() => cars = AssetDatabase.FindAssets("t:RevCarSound").Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RevCarSound>).Where(c => c != null).OrderBy(c => c.name).ToArray();

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var sound = serializedObject.FindProperty("sound");
            Car(sound);
            Show("volume");
            var source = serializedObject.FindProperty("rpmSource");
            EditorGUILayout.PropertyField(source, new GUIContent("RPM Source", source.tooltip));
            if (source.enumValueIndex == (int)RevRpmSource.EstimateFromSpeed) Show("topSpeed");
            Show("distance");
            Show("echo");
            Show("randomize");

            advanced = EditorGUILayout.Foldout(advanced, "Advanced", true);
            if (advanced)
                using (new EditorGUI.IndentLevelScope())
                {
                    Show("randomAmount");
                    var placement = Show("placement");
                    if (placement.enumValueIndex == (int)RevPlacement.InTheWorld)
                    {
                        Show("fullVolumeWithin");
                        Show("silentBeyond");
                        Show("passByEffect");
                    }
                    Show("quality");
                    Show("mixerGroup");
                }
            serializedObject.ApplyModifiedProperties();

            if (targets.Length == 1) TestPanel((RevEngine)target);
        }

        SerializedProperty Show(string field)
        {
            var p = serializedObject.FindProperty(field);
            EditorGUILayout.PropertyField(p);
            return p;
        }

        void Car(SerializedProperty sound)
        {
            var current = sound.objectReferenceValue as RevCarSound;
            if (cars.Any(c => c == null)) FindCars();
            int at = System.Array.IndexOf(cars, current);
            EditorGUI.showMixedValue = sound.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            int pick = EditorGUILayout.Popup(new GUIContent("Car", "Which car this is."), at, cars.Select(c => new GUIContent(c.name)).ToArray());
            if (EditorGUI.EndChangeCheck() && pick >= 0) sound.objectReferenceValue = cars[pick];
            EditorGUI.showMixedValue = false;
            EditorGUILayout.PropertyField(sound, new GUIContent("Car Sound", sound.tooltip));

            if (current == null) EditorGUILayout.HelpBox("Choose a car, or this engine stays silent.", MessageType.Warning);
            else if (!current.HasHit) EditorGUILayout.HelpBox("This car sound has no engine hit yet. Click Edit and choose one.", MessageType.Warning);
            else if (!sound.hasMultipleDifferentValues)
            {
                bool builtIn = AssetDatabase.GetAssetPath(current).StartsWith("Packages/");
                if (GUILayout.Button(builtIn ? new GUIContent("Customize This Car", "Makes your own copy in Assets, which package updates never overwrite.") : new GUIContent("Edit This Car")))
                {
                    if (builtIn)
                    {
                        current = Copy(current);
                        sound.objectReferenceValue = current;
                        FindCars();
                    }
                    EditorGUIUtility.PingObject(current);
                    EditorUtility.OpenPropertyEditor(current);
                }
            }
        }

        internal static RevCarSound Copy(RevCarSound car)
        {
            const string folder = "Assets/Rev Audio Cars";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Rev Audio Cars");
            var copy = Instantiate(car);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/My {car.name}.asset");
            copy.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        static void TestPanel(RevEngine engine)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Test", EditorStyles.boldLabel);
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Press Play to rev this car and change gears from here.", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField($"Gear {engine.Gear} of {engine.GearCount}     {engine.Rpm:0} of {engine.MaxRpm:0} RPM", EditorStyles.largeLabel);
            engine.Testing = EditorGUILayout.Toggle(new GUIContent("Take Control", "On = this panel drives the engine instead of your game."), engine.Testing);
            using (new EditorGUI.DisabledScope(!engine.Testing))
            {
                engine.TestThrottle = EditorGUILayout.Slider("Throttle", engine.TestThrottle, 0, 1);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Gear Down", GUILayout.Height(30))) engine.ShiftDown();
                    if (GUILayout.Button("Gear Up", GUILayout.Height(30))) engine.ShiftUp();
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Full Throttle", GUILayout.Height(24))) engine.TestThrottle = 1;
                    if (GUILayout.Button("Lift Off", GUILayout.Height(24))) engine.TestThrottle = 0;
                }
            }
        }

        [MenuItem("GameObject/Audio/Rev Engine", false, 10)]
        static void Create(MenuCommand command)
        {
            var g = new GameObject("Rev Engine", typeof(RevEngine));
            GameObjectUtility.SetParentAndAlign(g, command.context as GameObject);
            Undo.RegisterCreatedObjectUndo(g, "Create Rev Engine");
            Selection.activeObject = g;
        }
    }
}
