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
        static double Red(byte b) { return b <= 128 ? 0 : Sat((b - 128) / 42.0); }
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
            double moveX = (8 * m.X + .88 * Sin(t * 1.8)) * Ease(time * 1.44);
            double moveY = (6 * m.Y + .7 * Cos(t * 1.17)) * Ease(time * 1.44);
            double drift = .009 * m.X;
            for (int i = 0; i < Columns; i++)
            {
                double fx = (i - (Columns - 1) * .5) * cw / fit + w * (.5 - drift) - .5;
                int x = (int)fx;
                if (x < 1 || x >= w - 1) continue;
                double ax = fx - x;
                double px = Max(0, Min(w - 2, fx - moveX));
                int u = (int)px;
                double bx = px - u;
                double trail = Pow(Hash(i, 175), 8);
                for (int j = 0; j < Rows; j++)
                {
                    double fy = (j - (Rows - 1) * .5) * ch / fit + h * (.5 - .009 * m.Y) - .5;
                    int y = (int)fy;
                    double grain = Hash(i, j);
                    if (y < 1 || y >= h - 1)
                    {
                        double a = trail * Ease(1 - Min(Abs(y), Abs(y - h)) / 86.0) * (.24 + .38 * Frac(y * .041 - t * .58)) * fade;
                        if (a > .087) Mark(i, j, Tone(a, grain), RGB(a, a * .21, a * .29));
                        continue;
                    }
                    int p = offset + x + w * y;
                    // Sample each layer at its own subpixel position, so the pupils
                    // and contours move continuously across the finer grid.
                    double ay = fy - y;
                    double l = (Luma(reel[p]) * (1 - ax) + Luma(reel[p + 1]) * ax) * (1 - ay)
                        + (Luma(reel[p + w]) * (1 - ax) + Luma(reel[p + w + 1]) * ax) * ay;
                    double py = Max(0, Min(h - 2, fy - moveY));
                    int v = (int)py;
                    double by = py - v;
                    int q = offset + u + w * v;
                    double red = ((Red(reel[q]) * (1 - bx) + Red(reel[q + 1]) * bx) * (1 - by)
                        + (Red(reel[q + w]) * (1 - bx) + Red(reel[q + w + 1]) * bx) * by) * Ease((l - .24) * 2.1);
                    double feather = Ease(Min(x, w - 1 - x) / 64.0) * Ease(y / 17.0) * Ease((h - 1 - y) / 8.0);
                    double a1 = fade * feather;
                    double luminosity = Pow(Sat((l - .057) * 1.23), .52) * (.87 + .13 * grain);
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
