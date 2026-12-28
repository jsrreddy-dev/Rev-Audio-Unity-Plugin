using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RevAudio.Tests
{
    public class ImportTests
    {
        const string Folder = "Assets/RevAudioImportTest", Wav = Folder + "/hit.wav";

        [SetUp] public void Make() => AssetDatabase.CreateFolder("Assets", "RevAudioImportTest");
        [TearDown] public void Clean() => AssetDatabase.DeleteAsset(Folder);

        static void Write(int frames, float level)
        {
            using (var w = new BinaryWriter(File.Create(Wav)))
            {
                int bytes = frames * 4;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(44100); w.Write(44100 * 4); w.Write((short)4); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                for (int i = 0; i < frames; i++) { short v = (short)(Math.Sin(i * 0.1) * level * 32767); w.Write(v); w.Write(v); }
            }
            AssetDatabase.ImportAsset(Wav);
        }

        static string Import(RevCarSound car) => RevCarSoundEditor.Import(car, AssetDatabase.LoadAssetAtPath<AudioClip>(Wav));

        [Test]
        public void ReadsAStreamedStereoClipAndPutsItsSettingsBack()
        {
            Write(4410, 0.5f);
            var importer = (AudioImporter)AssetImporter.GetAtPath(Wav);
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();

            var car = ScriptableObject.CreateInstance<RevCarSound>();
            Assert.IsNull(Import(car));
            Assert.IsTrue(car.HasHit);
            Assert.AreEqual(4410, car.Hit.Length);
            Assert.AreEqual(44100, car.HitRate);
            Assert.AreEqual(0.95f, Mathf.Max(car.Hit), 0.01f, "levelled");
            Assert.AreEqual(0.95f * Mathf.Sin(5), car.Hit[50], 0.01f);
            Assert.AreEqual(AudioClipLoadType.Streaming, ((AudioImporter)AssetImporter.GetAtPath(Wav)).defaultSampleSettings.loadType);
        }

        [Test]
        public void SilentClipIsRefusedAndTheOldHitKept()
        {
            var car = ScriptableObject.CreateInstance<RevCarSound>();
            car.SetHit(new[] { 0f, 1f, 0f }, 48000);
            Write(1000, 0);
            StringAssert.Contains("silent", Import(car));
            Assert.AreEqual(3, car.Hit.Length);
        }

        [Test]
        public void LongRecordingIsCutToOneSecond()
        {
            Write(44100 * 3, 0.5f);
            var car = ScriptableObject.CreateInstance<RevCarSound>();
            Assert.IsNull(Import(car));
            Assert.AreEqual(44100, car.Hit.Length);
        }

        [Test]
        public void CustomizingMakesAnIndependentCopy()
        {
            var original = CoreTests.Car("F1");
            float gain = original.gain;
            var copy = RevEngineEditor.Copy(original);
            try
            {
                copy.gain = 1;
                Assert.AreEqual(gain, original.gain);
                CollectionAssert.AreEqual(original.Hit, copy.Hit);
                StringAssert.StartsWith("Assets/Rev Audio Cars/My F1", AssetDatabase.GetAssetPath(copy));
            }
            finally
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(copy));
                if (AssetDatabase.FindAssets("", new[] { "Assets/Rev Audio Cars" }).Length == 0) AssetDatabase.DeleteAsset("Assets/Rev Audio Cars");
            }
        }
    }
}
