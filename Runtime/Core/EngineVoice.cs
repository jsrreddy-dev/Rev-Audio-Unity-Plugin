using System;

namespace RevAudio
{
    /// Repeats one short engine hit. How often it repeats and how high it sounds are independent, and every
    /// repeat starts at its exact (fractional) sample position, which AudioSource.pitch cannot do.
    internal sealed class EngineVoice
    {
        // shortcut: 64 overlapping repeats, the ring is shortened to fit; raise if long rings are needed at high RPM.
        public const int MaxRepeats = 64;
        public const int LightRepeats = 12;

        readonly float[] hit;
        readonly double hitRate;
        readonly int rate;

        // Playing repeats sit at 0..count-1.
        readonly double[] pos = new double[MaxRepeats];
        readonly double[] step = new double[MaxRepeats];
        readonly double[] age = new double[MaxRepeats];
        readonly float[] level = new float[MaxRepeats];
        int count, cylinder;
        uint random = 1;
        double phase = 1; // 1 = a repeat is due now
        double dcIn, dcOut;
        float hz = -1, pitch, gain;

        public EngineVoice(float[] monoHit, int hitSampleRate, int outputRate)
        {
            hit = monoHit;
            hitRate = (double)hitSampleRate / outputRate;
            rate = outputRate;
        }

        /// Adds to a stereo buffer. Glides from the previous values, so changes never step.
        public void Render(float[] stereo, int frames, float targetHz, float targetPitch, float targetGain, float ring,
            float roughness, float[] cylinders, int maxRepeats, float outputLevel)
        {
            if (hz < 0) { hz = targetHz; pitch = targetPitch; gain = targetGain; }
            float hzStep = (targetHz - hz) / frames, pitchStep = (targetPitch - pitch) / frames, gainStep = (targetGain - gain) / frames;
            double fadeIn = rate * 0.0005; // 0.5 ms, hides clicks from hits that don't start at zero
            double dcKeep = 1 - 125.0 / rate;

            for (int i = 0; i < frames; i++)
            {
                hz += hzStep;
                pitch += pitchStep;
                gain += gainStep;
                double tail = Math.Max(0.002, Math.Min(ring, (maxRepeats - 1) / hz)) * rate;

                if (phase >= 1)
                {
                    phase -= 1;
                    if (count < MaxRepeats) Start();
                }
                phase += hz / rate;

                double sum = 0;
                for (int v = count - 1; v >= 0; v--)
                {
                    if (pos[v] >= hit.Length - 1 || age[v] >= tail) { Stop(v); continue; }
                    int p = (int)pos[v];
                    double s = hit[p] + (hit[p + 1] - hit[p]) * (pos[v] - p);
                    sum += s * level[v] * Math.Min(1, Math.Min(age[v] / fadeIn, (tail - age[v]) / (tail * 0.25)));
                    pos[v] += step[v];
                    age[v] += 1;
                }

                // Remove any constant offset (high-pass near 20 Hz). It adds up across repeats and eats headroom.
                dcOut = sum - dcIn + dcOut * dcKeep;
                dcIn = sum;

                // Overlapping repeats add up, so level them. Uses the full ring even when shortened, so quality modes match in volume.
                double overlap = Math.Max(1, Math.Min(ring * hz, MaxRepeats - 1));
                float o = (float)Math.Tanh(dcOut * gain / Math.Sqrt(overlap)) * outputLevel;
                stereo[i * 2] += o;
                stereo[i * 2 + 1] += o;
            }
            hz = targetHz;
            pitch = targetPitch;
            gain = targetGain;

            void Start()
            {
                double late = phase * rate / hz; // how far past the exact start this sample is
                step[count] = pitch * hitRate;
                age[count] = late;
                pos[count] = late * step[count];
                random ^= random << 13; random ^= random >> 17; random ^= random << 5; // xorshift, -1..1 below
                float cyl = cylinders == null || cylinders.Length == 0 ? 1 : cylinders[cylinder = (cylinder + 1) % cylinders.Length];
                level[count] = CarMixer.Safe(cyl, 0, 4) * (1 + roughness * (random / 2147483648f - 1));
                count++;
            }
        }

        void Stop(int v)
        {
            int last = --count;
            pos[v] = pos[last]; step[v] = step[last]; age[v] = age[last]; level[v] = level[last];
        }
    }
}
