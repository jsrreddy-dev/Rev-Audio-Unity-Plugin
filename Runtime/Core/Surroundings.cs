using System;

namespace RevAudio
{
    /// Where the car is heard from: left/right, loudness, muffling and echo.
    /// Written here because Unity's own audio effects don't exist in web builds.
    internal sealed class Surroundings
    {
        const float DecaySeconds = 1.3f;
        static readonly float[] LineMs = { 29.7f, 37.1f, 41.1f, 47.9f };

        readonly int rate;
        readonly float[][] lines = new float[4][];
        readonly int[] at = new int[4];
        readonly float[] keep = new float[4], dull = new float[4];
        readonly float[] diffuseA, diffuseB;
        int atA, atB;
        float echoTone;
        readonly float[] low = new float[2], band = new float[2];
        float left, right, wet, dry = 1;
        bool echoing;

        public bool Silent => left == 0 && right == 0 && wet == 0;

        public Surroundings(int outputRate)
        {
            rate = outputRate;
            for (int i = 0; i < 4; i++)
            {
                lines[i] = new float[(int)(LineMs[i] * rate / 1000)];
                keep[i] = (float)Math.Pow(10, -3 * LineMs[i] / 1000 / DecaySeconds);
            }
            diffuseA = new float[(int)(0.0053f * rate)];
            diffuseB = new float[(int)(0.0121f * rate)];
        }

        /// level: loudness. pan: -1 left to 1 right. muffle, echo: 0 to 1.
        public void Apply(float[] stereo, int frames, float level, float pan, float muffle, float echo)
        {
            double angle = (pan * 0.8 + 1) * Math.PI / 4; // never fully silent in the far ear
            float toLeft = level * (float)(Math.Cos(angle) * 1.41421356), toRight = level * (float)(Math.Sin(angle) * 1.41421356);
            float toWet = echo, toDry = (float)Math.Pow(10, -0.35 * echo);
            float leftStep = (toLeft - left) / frames, rightStep = (toRight - right) / frames;
            float wetStep = (toWet - wet) / frames, dryStep = (toDry - dry) / frames;

            double cutoff = Math.Min(20000 * Math.Pow(0.08, muffle), rate * 0.45);
            bool filter = muffle > 0.01f;
            float g = (float)Math.Tan(Math.PI * cutoff / rate), a1 = 1 / (1 + g * (g + 1)), a2 = g * a1, a3 = g * a2;

            bool useEcho = wet > 0 || toWet > 0;
            if (!useEcho && echoing) ClearEcho();
            echoing = useEcho;
            float toneC = 1 - (float)Math.Exp(-2 * Math.PI * 2600 / rate), dullC = 1 - (float)Math.Exp(-2 * Math.PI * 5500 / rate);

            for (int i = 0; i < frames; i++)
            {
                left += leftStep; right += rightStep; wet += wetStep; dry += dryStep;
                float l = stereo[i * 2] * left, r = stereo[i * 2 + 1] * right;
                if (filter) { l = LowPass(0, l); r = LowPass(1, r); }
                if (useEcho)
                {
                    float input = (l + r) * 0.5f;
                    echoTone += (input - echoTone) * toneC;
                    input = Diffuse(diffuseB, ref atB, Diffuse(diffuseA, ref atA, echoTone));
                    float y0 = Read(0), y1 = Read(1), y2 = Read(2), y3 = Read(3);
                    float half = (y0 + y1 + y2 + y3) * 0.5f;
                    Write(0, input + y0 - half); Write(1, input + y1 - half); Write(2, input + y2 - half); Write(3, input + y3 - half);
                    l = l * dry + (y0 - y2) * wet * EchoLevel;
                    r = r * dry + (y1 - y3) * wet * EchoLevel;
                }
                stereo[i * 2] = l;
                stereo[i * 2 + 1] = r;
            }
            left = toLeft; right = toRight; wet = toWet; dry = toDry;

            float LowPass(int c, float x)
            {
                float v3 = x - low[c], v1 = a1 * band[c] + a2 * v3, v2 = low[c] + a2 * band[c] + a3 * v3;
                band[c] = 2 * v1 - band[c];
                low[c] = 2 * v2 - low[c];
                return v2;
            }
            float Read(int k) { float x = lines[k][at[k]]; dull[k] += (x - dull[k]) * dullC; return dull[k] * keep[k]; }
            void Write(int k, float x) { lines[k][at[k]] = x; if (++at[k] == lines[k].Length) at[k] = 0; }
        }

        // Matched by measurement to the echo in the approved listening test.
        const float EchoLevel = 0.5f;

        static float Diffuse(float[] buffer, ref int at, float x)
        {
            float old = buffer[at], y = old - 0.6f * x;
            buffer[at] = x + 0.6f * y;
            if (++at == buffer.Length) at = 0;
            return y;
        }

        void ClearEcho()
        {
            foreach (var line in lines) Array.Clear(line, 0, line.Length);
            Array.Clear(diffuseA, 0, diffuseA.Length);
            Array.Clear(diffuseB, 0, diffuseB.Length);
            Array.Clear(dull, 0, 4);
            echoTone = 0;
        }
    }
}
