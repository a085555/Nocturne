using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using static System.Math;

namespace Nocturne
{
    internal sealed partial class Canvas
    {
        // An articulated, layered illustration is sampled into the same
        // character cells as the mathematical and 3D scenes.
        sealed class Brushwork : IDisposable
        {
            internal Bitmap Sheet;
            internal Graphics G;
            readonly SolidBrush brush = new SolidBrush(Color.Black);
            readonly Pen pen = new Pen(Color.White);
            internal Brushwork(int width, int height, double sx, double sy)
            {
                Sheet = new Bitmap(width, height, PixelFormat.Format32bppRgb);
                G = Graphics.FromImage(Sheet);
                G.Clear(Color.Black); G.SmoothingMode = SmoothingMode.AntiAlias;
                G.TranslateTransform(width * .5f, height * .5f);
                G.ScaleTransform((float)sx, (float)sy);
            }
            public void Dispose() { brush.Dispose(); pen.Dispose(); G.Dispose(); Sheet.Dispose(); }
            Color Tint(int c, int alpha) { return Color.FromArgb(alpha, c >> 16, (c >> 8) & 255, c & 255); }
            public void Oval(int c, double x, double y, double rx, double ry, int alpha = 255)
            {
                brush.Color = Tint(c, alpha);
                G.FillEllipse(brush, (float)(x - rx), (float)(y - ry), (float)rx * 2, (float)ry * 2);
            }
            public void Glow(int c, double x, double y, double w, double h, int a)
            {
                for (int i = 9; i > 0; i--) Oval(c, x, y, w * i / 9, h * i / 9, a);
            }
            public void Shape(int c, params float[] p)
            {
                var pts = new PointF[p.Length / 2];
                for (int n = 0; n < pts.Length; n++) pts[n] = new PointF(p[n * 2], p[n * 2 + 1]);
                brush.Color = Tint(c, 255); G.FillPolygon(brush, pts);
            }
            public void Line(int c, double width, double x, double y, double x1, double y1, int alpha = 255)
            {
                pen.Color = Tint(c, alpha); pen.Width = (float)width; G.DrawLine(pen, (float)x, (float)y, (float)x1, (float)y1);
            }
            public void Curve(int c, double width, double x, double y, double a, double b, double u, double v, double f, double g, int alpha = 255)
            {
                pen.Color = Tint(c, alpha); pen.Width = (float)width;
                G.DrawBezier(pen, (float)x, (float)y, (float)a, (float)b, (float)u, (float)v, (float)f, (float)g);
            }
        }
        int[] wash;
        void Anime(int scene, Motion m)
        {
            int w = Columns * 2, h = Rows * 2;
            if (wash == null) wash = new int[w * h];
            using (var art = new Brushwork(w, h, 2 / (500 * stepX), 2 / (500 * stepY)))
            {
                switch (scene)
                {
                    case 10: Mask(art, m); break;
                    case 11: Sword(art, m); break;
                    case 12: Moon(art, m); break;
                    case 13: Chakra(art, m); break;
                    case 14: Shrine(art, m); break;
                }
                var data = art.Sheet.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                Marshal.Copy(data.Scan0, wash, 0, wash.Length); art.Sheet.UnlockBits(data);
            }
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                int k = (j * 2) * w + i * 2;
                int p = wash[k] & 0xffffff, q = wash[k + 1] & 0xffffff, r = wash[k + w] & 0xffffff, s = wash[k + w + 1] & 0xffffff;
                if ((p | q | r | s) == 0) continue;
                double red = ((p >> 16) + (q >> 16) + (r >> 16) + (s >> 16)) / 1020.0;
                double green = (((p >> 8) & 255) + ((q >> 8) & 255) + ((r >> 8) & 255) + ((s >> 8) & 255)) / 1020.0;
                double blue = ((p & 255) + (q & 255) + (r & 255) + (s & 255)) / 1020.0;
                double grain = Hash(i, j), spark = .97 + .155 * grain;
                double v = (.72 * Max(red, Max(green, blue)) + .11 * red + .1 * green + .07 * blue);
                if (v < .044) continue;
                // Keep narrow folds and rim lights legible in the deep shadows.
                double b = Pow(v, .71) * (.84 + .22 * grain);
                spark *= 1 + .61 * Square(1 - v);
                Mark(i, j, Tone(b, grain), RGB(spark * red + .05 * b, spark * green + .04 * b, spark * blue + .04 * b), (int)(3 + b * 12));
            }
        }
        void Ash(Brushwork g, Motion m, int col, int count = 214)
        {
            for (int i = 0; i < count; i++)
            {
                double t = m.Time, f = Frac(Hash(i, 71) - t * (.078 + .14 * Hash(i, 64)));
                double x = (Hash(71, i) - .5) * 1770 + 98 * Sin(f * 4 + t * .81 + i) + m.X * 136 * f, y = 1000 * f - 500;
                int a = (int)(235 * Sin(PI * f) * (.5 + .4 * Sin(i + t * 1.91)));
                g.Line(col, 1.7 + Hash(i, 73) * 5, x, y, x + 10 * Cos(4 * f + i), y - 12 * Hash(i, 65), a);
            }
        }
        void Mask(Brushwork g, Motion m)
        {
            double t = m.Time, breathe = Sin(t * 1.84);
            g.Glow(0x8c001a, 0, -10, 505, 486, 24);
            Ash(g, m, 0xff163c, 397);
            var save = g.G.Save();
            g.G.TranslateTransform((float)(72 * m.X), (float)(52 * m.Y + 11 * breathe));
            g.G.RotateTransform((float)(-6 * m.X + 2 * Sin(t * .86)));
            g.G.ScaleTransform((float)(1 - .084 * m.X * m.X), 1);
            for (int n = 0; n < 2; n++)
            {
                int side = n == 0 ? 1 : -1;
                var part = g.G.Save(); g.G.ScaleTransform(side, 1);
                float drift = (float)(7 * Sin(t * 1.73 + side) + m.Activity * 26);
                g.G.TranslateTransform(drift / 2, side * drift / 3);
                int bone = n == 0 ? 0xcab9ad : 0xe7ddd0;
                g.Shape(0x852335, 12, -198, 211, -222, 265, -142, 254, -27, 293, -47, 227, 108, 199, 118, 141, 261, 35, 360, -4, 364);
                g.Shape(bone, 0, -271, 102, -253, 183, -217, 225, -163, 238, -47, 215, 15, 244, 19, 179, 102, 157, 215, 73, 311, 0, 351);
                g.Shape(0x715760, 188, -154, 235, -106, 226, -17, 189, 20, 141, 3);
                g.Shape(0x9b7c78, 70, 153, 174, 60, 201, 48, 152, 198, 33, 320);
                g.Shape(0x280b1e, 103, -164, 216, -289, 326, -439, 295, -278, 249, -163, 195, -106);
                g.Shape(n == 0 ? 0xb3414a : 0xeb5848, 140, -180, 233, -264, 326, -439, 277, -267, 227, -184, 202, -123);
                g.Shape(0xffc4a0, 193, -178, 271, -292, 316, -410, 279, -255, 237, -182);
                g.Shape(0x390e1b, 203, -172, 260, -225, 210, -161);
                g.Shape(0x390e1b, 234, -228, 280, -275, 238, -216);
                g.Shape(0x852133, 15, -244, 121, -214, 166, -168, 109, -188, 153, -130, 56, -182);
                g.Shape(0x170a14, 8, -213, 83, -145, 133, -137, 101, -98, 54, -123);
                g.Shape(0x110612, 21, -57, 194, -126, 215, -93, 189, -17, 85, 32, 41, 22);
                g.Shape(0x301423, 49, 47, 161, 8, 202, -22, 157, 48, 66, 90);
                g.Shape(0x0b060e, 68, 95, 185, 44, 142, 146, 128, 102);
                g.Shape(0x5a1624, 25, 2, 58, 106, 23, 92, 0, 117);
                g.Shape(0x130911, 0, 130, 114, 156, 168, 122, 145, 212, 0, 314);
                for (int i = 0; i < 5; i++)
                {
                    float x = i * 30, y = 138 + 18 * (float)Sin(i * .85);
                    g.Shape(0xf9ecd8, x, y, x + 24, y, x + 9, y + 58 + (i == 3 ? 25 : 0));
                    y = 301 - i * 17;
                    g.Shape(0xb19d99, x, y, x + 22, y - 14, x + 15, y - 62);
                }
                float dx = (float)(side * m.X * 24), dy = (float)(m.Y * 16);
                g.Glow(0xff0027, 110, -43, 126, 65, 36);
                g.Shape(0xff1631, 44, -35, 187, -97, 150, -42, 92, -7);
                g.Oval(0xff9039, 110 + dx, -45 + dy, 18, 31); g.Oval(0xfff7d4, 110 + dx, -45 + dy, 9, 22);
                g.Line(0xff3827, 5, 74, -25, 356 + 64 * breathe, -130, 160);
                g.Line(0x291525, 7, 38, -244, 85, -208);
                g.Line(0x291525, 6, 85, -208, 67, -198);
                g.Line(0x291525, 6, 67, -198, 132, -146);
                for (int i = 0; i < 7; i++)
                {
                    float x = (float)(259 + Hash(n, i) * 107 + 21 * Sin(t + i) + drift);
                    float y = (float)(i * 62 - 197 + 22 * Cos(1.25 * t + i * .73));
                    g.Shape(i % 3 == 0 ? 0xf63649 : 0x916463, x, y, x + 14, y - 43, x + 26, y - 14);
                }
                g.G.Restore(part);
            }
            g.G.Restore(save);
        }

