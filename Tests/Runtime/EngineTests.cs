using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RevAudio.Tests
{
    public class EngineTests
    {
        readonly List<Object> made = new List<Object>();

        T Track<T>(T o) where T : Object { made.Add(o); return o; }

        RevCarSound Car()
        {
            var car = Track(ScriptableObject.CreateInstance<RevCarSound>());
            car.SetHit(Enumerable.Range(0, 2400).Select(i => Mathf.Sin(i * 0.13f) * Mathf.Exp(-i / 400f)).ToArray(), 48000);
            return car;
        }

        RevEngine Engine(RevCarSound car, Vector3 at = default)
        {
            var g = Track(new GameObject("Test car"));
            g.transform.position = at;
            g.SetActive(false);
            var e = g.AddComponent<RevEngine>();
            e.Sound = car;
            g.SetActive(true);
            return e;
        }

        AudioListener Ear() => Track(new GameObject("Ear")).AddComponent<AudioListener>();

        // Works without a sound card: asks the output for its next piece of sound directly.
        static float[] Listen(CarOutput output, int blocks = 8)
        {
            output.Source.Stop(); // or the sound card would play the same car at the same time
            var all = new List<float>();
            var block = new float[2048];
            for (int i = 0; i < blocks; i++) { output.Render(block, 1024); all.AddRange(block); }
            return all.ToArray();
        }

        static float BiggestStep(float[] x) => Enumerable.Range(2, x.Length - 2).Max(i => Mathf.Abs(x[i] - x[i - 2]));

        static float Loudness(float[] x) => Mathf.Sqrt(x.Sum(v => v * v) / x.Length);

        [UnityTearDown]
        public IEnumerator Clean()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            RevAudioSettings.MasterVolume = 1;
            foreach (var o in made) if (o != null) Object.Destroy(o);
            made.Clear();
            yield return new WaitForSecondsRealtime(0.4f);
        }

        [UnityTest]
        public IEnumerator IdlesBeforeTheGameSendsAnything()
        {
            Ear();
            var e = Engine(Car());
            yield return null; yield return null;
            Assert.AreEqual(900, e.Rpm);
            Assert.Greater(Loudness(Listen(e.Output)), 0.01f);
        }

        [UnityTest]
        public IEnumerator NoSoundAssignedIsSilentWithMessage()
        {
            LogAssert.Expect(LogType.Warning, "Rev Engine on 'Test car' has no car sound, so it is silent. Choose one in its Car Sound field.");
            var e = Engine(null);
            yield return null; yield return null;
            Assert.AreEqual(0, Loudness(Listen(e.Output)));
            Assert.IsFalse(e.ShiftUp());
            e.Sound = Car();
            yield return null; yield return null;
            Assert.Greater(Loudness(Listen(e.Output)), 0.01f, "sounds as soon as a car is chosen");
        }

        [UnityTest]
        public IEnumerator EmptyCarSoundIsSilentWithMessage()
        {
            var empty = Track(ScriptableObject.CreateInstance<RevCarSound>());
            empty.name = "Empty";
            LogAssert.Expect(LogType.Warning, "Car sound 'Empty' has no engine hit, so it is silent. Select it and choose an Engine Hit.");
            var e = Engine(empty);
            yield return null; yield return null;
            Assert.AreEqual(0, Loudness(Listen(e.Output)));
        }

        [UnityTest]
        public IEnumerator DisablingFadesOutAndCleansUp()
        {
            Ear();
            var e = Engine(Car());
            yield return null; yield return null;
            var output = e.Output;
            var before = Listen(output, 40);
            float normal = BiggestStep(before);
            e.gameObject.SetActive(false);
            var x = Listen(output, 3);
            Assert.LessOrEqual(BiggestStep(before.Skip(before.Length - 2048).Concat(x).ToArray()), normal * 1.1f, "no click");
            Assert.AreEqual(0, x.Skip(x.Length - 2048).Max(Mathf.Abs), "silent after one piece");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(output == null, "output removed");
        }

        [UnityTest]
        public IEnumerator DestroyingTheCarCleansUp()
        {
            var e = Engine(Car());
            yield return null;
            var output = e.Output;
            Object.Destroy(e.gameObject);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(output == null);
        }

        [UnityTest]
        public IEnumerator MissingListenerPlaysCentred()
        {
            for (var l = Object.FindAnyObjectByType<AudioListener>(); l != null && l.enabled; l = Object.FindAnyObjectByType<AudioListener>()) Object.DestroyImmediate(l);
            var e = Engine(Car(), new Vector3(500, 0, 0));
            e.Echo = 0; // echo differs left to right on purpose
            yield return null; yield return null;
            Listen(e.Output);
            var x = Listen(e.Output, 100);
            float l2 = 0, r2 = 0;
            for (int i = 0; i < x.Length; i += 2) { l2 += x[i] * x[i]; r2 += x[i + 1] * x[i + 1]; }
            Assert.Greater(l2, 0);
            Assert.AreEqual(1, l2 / r2, 0.05f);
        }

        [UnityTest]
        public IEnumerator FarAwayIsQuieterAndToOneSide()
        {
            Ear();
            var near = Engine(Car(), new Vector3(0, 0, 5));
            var far = Engine(Car(), new Vector3(60, 0, 0));
            yield return null; yield return null;
            Assert.Less(Loudness(Listen(far.Output)), Loudness(Listen(near.Output)) * 0.5f);
            var x = Listen(far.Output);
            Assert.Greater(Loudness(x.Where((v, i) => i % 2 == 1).ToArray()), 1.5f * Loudness(x.Where((v, i) => i % 2 == 0).ToArray()));
        }

        [UnityTest]
        public IEnumerator PausingIsSilentAndResumes()
        {
            Ear();
            var e = Engine(Car());
            yield return null; yield return null;
            Time.timeScale = 0;
            yield return null; yield return null;
            Listen(e.Output, 2);
            Assert.AreEqual(0, Loudness(Listen(e.Output)));
            Time.timeScale = 1;
            yield return null; yield return null;
            Assert.Greater(Loudness(Listen(e.Output)), 0.01f);
        }

        [UnityTest]
        public IEnumerator ZeroRpmIsEngineOff()
        {
            Ear();
            var car = Car();
            var e = Engine(car);
            e.Echo = 0;
            e.Rpm = 0;
            yield return null; yield return null;
            Listen(e.Output, 2);
            Assert.Less(Loudness(Listen(e.Output)), 0.001f);
        }

        [UnityTest]
        public IEnumerator SwitchingCarsFadesTheOldOneOut()
        {
            Ear();
            var e = Engine(Car());
            yield return null; yield return null;
            var old = e.Output;
            var before = Listen(old, 40);
            e.Sound = Car();
            yield return null;
            Assert.AreNotSame(old, e.Output);
            var x = before.Skip(before.Length - 2048).Concat(Listen(old, 3)).ToArray();
            Assert.LessOrEqual(BiggestStep(x), BiggestStep(before) * 1.1f, "no click");
            Assert.AreEqual(0, x.Skip(x.Length - 2048).Max(Mathf.Abs));
            Assert.Greater(Loudness(Listen(e.Output)), 0.01f);
        }

        [UnityTest]
        public IEnumerator SwitchingBetweenTwoListenersKeepsDistance()
        {
            var chase = Ear();
            var cockpit = Ear();
            cockpit.enabled = false;
            var far = Engine(Car(), new Vector3(290, 0, 0));
            for (int i = 0; i < 6; i++)
            {
                yield return null;
                Assert.AreEqual(290, far.Metres, 1, $"switch {i}");
                chase.enabled = !chase.enabled;
                cockpit.enabled = !cockpit.enabled;
            }
        }

        [UnityTest]
        public IEnumerator BadValuesFromTheGameAreIgnored()
        {
            Ear();
            var e = Engine(Car());
            e.Rpm = 3000;
            yield return null;
            e.Rpm = float.NaN; e.Speed = float.NaN; e.Throttle = float.NaN; e.Volume = float.PositiveInfinity;
            yield return null; yield return null;
            Assert.AreEqual(3000, e.Rpm);
            Assert.AreEqual(1, e.Volume);
            Assert.Greater(Loudness(Listen(e.Output)), 0.01f);
        }

        [UnityTest]
        public IEnumerator ChangingIdleChangesIdleSound()
        {
            var car = Car();
            var e = Engine(car);
            yield return null; yield return null;
            car.idleRpm = 1800;
            yield return null; yield return null;
            Assert.AreEqual(1800, e.Rpm);
        }

        [UnityTest]
        public IEnumerator EditingACarDoesNotRestartIt()
        {
            var car = Car();
            var e = Engine(car);
            yield return null; yield return null;
            var mixer = e.Output.Mixer;
            car.gain = 3;
            typeof(RevCarSound).GetMethod("OnValidate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(car, null); // what the Inspector does
            yield return null;
            Assert.AreSame(mixer, e.Output.Mixer);
        }

        [UnityTest]
        public IEnumerator NearestCarsGetFullQuality()
        {
            Ear();
            RevAudioSettings.FullQualityCars = 2;
            var cars = new[] { 40, 10, 30, 20 }.Select(z => Engine(Car(), new Vector3(0, 0, z))).ToArray();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(new[] { true, false, true, false }, cars.Select(c => c.IsLight).ToArray());
            cars[0].Quality = RevQuality.Full;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(new[] { false, false, true, false }, cars.Select(c => c.IsLight).ToArray());
            RevAudioSettings.FullQualityCars = 8;
        }

        [Test]
        public void LoudnessFallsSmoothlyToSilence()
        {
            float last = 2;
            for (float m = 0; m <= 320; m += 5)
            {
                RevEngine.Fade(m, 10, 300, out float loud, out _);
                Assert.LessOrEqual(loud, last);
                last = loud;
            }
            Assert.AreEqual(0, last);
        }
    }
}
