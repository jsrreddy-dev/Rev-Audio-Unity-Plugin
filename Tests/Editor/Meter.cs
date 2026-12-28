using System;

namespace RevAudio.Tests
{
    /// Loudness and tone of a stereo buffer: element 0 is the overall level, then six octave-ish bands, all in dB.
    public static class Meter
    {
        static readonly double[] Edges = { 60, 250, 500, 1000, 2000, 4000, 10000 };

        public static double[] Measure(float[] stereo, int rate)
        {
            var result = new double[Edges.Length];
            result[0] = Level(stereo);
            for (int b = 0; b + 1 < Edges.Length; b++)
            {
                var x = (float[])stereo.Clone();
                Pass(x, Edges[b], rate, true); Pass(x, Edges[b], rate, true);
                Pass(x, Edges[b + 1], rate, false); Pass(x, Edges[b + 1], rate, false);
                result[b + 1] = Level(x);
            }
            return result;
        }

        public static double Level(float[] x)
        {
            double e = 0;
            foreach (var v in x) e += v * v;
            return 10 * Math.Log10(e / x.Length + 1e-12);
        }

        static void Pass(float[] x, double hz, int rate, bool high)
        {
            double w = 2 * Math.PI * hz / rate, c = Math.Cos(w), al = Math.Sin(w) / 1.4142;
            double b0 = (high ? 1 + c : 1 - c) / 2, b1 = high ? -(1 + c) : 1 - c, a0 = 1 + al;
            for (int ch = 0; ch < 2; ch++)
            {
                double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
                for (int i = ch; i < x.Length; i += 2)
                {
                    double y = (b0 * x[i] + b1 * x1 + b0 * x2 + 2 * c * y1 - (1 - al) * y2) / a0;
                    x2 = x1; x1 = x[i]; y2 = y1; y1 = y; x[i] = (float)y;
                }
            }
        }
    }
}
