using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using static System.Math;
namespace Nocturne
{
    internal sealed partial class Canvas
    {
        static readonly Lazy<byte[]> footage = new Lazy<byte[]>(delegate
        {
            using (var raw = Assembly.GetExecutingAssembly().GetManifestResourceStream("vision.bin"))
            using (var z = new DeflateStream(raw, CompressionMode.Decompress))
            using (var bytes = new MemoryStream()) { z.CopyTo(bytes); return bytes.ToArray(); }
        });
        public static readonly bool HasClip = Array.IndexOf(Assembly.GetExecutingAssembly().GetManifestResourceNames(), "vision.bin") >= 0;
        static double Luma(byte b) { return b >= 128 ? .98 : b / 63.0; }
        void Vision(Motion m)
        {
            const int w = 498, h = 210;
            var reel = footage.Value;
            int count = reel.Length / (w * h);
            double time = m.Time % 14.0, t = m.Time;
            double frame = time * 30;
            // Play the reveal once, then oscillate smoothly through the moving
            // eyes at the end. A short blackout hides the return to the close-up.
            double end = count - 1, start = Min(55, end - 15), range = end - start;
            if (frame > start) frame = start + range * (.5 - .5 * Cos((frame - start) / range * PI * .78));
            int offset = Min(count - 1, (int)Round(frame)) * w * h;
            double fade = Ease((14 - time) * 5) * Ease(time * 5 + .12);
            double fit = Min(Width * .9 / w, Height * .865 / h) * (1 + .013 * Sin(t * 1.8));
            int moveX = (int)Round((8 * m.X + .88 * Sin(t * 1.8)) * Ease(time * 1.44));
            int moveY = (int)Round((6 * m.Y + .7 * Cos(t * 1.17)) * Ease(time * 1.44));
            double drift = .009 * m.X;
            for (int i = 0; i < Columns; i++)
            {
                double fx = (i - (Columns - 1) * .5) * cw / fit + w * (.5 - drift);
                int x = (int)fx;
                if (x < 1 || x >= w - 1) continue;
                double trail = Pow(Hash(i, 175), 8);
                for (int j = 0; j < Rows; j++)
                {
                    int y = (int)((j - (Rows - 1) * .5) * ch / fit + h * (.5 - .009 * m.Y));
                    double grain = Hash(i, j);
                    if (y < 1 || y >= h - 1)
                    {
                        double a = trail * Ease(1 - Min(Abs(y), Abs(y - h)) / 86.0) * (.24 + .38 * Frac(y * .041 - t * .58)) * fade;
                        if (a > .087) Mark(i, j, Tone(a, grain), RGB(a, a * .21, a * .29));
                        continue;
                    }
                    int p = offset + x + w * y;
                    double l = (Luma(reel[p]) * 4 + Luma(reel[p + 1]) + Luma(reel[p - 1]) + Luma(reel[p + w]) + Luma(reel[p - w])) * .125;
                    int u = Max(0, Min(w - 1, x - moveX)), v = Max(0, Min(h - 1, y - moveY));
                    int q = offset + u + w * v;
                    double red = Sat((reel[q] - 128) / 42.0) * Ease((l - .24) * 2.1);
                    double feather = Ease(Min(x, w - 1 - x) / 64.0) * Ease(y / 17.0) * Ease((h - 1 - y) / 8.0);
                    double a1 = fade * feather;
                    double luminosity = Sat(Pow(Sat((l - .057) * 1.23), .595)) * (.87 + .13 * grain);
                    double b = luminosity * a1;
                    double pulse = .86 + .13 * Sin(3 * t + fx * .035);
                    double cold = b * (1 - red);
                    double k = Max(b * .891, red * pulse * a1);
                    if (k < .033) continue;
                    Mark(i, j, Tone(k, grain), RGB(cold + red * pulse * a1, cold * .963 + .039 * red * a1, cold * 1.09 + .087 * red * a1), (int)(12 * k));
                }
            }
        }
    }
}
