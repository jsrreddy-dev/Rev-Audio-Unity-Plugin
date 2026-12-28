using System;

namespace RevAudio
{
    /// Works out RPM and gears. Three ways to drive it: the game's own RPM, the car's speed, or just the throttle.
    internal sealed class Drivetrain
    {
        const float MinSecondsBetweenShifts = 0.25f;

        readonly RevCarSound car;
        int gear, shifted;
        float rpm, shiftLeft, shiftRpm, trend, sinceShift = 1;
        bool up;

        public Drivetrain(RevCarSound car) { this.car = car; rpm = car.idleRpm; }

        public float Rpm => rpm;
        public int Gear => Math.Min(gear, GearCount - 1) + 1;
        public int GearCount => car.gearRatios == null || car.gearRatios.Length == 0 ? 1 : car.gearRatios.Length;
        public bool Shifting => shiftLeft > 0;
        public bool Cutting => shiftLeft > 0 && up;
        public bool Blipping => shiftLeft > 0 && !up;
        public bool Falling { get; private set; }
        public float MaxRpm => MaxRpmIn(Gear - 1);

        /// +1 or -1 once after each gear change, otherwise 0.
        public int TakeShift() { int s = shifted; shifted = 0; return s; }

        float Ratio(int g) => car.gearRatios == null || car.gearRatios.Length == 0 ? 1 : CarMixer.Safe(car.gearRatios[g], 0.01f, 100);

        float MaxRpmIn(int g) => car.limitRpmPerGear && GearCount > 1
            ? Math.Max(car.idleRpm, car.redline * (car.firstGearLimit + (1 - car.firstGearLimit) * g / (GearCount - 1)))
            : car.redline;

        /// step: +1 up, -1 down. False when a change is under way. Also when there is no such gear or it would over-rev, unless the game owns the RPM.
        public bool Shift(int step, bool gameOwnsRpm = false)
        {
            if (shiftLeft > 0) return false;
            int from = Gear - 1, to = from + step;
            if (gameOwnsRpm) to = Math.Max(0, Math.Min(to, GearCount - 1)); // the game may have more gears than the car sound
            else if (to < 0 || to >= GearCount) return false;
            float target = rpm * Ratio(to) / Ratio(from);
            if (!gameOwnsRpm && target > car.redline) return false;
            gear = to;
            up = step > 0;
            shifted = step;
            shiftRpm = Math.Max(target, car.idleRpm);
            shiftLeft = car.shiftTime;
            sinceShift = 0;
            return true;
        }

        /// The game knows the RPM. Bad numbers are ignored.
        public void FollowRpm(float gameRpm, float dt)
        {
            float before = rpm;
            if (!float.IsNaN(gameRpm)) rpm = Math.Max(0, Math.Min(gameRpm, car.redline * 1.1f));
            shiftLeft -= dt;
            Watch(before, dt);
        }

        /// Only the throttle is known: the engine revs by itself.
        public void FreeRev(float throttle, float dt)
        {
            float before = rpm;
            if (!Slide(dt))
            {
                throttle = CarMixer.Safe(throttle, 0, 1);
                float target = car.idleRpm + (MaxRpm - car.idleRpm) * throttle;
                float speed = car.revSpeed * (target > rpm ? Ratio(Gear - 1) / Ratio(0) : 1); // higher gears pull more slowly
                rpm = Towards(rpm, target, speed * dt);
            }
            Watch(before, dt);
        }

        /// Only the speed is known: RPM follows the gears, which change by themselves.
        public void FollowSpeed(float speed, float topSpeed, float throttle, float dt)
        {
            float before = rpm;
            sinceShift += dt;
            if (float.IsNaN(speed)) speed = 0;
            throttle = CarMixer.Safe(throttle, 0, 1);
            float share = Math.Min(Math.Abs(speed) / Math.Max(topSpeed, 1), 1.05f), top = Ratio(GearCount - 1);
            int g = Gear - 1;

            if (shiftLeft <= 0 && sinceShift >= MinSecondsBetweenShifts)
            {
                // The gap between the two limits stops it hunting back and forth.
                if (g + 1 < GearCount && RpmIn(g) > 0.97f * MaxRpmIn(g)) Shift(1);
                else if (g > 0 && RpmIn(g - 1) < 0.8f * MaxRpmIn(g - 1)) Shift(-1);
                g = Gear - 1;
            }
            shiftRpm = Wanted(g);
            if (!Slide(dt)) rpm = Towards(rpm, Wanted(g), car.revSpeed * 4 * dt); // hides jerky speed values
            Watch(before, dt);

            float RpmIn(int i) => car.redline * share * Ratio(i) / top;
            // The clutch slips when pulling away, so the engine revs before the car moves.
            float Wanted(int i) => Math.Min(car.redline, Math.Max(RpmIn(i), car.idleRpm + (i == 0 ? 0.25f * throttle * (car.redline - car.idleRpm) : 0)));
        }

        // Falling needs a steady drop, or tiny wobbles in the game's numbers would set off pops all the time.
        void Watch(float before, float dt)
        {
            if (dt <= 0) return;
            trend = shiftLeft > 0 ? 0 : trend + ((rpm - before) / dt - trend) * Math.Min(1, dt * 8);
            Falling = trend < -0.03f * car.redline;
        }

        bool Slide(float dt)
        {
            if (shiftLeft <= 0) return false;
            if (dt > 0) rpm += (shiftRpm - rpm) * Math.Min(1, dt / shiftLeft);
            shiftLeft -= dt;
            return true;
        }

        static float Towards(float from, float to, float step) => Math.Abs(to - from) <= step ? to : from + Math.Sign(to - from) * step;
    }
}