        void Sword(Brushwork g, Motion m)
        {
            double t = m.Time;
            g.Glow(0x008dc1, 5, -70, 637, 493, 32);
            Ash(g, m, 0x18deff, 360);
            for (int i = 0; i < 29; i++)
            {
                double f = Frac(t * .239 + i * .035);
                double x = (Hash(i, 9) - .5) * 1050;
                g.Curve(0x16ceff, 2 + Hash(i, 12) * 14, x, 470, x - 250, 141, x + 220 * Sin(i + t), -169, x + 96 * m.X, -470, (int)(76 * Sin(PI * f)));
            }
            var save = g.G.Save();
            g.G.TranslateTransform((float)(m.X * 96), (float)(m.Y * 32 + 5 * Sin(2 * t)));
            // Split robe, folded sleeves and a wind-blown shoulder mantle.
            float wind = (float)(41 * Sin(t * 2.41));
            g.Shape(0x030919, -96, 87, 71, 37, 224, 438, 51, 437, -16, 236, -107, 439, -249, 387);
            g.Shape(0x266987, -20, 112, -165, 402, -84, 239);
            g.Shape(0x0e405a, 44, 164, 103, 374, 78, 239, 158, 417);
            g.Shape(0x072039, -38, -221, 54, -227, 118, -142, 163, 17, 89, 91, -119, 125, -212, 2, -141, -156);
            g.Shape(0xb4feff, -11, -197, 50, -216, 72, -174, -47, 29, -77, 11);
            g.Shape(0x36c9e8, -154, -85, -82, -186, -6, -123, -91, 35, -135, 20);
            g.Shape(0x020c1b, 2, -113, 78, -167, 163, 34, 113, 98, 24, 3, -86, 75);
            g.Shape(0x11accb, -121, 55, 105, 16, 104, 47, -110, 94);
            g.Shape(0x081421, -129, -115, -12, -157, -174, 82, -273, 185, -500, 224 + wind, -340, 149 + wind, -543, 163 - wind, -273, 80, -170, -16);
            g.Shape(0x84ebff, -38, -206, -159, -167, -329, -90 + wind, -524, -107 - wind, -659, -41, -530, -61, -356, -37 + wind, -198, -70, -384, 44 + wind, -192, -32, -109, -39);
            g.Shape(0x158bac, -87, -169, -325, -57 + wind, -212, -81, -185, -40);
            g.Shape(0xc2faff, -51, -280, 48, -288, 63, -241, 91, -207, 66, -205, 56, -163, 9, -171, -38, -204);
            g.Shape(0x05101e, -117, -273, -66, -267, -143, -320, -58, -301, -76, -369, -13, -325, 2, -396, 34, -326, 111, -363, 73, -303, 128, -294, 65, -271, 37, -214, 12, -244, -10, -182, -55, -198, -94, -242);
            g.Shape(0x2c87ae, -84, -299, -12, -318, -47, -272, 28, -312, -26, -231);
            g.Line(0x04152a, 9, 44, -230, 68, -236);
            g.Shape(0x0a4a6c, 22, -118, 110, -166, 207, -7, 172, 59, 92, 31);
            g.Shape(0x031020, 69, -92, 142, -38, 182, 47, 122, 101, 74, 13);
            g.Oval(0xa9eeed, 175, 40, 34, 29);
            g.G.TranslateTransform(179, 42); g.G.RotateTransform((float)(-26 + 24 * m.Y + 7 * Sin(.93 * t)));
            g.Line(0x523155, 22, -141, 0, 82, 0); g.Line(0xf6cd8c, 14, 58, -46, 58, 39);
            g.Curve(0x36e6ff, 34, 75, 0, 240, 3, 358, -4, 534, -69, 95);
            g.Curve(0x89fcff, 18, 75, 0, 240, 3, 358, -4, 526, -66);
            g.Curve(0xffffff, 8, 75, 3, 240, 7, 358, 0, 536, -69);
            for (int k = 0; k < 28; k++)
            {
                double p = Frac(t * .63 + k * .0357);
                g.Oval(0xffffff, 79 + 438 * p, -60 * p * p + 18 * Sin(16 * p - 5 * t), 3, 6);
            }
            g.G.Restore(save);
            for (int k = 0; k < 3; k++)
            {
                double y = 89 * Cos(t * 1.86 + k * .55);
                g.Curve(0x36deff, 13 - k * 4, -673, 278 + y, -151, 64 - y, 511, 322 + y, 651, -217 + y, (int)(153 + 66 * Sin(k + t)));
            }
        }
    }
}
