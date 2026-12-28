using System;

namespace RevAudio
{
    /// What one car is doing right now. Written by the game thread, read by the sound thread.
    internal struct CarState
    {
        public float HitsPerSecond, Pitch, EngineLevel;
        public float Rpm, Rev, Throttle, Speed; // Rev: 0 idle to 1 redline. Speed: 0 parked to 1 very fast.
        public float Running;                   // 0 engine off, 1 on
        public float Level, Pan, Muffle, Echo;
        public bool Lifting, Light, Steady;     // Steady: no random differences between hits
    }

    /// Turns one car's state into finished stereo sound. Allocates nothing while rendering.
    internal sealed class CarMixer
    {
        const float SwitchSeconds = 0.25f;

        readonly RevCarSound car;
        readonly int rate;
        readonly EngineVoice engine;
        readonly NoiseLayers noise;
        readonly Surroundings surroundings;
        float detail = -1;

        public readonly float[] Hit;
        public int Rate => rate;

        public CarMixer(RevCarSound car, int outputRate)
        {
            this.car = car;
            rate = outputRate;
            Hit = car.Hit;
            if (Hit.Length > 1) engine = new EngineVoice(Hit, car.HitRate, rate);
            noise = new NoiseLayers(rate);
            surroundings = new Surroundings(rate);
        }

        public void Crack(float level) => noise.Crack(level);

        /// Replaces the first frames * 2 values of the buffer.
        public void Render(float[] stereo, int frames, in CarState wanted)
        {
            Array.Clear(stereo, 0, frames * 2);
            CarState s = Clean(wanted);

            if (s.Level == 0)
            {
                if (surroundings.Silent) return; // costs nothing while paused or out of earshot
                s.Echo = 0; // fades with the car instead of being cut off
            }

            float to = s.Light ? 0 : 1, change = frames / (rate * SwitchSeconds);
            detail = detail < 0 ? to : detail < to ? Math.Min(to, detail + change) : Math.Max(to, detail - change);

            if (engine != null && s.Running > 0)
                engine.Render(stereo, frames, s.HitsPerSecond, s.Pitch, car.gain * s.EngineLevel * s.Running, car.ring,
                    s.Steady ? 0 : car.roughness, car.cylinderLevels,
                    (int)(EngineVoice.LightRepeats + (EngineVoice.MaxRepeats - EngineVoice.LightRepeats) * detail), car.engineLevel);
            noise.Render(stereo, frames, car.noise, s, detail);
            Limit(stereo, frames);
            surroundings.Apply(stereo, frames, s.Level, s.Pan, s.Muffle, s.Echo * detail);
            Limit(stereo, frames);
        }

        // Untouched below 0.7, then rounds off so layers can't clip together.
        internal static void Limit(float[] stereo, int frames)
        {
            for (int i = 0; i < frames * 2; i++)
            {
                float x = Math.Abs(stereo[i]);
                if (x > 0.7f) stereo[i] = Math.Sign(stereo[i]) * (0.7f + 0.3f * (float)Math.Tanh((x - 0.7f) / 0.3f));
            }
        }

        // One bad number would otherwise stay in the filters and echo for good.
        static CarState Clean(CarState s)
        {
            s.HitsPerSecond = Safe(s.HitsPerSecond, 1, 2000);
            s.Pitch = Safe(s.Pitch, 0.05f, 8);
            s.EngineLevel = Safe(s.EngineLevel, 0, 4);
            s.Rpm = Safe(s.Rpm, 0, 30000);
            s.Rev = Safe(s.Rev, 0, 1);
            s.Throttle = Safe(s.Throttle, 0, 1);
            s.Speed = Safe(s.Speed, 0, 1);
            s.Running = Safe(s.Running, 0, 1);
            s.Level = Safe(s.Level, 0, 4);
            s.Pan = Safe(s.Pan, -1, 1);
            s.Muffle = Safe(s.Muffle, 0, 1);
            s.Echo = Safe(s.Echo, 0, 1);
            return s;
        }

        internal static float Safe(float x, float min, float max) => x >= min ? Math.Min(x, max) : min; // NaN gives min
    }
}
