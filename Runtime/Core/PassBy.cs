using System;

namespace RevAudio
{
    /// The rise and fall in pitch as a car passes by.
    internal struct PassBy
    {
        const float SpeedOfSound = 343, Teleport = 200;

        float last, rough, closing;
        bool started;

        /// Returns how much to multiply the pitch by. physicsStep: seconds between physics updates.
        public float Step(float metres, float amount, float dt, float physicsStep)
        {
            if (started && dt > 0)
            {
                float moved = last - metres;
                // Cars often move only on physics steps, so one frame can hold a whole step and the next none.
                // Smoothing the speed twice, before it becomes a pitch, evens that out.
                if (Math.Abs(moved) < Teleport * (dt + physicsStep))
                {
                    rough += (moved / dt - rough) * (1 - (float)Math.Exp(-12 * dt));
                    closing += (rough - closing) * (1 - (float)Math.Exp(-12 * dt));
                }
            }
            if (!started || dt > 0) last = metres;
            started = true;
            return SpeedOfSound / (SpeedOfSound - Math.Max(-Teleport, Math.Min(closing, Teleport)) * amount);
        }
    }
}
