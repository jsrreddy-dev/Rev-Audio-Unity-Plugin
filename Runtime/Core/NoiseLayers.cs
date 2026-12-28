using System;

namespace RevAudio
{
    /// Exhaust, intake, turbo, gearbox, road, pops and shift cracks. Left and right use separate noise,
    /// which makes them sound wide rather than inside your head.
    internal sealed class NoiseLayers
    {
        readonly int rate;
        readonly float[] exLow = new float[2], exCut = new float[2], inLow = new float[2], inBand = new float[2],
            roadLow = new float[2], windLow = new float[2], bangLow = new float[2], breathLow = new float[2];
        uint random = 12345;
        float load, spool, turboPhase, gearPhase, bangPhase, pop, crack;
        volatile float crackRequest;

        public NoiseLayers(int outputRate) { rate = outputRate; }

        /// One bang now, 0 to 1. Safe to call from any thread.
        public void Crack(float level) => crackRequest = level;

        float White() { random ^= random << 13; random ^= random >> 17; random ^= random << 5; return random / 2147483648f - 1; }
        float Coef(float hz) => 1 - (float)Math.Exp(-2 * Math.PI * hz / rate);

        /// detail: 1 = every layer, 0 = exhaust and bangs only, which costs far less.
        public void Render(float[] stereo, int frames, RevNoiseMix mix, in CarState s, float detail)
        {
            float rev = s.Rev;
            float exLowC = Coef(700 + 1500 * rev), exCutC = Coef(150), bangC = Coef(1800);
            float inF = 2 * (float)Math.Sin(Math.PI * (250 + 900 * rev) / rate);
            float roadC = Coef(180), windC = Coef(500 + 1500 * s.Speed);
            float loadStep = Coef(6), spoolStep = Coef(s.Throttle * rev > spool ? 0.5f : 0.3f);
            float bangDecay = (float)Math.Exp(-1.0 / (rate * 0.022));
            float popChance = s.Lifting && rev > 0.3f ? 14 * rev / rate : 0;
            float gearStep = s.Rpm / 60 * 17 / rate; // 17-tooth gear
            float roadAmp = CarMixer.Safe(mix.roadAndWind, 0, 1) * s.Speed * detail;
            float turboAmp = CarMixer.Safe(mix.turbo, 0, 1) * detail, gearAmp = 0.1f * CarMixer.Safe(mix.gearbox, 0, 1) * rev * s.Running * detail;
            float intakeAmp = 0.5f * CarMixer.Safe(mix.intake, 0, 1) * (0.3f + 0.7f * rev) * s.Running * detail;
            float exhaustAmp = 0.9f * CarMixer.Safe(mix.exhaust, 0, 1) * (0.5f + 0.5f * rev) * s.Running;
            float pops = CarMixer.Safe(mix.pops, 0, 1);
            bool full = detail > 0;

            if (crackRequest > 0) { crack = crackRequest; crackRequest = 0; }

            for (int i = 0; i < frames; i++)
            {
                load += (s.Throttle - load) * loadStep;
                spool += (s.Throttle * rev - spool) * spoolStep;
                if (popChance > 0 && White() * 0.5f + 0.5f < popChance) pop = 0.6f + 0.4f * Math.Abs(White());
                pop *= bangDecay;
                crack *= bangDecay;
                float bang = pops * pop + crack;
                float tones = 0;
                if (bang > 0.0001f)
                {
                    bangPhase = (bangPhase + 85f / rate) % 1;
                    tones = 0.5f * bang * (float)Math.Sin(2 * Math.PI * bangPhase);
                }
                if (full)
                {
                    turboPhase = (turboPhase + (2500 + 6500 * spool) / rate) % 1;
                    gearPhase = (gearPhase + gearStep) % 1;
                    if (turboAmp > 0) tones += 0.12f * turboAmp * spool * (float)Math.Sin(2 * Math.PI * turboPhase);
                    if (gearAmp > 0) tones += gearAmp * (0.4f + 0.6f * load) * (float)(Math.Sin(2 * Math.PI * gearPhase) + 0.5 * Math.Sin(4 * Math.PI * gearPhase));
                }
                float exAmp = exhaustAmp * (0.65f + 0.35f * load), inAmp = intakeAmp * (0.25f + 0.75f * load);

                for (int c = 0; c < 2; c++)
                {
                    float w = White();
                    exLow[c] += (w - exLow[c]) * exLowC;
                    exCut[c] += (exLow[c] - exCut[c]) * exCutC;
                    bangLow[c] += (w - bangLow[c]) * bangC;
                    float o = tones + exAmp * (exLow[c] - exCut[c]) + 1.6f * bang * bangLow[c];
                    if (full)
                    {
                        inLow[c] += inF * inBand[c]; // resonant band that climbs with the revs
                        inBand[c] += inF * (w - inLow[c] - 0.5f * inBand[c]);
                        roadLow[c] += (w - roadLow[c]) * roadC;
                        windLow[c] += (w - windLow[c]) * windC;
                        breathLow[c] += (w - breathLow[c]) * 0.5f;
                        o += inAmp * inBand[c] + roadAmp * (2.2f * roadLow[c] + 0.5f * windLow[c])
                            + 0.06f * turboAmp * spool * (w - breathLow[c]);
                    }
                    stereo[i * 2 + c] += o;
                }
            }
        }
    }
}
