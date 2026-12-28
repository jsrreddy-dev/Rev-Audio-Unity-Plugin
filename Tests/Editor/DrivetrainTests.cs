using NUnit.Framework;
using UnityEngine;

namespace RevAudio.Tests
{
    public class DrivetrainTests
    {
        const float Dt = 1 / 60f;
        RevCarSound car;

        [SetUp]
        public void Make()
        {
            car = ScriptableObject.CreateInstance<RevCarSound>();
            car.idleRpm = 1000; car.redline = 8000; car.gearRatios = new[] { 3f, 2f, 1.5f, 1f }; car.shiftTime = 0.08f; car.revSpeed = 6000;
        }

        static void Run(float seconds, System.Action step) { for (float t = 0; t < seconds; t += Dt) step(); }

        [Test]
        public void UpshiftDropsRpmByRatio()
        {
            var d = new Drivetrain(car);
            Run(5, () => d.FreeRev(1, Dt));
            float before = d.Rpm;
            Assert.IsTrue(d.Shift(1));
            Assert.IsTrue(d.Cutting);
            Assert.AreEqual(1, d.TakeShift());
            Assert.AreEqual(0, d.TakeShift());
            while (d.Shifting) d.FreeRev(1, Dt);
            Assert.AreEqual(before * 2 / 3, d.Rpm, before * 0.02f);
            Assert.AreEqual(2, d.Gear);
        }

        [Test]
        public void DownshiftRefusedWhenItWouldOverRev()
        {
            var d = new Drivetrain(car);
            d.Shift(1);
            Run(6, () => d.FreeRev(1, Dt));
            Assert.IsFalse(d.Shift(-1));
            Assert.AreEqual(2, d.Gear);
        }

        [Test]
        public void GameOwnedRpmCanAlwaysShift()
        {
            var d = new Drivetrain(car);
            d.Shift(1, true);
            Run(1, () => d.FollowRpm(7900, Dt));
            Assert.IsTrue(d.Shift(-1, true));
            d.FollowRpm(7000, Dt);
            Assert.AreEqual(7000, d.Rpm);
        }

        [Test]
        public void GameWithMoreGearsThanTheCarSoundIsStillHeard()
        {
            var d = new Drivetrain(car);
            for (int i = 0; i < 7; i++)
            {
                Assert.IsTrue(d.Shift(1, true), $"shift {i + 1}");
                Assert.AreEqual(1, d.TakeShift());
                Run(0.5f, () => d.FollowRpm(6000, Dt));
            }
            Assert.AreEqual(4, d.Gear);
        }

        [Test]
        public void FirstGearStopsAtLimit()
        {
            var d = new Drivetrain(car);
            Run(6, () => d.FreeRev(1, Dt));
            Assert.AreEqual(8000 * 0.65f, d.Rpm, 1);
            car.limitRpmPerGear = false;
            Run(6, () => d.FreeRev(1, Dt));
            Assert.AreEqual(8000, d.Rpm, 1);
        }

        [Test]
        public void TopGearReachesRedline()
        {
            var d = new Drivetrain(car);
            for (int g = 1; g < 4; g++) { Assert.IsTrue(d.Shift(1)); Run(1, () => d.FreeRev(1, Dt)); }
            Run(10, () => d.FreeRev(1, Dt));
            Assert.AreEqual(4, d.Gear);
            Assert.AreEqual(8000, d.Rpm, 1);
            Assert.IsFalse(d.Shift(1));
        }

        [TestCase(true), TestCase(false)]
        public void EstimateShiftsUpAndDownWithoutHunting(bool limit)
        {
            car.limitRpmPerGear = limit;
            var d = new Drivetrain(car);
            int shifts = 0;
            for (float v = 0; v < 80; v += 8 * Dt) { d.FollowSpeed(v, 80, 1, Dt); if (d.TakeShift() != 0) shifts++; }
            Assert.AreEqual(4, d.Gear);
            Assert.AreEqual(3, shifts);
            Assert.Greater(d.Rpm, 7500);
            for (float v = 80; v > 0; v -= 20 * Dt) { d.FollowSpeed(v, 80, 0, Dt); if (d.TakeShift() != 0) shifts++; }
            Assert.AreEqual(1, d.Gear);
            Assert.AreEqual(6, shifts);
        }

        [Test]
        public void EstimateHoldsGearAtEverySteadySpeed()
        {
            for (float v = 0; v <= 80; v += 0.5f)
            {
                var d = new Drivetrain(car);
                Run(3, () => d.FollowSpeed(v, 80, 0.5f, Dt));
                d.TakeShift();
                Run(3, () => d.FollowSpeed(v, 80, 0.5f, Dt));
                Assert.AreEqual(0, d.TakeShift(), $"hunting at {v} m/s");
            }
        }

        [Test]
        public void BadNumbersAreClampedAndRecover()
        {
            var d = new Drivetrain(car);
            foreach (float bad in new[] { float.NaN, -1f, 1e9f, float.PositiveInfinity, float.NegativeInfinity })
            {
                d.FollowRpm(bad, Dt);
                Assert.That(d.Rpm, Is.InRange(0, 8800), $"RPM {bad}");
                d.FollowSpeed(bad, 80, bad, Dt);
                Assert.That(d.Rpm, Is.InRange(0, 8800), $"speed {bad}");
                d.FreeRev(bad, Dt);
                Assert.That(d.Rpm, Is.InRange(0, 8800), $"throttle {bad}");
            }
            d.FollowRpm(3000, Dt);
            Assert.AreEqual(3000, d.Rpm);
        }

        [Test]
        public void WobblyRpmIsNotLiftingOff()
        {
            var d = new Drivetrain(car);
            Run(1, () => d.FollowRpm(6000, Dt));
            for (int i = 0; i < 300; i++) { d.FollowRpm(6000 + (i % 2 == 0 ? 10 : -10), Dt); Assert.IsFalse(d.Falling); }
            for (int i = 0; i < 10; i++) d.FollowRpm(6000 - i * 50, Dt);
            Assert.IsTrue(d.Falling, "a real drop is noticed");
        }

        [Test]
        public void BadGearRatiosAreSafe()
        {
            car.gearRatios = new[] { float.NaN, 0, -3, float.PositiveInfinity };
            var d = new Drivetrain(car);
            for (int i = 0; i < 300; i++) { d.FreeRev(1, Dt); d.FollowSpeed(i, 80, 1, Dt); d.Shift(1); Assert.That(d.Rpm, Is.InRange(0, 8800)); }
        }

        [Test]
        public void EmptyGearListBehavesAsOneGear()
        {
            foreach (var none in new[] { null, new float[0] })
            {
                car.gearRatios = none;
                var d = new Drivetrain(car);
                Assert.IsFalse(d.Shift(1));
                Assert.IsFalse(d.Shift(-1));
                Run(6, () => d.FreeRev(1, Dt));
                Assert.AreEqual(8000, d.Rpm, 1);
                d.FollowSpeed(40, 80, 1, Dt);
                Assert.AreEqual(1, d.Gear);
            }
        }

        [Test]
        public void RemovingGearsWhileInTopGearIsSafe()
        {
            var d = new Drivetrain(car);
            for (int g = 1; g < 4; g++) { d.Shift(1); Run(1, () => d.FreeRev(1, Dt)); }
            car.gearRatios = new[] { 2f, 1f };
            d.FreeRev(1, Dt);
            Assert.AreEqual(2, d.Gear);
            Assert.IsTrue(d.Rpm > 0);
        }
    }
}
