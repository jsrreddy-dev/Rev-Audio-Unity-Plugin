using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace RevAudio.Tests
{
    public class CoreTests
    {
        const int Rate = 48000, Block = 512;

        // Overall level, then six bands, in dB. Measured from the approved listening test at idle, mid and redline,
        // full throttle, with echo and distance at 0.
        static readonly (string car, float rev, double[] level)[] Approved =
        {
            ("F1", 0f, new[] { -17.8, -34.5, -33.0, -29.8, -27.1, -26.0, -28.1 }),
            ("F1", 0.5f, new[] { -14.9, -35.0, -34.6, -26.8, -24.9, -22.7, -23.7 }),
            ("F1", 1f, new[] { -12.3, -34.4, -34.8, -28.2, -20.2, -21.0, -20.6 }),
            ("GT3", 0f, new[] { -18.4, -29.2, -28.2, -28.5, -28.0, -30.7, -33.9 }),
            ("GT3", 0.5f, new[] { -14.4, -29.9, -26.1, -23.7, -23.2, -25.7, -28.4 }),
            ("GT3", 1f, new[] { -12.3, -32.7, -25.0, -23.5, -20.8, -22.0, -23.8 }),
            ("LMH", 0f, new[] { -17.6, -24.0, -26.6, -27.9, -30.5, -34.9, -37.9 }),
            ("LMH", 0.5f, new[] { -14.4, -24.0, -22.7, -24.9, -26.1, -29.9, -30.7 }),
            ("LMH", 1f, new[] { -12.6, -30.6, -20.7, -22.4, -23.1, -25.7, -26.1 }),
            ("NASCAR", 0f, new[] { -15.5, -19.3, -26.5, -28.9, -31.2, -34.8, -36.4 }),
            ("NASCAR", 0.5f, new[] { -14.4, -22.1, -23.1, -24.7, -26.2, -29.0, -30.5 }),
            ("NASCAR", 1f, new[] { -12.1, -23.3, -23.5, -20.5, -23.0, -24.8, -25.9 }),
            ("Rally", 0f, new[] { -17.8, -24.4, -27.8, -28.3, -30.3, -33.3, -33.9 }),
            ("Rally", 0.5f, new[] { -14.7, -23.1, -24.9, -24.5, -25.9, -28.3, -28.1 }),
            ("Rally", 1f, new[] { -11.9, -23.3, -21.7, -23.4, -23.0, -24.0, -24.0 }),
        };

        internal static RevCarSound Car(string name) =>
            AssetDatabase.LoadAssetAtPath<RevCarSound>($"Packages/com.jsrreddy.rev-audio/Runtime/Cars/{name}.asset");

        static CarState State(RevCarSound car, float rev)
        {
            float rpm = Mathf.Lerp(car.idleRpm, car.redline, rev);
            return new CarState
            {
                HitsPerSecond = rpm / 60 * car.hitsPerTurn, Pitch = car.pitch.Evaluate(rev), EngineLevel = car.volume.Evaluate(rev),
                Rpm = rpm, Rev = rev, Throttle = 1, Speed = 0.4f, Running = 1, Level = 1
            };
        }

        static float[] Render(CarMixer mixer, CarState state, float seconds, float skip = 0.5f)
        {
            var block = new float[Block * 2];
            for (int i = 0; i < skip * Rate / Block; i++) mixer.Render(block, Block, state);
            var all = new float[(int)(seconds * Rate / Block) * Block * 2];
            for (int i = 0; i < all.Length; i += block.Length) { mixer.Render(block, Block, state); Array.Copy(block, 0, all, i, block.Length); }
            return all;
        }

        static float[] Hits(float[] hit, float hz, float pitch, float ring, float gain)
        {
            var voice = new EngineVoice(hit, Rate, Rate);
            var all = new float[Rate * 2];
            var block = new float[Block * 2];
            for (int i = 0; i + block.Length <= all.Length; i += block.Length)
            {
                Array.Clear(block, 0, block.Length);
                voice.Render(block, Block, hz, pitch, gain, ring, 0, null, EngineVoice.MaxRepeats, 1);
                Array.Copy(block, 0, all, i, block.Length);
            }
            return all;
        }

        static double Tone(float[] stereo, double hz)
        {
            double a = 0, b = 0;
            for (int i = 0; i < stereo.Length / 2; i++) { double w = 2 * Math.PI * hz * i / Rate; a += stereo[i * 2] * Math.Cos(w); b += stereo[i * 2] * Math.Sin(w); }
            return Math.Sqrt(a * a + b * b);
        }

        static float[] Ring() => Enumerable.Range(0, Rate / 10).Select(i => (float)(Math.Sin(2 * Math.PI * 1000 * i / Rate) * Math.Exp(-i * 150.0 / Rate))).ToArray();

        [TestCase(26.7f), TestCase(233.3f)]
        public void RepeatsAtRequestedRate(float hz)
        {
            var click = Enumerable.Range(0, 64).Select(i => (float)Math.Sin(Math.PI * i / 63)).ToArray();
            var x = Hits(click, hz, 1, 0.08f, 0.7f);
            int heard = 0;
            bool on = false;
            for (int i = 0; i < x.Length; i += 2) if (!on && x[i] > 0.05f) { heard++; on = true; } else if (x[i] < 0.01f) on = false;
            Assert.AreEqual(hz, heard, 3);
        }

        [TestCase(25, 1f), TestCase(100, 1f), TestCase(200, 1f), TestCase(200, 1.5f)]
        public void ToneFollowsPitchNotRepeatRate(int hz, float pitch)
        {
            var x = Hits(Ring(), hz, pitch, 0.05f, 0.2f);
            int loudest = Enumerable.Range(1, 5000 / hz).OrderByDescending(k => Tone(x, k * hz)).First() * hz;
            Assert.AreEqual(1000 * pitch, loudest, hz);
        }

        [Test]
        public void TimingIsEven()
        {
            var x = Hits(Ring(), 233.3f, 1, 0.05f, 0.2f);
            Assert.Less(Tone(x, 233.3 * 4.5), Tone(x, 233.3 * 4) * 0.03);
        }

        [Test]
        public void MatchesApprovedTest([ValueSource(nameof(Approved))] (string car, float rev, double[] level) wanted)
        {
            var car = Car(wanted.car);
            var got = Meter.Measure(Render(new CarMixer(car, Rate), State(car, wanted.rev), 3, 1), Rate);
            string all = $"{wanted.car} at {wanted.rev}: wanted {string.Join(" ", wanted.level.Select(v => v.ToString("0.0")))}, got {string.Join(" ", got.Select(v => v.ToString("0.0")))}";
            Assert.AreEqual(wanted.level[0], got[0], 1, all);
            for (int i = 1; i < got.Length; i++) Assert.AreEqual(wanted.level[i], got[i], 2, all);
        }

        static RevCarSound Quiet()
        {
            var car = ScriptableObject.CreateInstance<RevCarSound>();
            car.noise = new RevNoiseMix { exhaust = 0, intake = 0, turbo = 0, gearbox = 0, roadAndWind = 0, pops = 0, shiftCrack = 0 };
            return car;
        }

        [Test]
        public void AllNoiseOffIsSilent() => Assert.Less(Render(new CarMixer(Quiet(), Rate), State(Quiet(), 1), 1).Max(Math.Abs), 1e-6f);

        [TestCase("exhaust"), TestCase("intake"), TestCase("turbo"), TestCase("gearbox"), TestCase("roadAndWind"), TestCase("pops")]
        public void EachNoiseLayerIsAudibleAlone(string layer)
        {
            var car = Quiet();
            typeof(RevNoiseMix).GetField(layer).SetValue(car.noise, 1f);
            var state = State(car, 1);
            if (layer == "pops") { state.Lifting = true; state.Throttle = 0; }
            Assert.Greater(Meter.Level(Render(new CarMixer(car, Rate), state, 2)), -40);
        }

        [Test]
        public void ShiftCrackIsHeardOnceAndDiesAway()
        {
            var mixer = new CarMixer(Quiet(), Rate);
            var state = State(Quiet(), 1);
            Render(mixer, state, 0.1f);
            mixer.Crack(1);
            Assert.Greater(Meter.Level(Render(mixer, state, 0.1f, 0)), -25);
            Assert.Less(Meter.Level(Render(mixer, state, 0.1f, 0.5f)), -80);
        }

        [Test]
        public void DistanceMufflesAndQuiets()
        {
            var car = Car("GT3");
            var near = State(car, 0.5f);
            var far = near;
            far.Muffle = 1; far.Level = 0.4f;
            var a = Meter.Measure(Render(new CarMixer(car, Rate), near, 2), Rate);
            var b = Meter.Measure(Render(new CarMixer(car, Rate), far, 2), Rate);
            Assert.Less(b[0], a[0] - 7);
            Assert.Less(b[6] - b[0], a[6] - a[0] - 10, "highs should drop far more than the whole");
        }

        // Loudness of the echo alone against the direct sound, measured from Unity's reverb in the approved listening test.
        [TestCase(250, 0.74), TestCase(1000, 0.57), TestCase(4000, 0.26)]
        public void EchoMatchesApprovedTest(int hz, double wanted)
        {
            var space = new Surroundings(Rate);
            var random = new System.Random(3);
            var block = new float[Block * 2];
            double direct = 0, echo = 0, cross = 0, l2 = 0, r2 = 0, a = 0, b = 0, w = 2 * Math.Sin(Math.PI * hz / Rate);
            for (int n = 0; n < 900; n++)
            {
                var dry = new float[Block * 2];
                for (int i = 0; i < Block; i++) { a += w * b; b += w * ((random.NextDouble() * 2 - 1) - a - 0.3 * b); dry[i * 2] = dry[i * 2 + 1] = (float)b * 0.1f; }
                Array.Copy(dry, block, block.Length);
                space.Apply(block, Block, 1, 0, 0, 1);
                if (n < 300) continue;
                float dryLevel = (float)Math.Pow(10, -0.35);
                for (int i = 0; i < Block; i++)
                {
                    double l = block[i * 2] - dry[i * 2] * dryLevel, r = block[i * 2 + 1] - dry[i * 2] * dryLevel;
                    direct += dry[i * 2] * dry[i * 2]; echo += (l * l + r * r) / 2; cross += l * r; l2 += l * l; r2 += r * r;
                }
            }
            Assert.AreEqual(0, 20 * Math.Log10(Math.Sqrt(echo / direct) / wanted), 3, $"echo/direct {Math.Sqrt(echo / direct):0.00}, wanted {wanted}");
            Assert.Less(Math.Abs(cross / Math.Sqrt(l2 * r2)), 0.4, "left and right should differ");
        }

        [Test]
        public void EchoDiesAwayInAboutASecond()
        {
            var space = new Surroundings(Rate);
            var block = new float[Block * 2];
            var random = new System.Random(1);
            double Run(float input, int blocks)
            {
                double last = 0;
                for (int n = 0; n < blocks; n++)
                {
                    for (int i = 0; i < Block; i++) block[i * 2] = block[i * 2 + 1] = input * (float)(random.NextDouble() * 2 - 1);
                    space.Apply(block, Block, 1, 0, 0, 1);
                    last = Meter.Level(block);
                }
                return last;
            }
            double start = Run(0.3f, 200);
            Assert.Less(Run(0, 94), start - 25, "one second later");
            Assert.Less(Run(0, 190), -90, "three seconds later");
        }

        [Test]
        public void NothingEverClips()
        {
            var car = UnityEngine.Object.Instantiate(Car("Rally"));
            car.noise = new RevNoiseMix { exhaust = 1, intake = 1, turbo = 1, gearbox = 1, roadAndWind = 1, pops = 1, shiftCrack = 1 };
            car.gain = 20; car.engineLevel = 1;
            var state = State(car, 1);
            state.Echo = 1; state.Level = 1; state.Speed = 1; state.Lifting = true;
            Assert.LessOrEqual(Render(new CarMixer(car, Rate), state, 3).Max(Math.Abs), 1f);
        }

        [Test]
        public void PanMovesSound()
        {
            var car = Car("F1");
            var state = State(car, 0.5f);
            state.Pan = 1;
            var x = Render(new CarMixer(car, Rate), state, 1);
            double l = 0, r = 0;
            for (int i = 0; i < x.Length; i += 2) { l += x[i] * x[i]; r += x[i + 1] * x[i + 1]; }
            Assert.Greater(r, l * 10);
            Assert.Greater(l, 0, "the far ear still hears a little");
        }

        [Test]
        public void BadNumbersDoNotSilenceTheCarForGood()
        {
            var car = Car("F1");
            var mixer = new CarMixer(car, Rate);
            var bad = State(car, 0.5f);
            bad.HitsPerSecond = bad.Pitch = bad.EngineLevel = bad.Level = bad.Pan = bad.Echo = bad.Muffle = bad.Speed = bad.Rpm = float.NaN;
            Assert.IsTrue(Render(mixer, bad, 0.2f).All(v => !float.IsNaN(v)));
            Assert.Greater(Meter.Level(Render(mixer, State(car, 0.5f), 1)), -20);
        }

        [Test]
        public void BadNumbersInTheCarSoundRecover([Values("ring", "gain", "engineLevel", "cylinderLevels", "noise", "null noise")] string field)
        {
            var good = Car("GT3");
            var car = UnityEngine.Object.Instantiate(good);
            var mixer = new CarMixer(car, Rate);
            if (field == "ring") car.ring = float.NaN;
            if (field == "gain") car.gain = float.NaN;
            if (field == "engineLevel") car.engineLevel = float.NaN;
            if (field == "cylinderLevels") car.cylinderLevels = new[] { float.NaN };
            if (field == "noise") car.noise = new RevNoiseMix { exhaust = float.NaN, intake = float.NaN, turbo = float.NaN, gearbox = float.NaN, roadAndWind = float.NaN, pops = float.NaN };
            if (field == "null noise") car.noise = null;
            Assert.IsTrue(Render(mixer, State(car, 1), 0.2f).All(v => !float.IsNaN(v)));
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(good), car);
            Assert.Greater(Meter.Level(Render(mixer, State(car, 0.5f), 1)), -20);
        }

        [Test]
        public void SwitchingTheEngineOffFadesOut([Values("F1", "NASCAR")] string name)
        {
            var car = Car(name);
            var mixer = new CarMixer(car, Rate);
            var state = State(car, 0);
            var x = Render(mixer, state, 1).ToList();
            float normal = Enumerable.Range(2, x.Count - 2).Max(i => Math.Abs(x[i] - x[i - 2]));
            state.Running = 0; state.HitsPerSecond = 0; state.Rpm = 0; state.Speed = 0;
            var off = Render(mixer, state, 0.5f, 0);
            x = x.Skip(x.Count - 2).Concat(off).ToList();
            Assert.LessOrEqual(Enumerable.Range(2, x.Count - 2).Max(i => Math.Abs(x[i] - x[i - 2])), normal * 1.1f, "no click");
            Assert.Greater(Meter.Level(off.Take(Rate / 100 * 2).ToArray()), -50, "still audible in the first 10 ms");
            Assert.Less(Meter.Level(off.Skip(off.Length - 4096).ToArray()), -70);
        }

        [Test]
        public void SameHitAtANewRateIsNoticed()
        {
            var car = ScriptableObject.CreateInstance<RevCarSound>();
            car.SetHit(Ring(), 44100);
            var before = car.Hit;
            car.SetHit(Ring(), 48000);
            Assert.AreNotSame(before, car.Hit);
        }

        // Physics moves cars 50 times a second, whatever the frame rate.
        [Test]
        public void PassByEffectIsRightAtAnyFrameRate([Values(30, 60, 144, 240)] int fps, [Values(20f, 60f, 80f)] float speed)
        {
            var passBy = new PassBy();
            float lo = 9, hi = 0;
            for (int i = 0; i < fps * 2; i++)
            {
                double physicsTime = Math.Floor((double)i / fps * 50) / 50;
                float ratio = passBy.Step((float)(500 - speed * physicsTime), 1, 1f / fps, 0.02f);
                if (i > fps) { lo = Math.Min(lo, ratio); hi = Math.Max(hi, ratio); }
            }
            float right = 343 / (343 - speed);
            Assert.AreEqual(right, lo, 0.012f);
            Assert.AreEqual(right, hi, 0.012f);
        }

        [Test]
        public void TeleportingDoesNotJumpThePitch()
        {
            var passBy = new PassBy();
            for (int i = 0; i < 60; i++) passBy.Step(100, 1, 1 / 60f, 0.02f);
            Assert.AreEqual(1, passBy.Step(20, 1, 1 / 60f, 0.02f), 0.001f);
        }

        [Test]
        public void RenderAllocatesNothing()
        {
            var car = Car("NASCAR");
            var mixer = new CarMixer(car, Rate);
            var state = State(car, 1);
            state.Echo = 0.5f; state.Muffle = 0.5f;
            var block = new float[Block * 2];
            mixer.Render(block, Block, state);
            Assert.That(() => mixer.Render(block, Block, state), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void LightUsesUnderHalfTheTimeOfFullAndSoundsAsLoud()
        {
            var car = Car("NASCAR");
            var full = State(car, 1);
            full.Echo = 0.35f;
            var light = full;
            light.Light = true;
            double Time(CarState s, out double level)
            {
                var mixer = new CarMixer(car, Rate);
                Render(mixer, s, 0.5f);
                double best = 1e9;
                level = 0;
                for (int i = 0; i < 5; i++) { var w = Stopwatch.StartNew(); level = Meter.Level(Render(mixer, s, 0.5f, 0)); best = Math.Min(best, w.Elapsed.TotalMilliseconds); }
                return best;
            }
            double f = Time(full, out double fullLevel), l = Time(light, out double lightLevel);
            TestContext.WriteLine($"full {f / 5:0.00}% of a core, light {l / 5:0.00}%");
            Assert.Less(l, f / 2);
            Assert.AreEqual(fullLevel, lightLevel, 3);
        }
    }
}
