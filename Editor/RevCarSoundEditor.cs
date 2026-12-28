using System;
using UnityEditor;
using UnityEngine;

namespace RevAudio
{
    [CustomEditor(typeof(RevCarSound))]
    internal sealed class RevCarSoundEditor : Editor
    {
        const float LongestHit = 1, UsualHit = 0.2f;
        string problem;

        public override void OnInspectorGUI()
        {
            var car = (RevCarSound)target;
            if (AssetDatabase.GetAssetPath(car).StartsWith("Packages/"))
                EditorGUILayout.HelpBox("This car comes with Rev Audio, and package updates overwrite it. Use Customize This Car on a Rev Engine, or the button below, to make your own copy.", MessageType.Info);
            bool editable = GUI.enabled;
            GUI.enabled = true; // Unity greys out everything in an installed package, but copying is fine
            if (GUILayout.Button("Make A Copy")) EditorUtility.OpenPropertyEditor(RevEngineEditor.Copy(car));
            GUI.enabled = editable;

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(car.sourceClipGuid));
            EditorGUI.BeginChangeCheck();
            clip = (AudioClip)EditorGUILayout.ObjectField(new GUIContent("Engine Hit", "One short engine sound, usually under a tenth of a second. It is copied into this file, so the clip is not added to your game."), clip, typeof(AudioClip), false);
            if (EditorGUI.EndChangeCheck() && clip != null) problem = Import(car, clip);

            float seconds = (float)car.Hit.Length / car.HitRate;
            if (!string.IsNullOrEmpty(problem)) EditorGUILayout.HelpBox(problem, MessageType.Error);
            else if (!car.HasHit) EditorGUILayout.HelpBox("Choose an engine hit, or this car stays silent.", MessageType.Warning);
            else if (seconds > UsualHit) EditorGUILayout.HelpBox($"This hit is {seconds:0.00} seconds long. Rev Audio needs one short hit, not a whole engine recording. See \"Make your own car\" in the guide.", MessageType.Warning);
            else EditorGUILayout.LabelField(" ", $"{(clip == null ? "Built-in hit" : clip.name)}, {seconds * 1000:0} ms", EditorStyles.miniLabel);

            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script");
            serializedObject.ApplyModifiedProperties();
        }

        /// Copies a clip's sound into the car. Returns a message when it can't, otherwise null.
        internal static string Import(RevCarSound car, AudioClip clip)
        {
            string path = AssetDatabase.GetAssetPath(clip);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            AudioImporterSampleSettings before = default;
            bool change = importer != null && (importer.defaultSampleSettings.loadType != AudioClipLoadType.DecompressOnLoad
                || importer.defaultSampleSettings.compressionFormat != AudioCompressionFormat.PCM);
            try
            {
                if (change)
                {
                    // Read it uncompressed, then put the clip's own settings back.
                    before = importer.defaultSampleSettings;
                    var plain = before;
                    plain.loadType = AudioClipLoadType.DecompressOnLoad;
                    plain.compressionFormat = AudioCompressionFormat.PCM;
                    importer.defaultSampleSettings = plain;
                    importer.SaveAndReimport();
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                }
                clip.LoadAudioData();
                var all = new float[clip.samples * clip.channels];
                if (all.Length == 0 || !clip.GetData(all, 0)) return $"Unity couldn't read '{clip.name}'. In its import settings, turn off Load In Background and any platform override. If that doesn't help, save it as a 16-bit WAV.";

                var mono = new float[Mathf.Min(clip.samples, (int)(LongestHit * clip.frequency))];
                float peak = 0;
                for (int i = 0; i < mono.Length; i++)
                {
                    for (int c = 0; c < clip.channels; c++) mono[i] += all[i * clip.channels + c] / clip.channels;
                    peak = Mathf.Max(peak, Math.Abs(mono[i]));
                }
                if (peak < 0.001f) return $"'{clip.name}' is silent.";
                for (int i = 0; i < mono.Length; i++) mono[i] *= 0.95f / peak; // so Gain means the same for every hit

                Undo.RecordObject(car, "Change engine hit");
                car.SetHit(mono, clip.frequency);
                car.sourceClipGuid = AssetDatabase.AssetPathToGUID(path);
                EditorUtility.SetDirty(car);
                return null;
            }
            finally
            {
                if (change) { importer.defaultSampleSettings = before; importer.SaveAndReimport(); }
            }
        }
    }
}
