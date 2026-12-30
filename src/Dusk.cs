using static System.Math;
namespace Nocturne
{
    internal sealed partial class Canvas
    {
        void Moon(Brushwork g, Motion m)
        {
            double t = m.Time;
            double mx = 81 * m.X, my = -84 + m.Y * 58;
            g.Glow(0xab0f20, mx, my, 729, 571, 41);
            g.Oval(0xff2633, mx, my, 312, 312);
            g.Oval(0xff4b40, mx - 17, my - 18, 283, 283);
            for (int i = 0; i < 102; i++)
            {
                double a = i * .7437, r = 287 * Hash(i, 29);
                g.Oval(i % 2 == 0 ? 0x981234 : 0xff974d, mx + Cos(a) * r, my + Sin(a) * r, 33 * Hash(i, 39), 17 * Hash(9, i), 76);
            }
            for (int k = 0; k < 19; k++)
            {
                double x = (Frac(t * .026 + Hash(k, 14)) - .5) * 1640;
                double y = (Hash(k, 58) - .5) * 630;
                g.Oval(0x610e24, x, y, 239 * Hash(k, 3), 5 + 8 * Hash(k, 5), 122);
            }
            for (int k = 0; k < 9; k++)
            {
                float x = (float)(-668 + 167 * k + 32 * m.X), y = (float)(248 - 201 * Hash(39, k));
                if (k == 4) continue;
                g.Line(0x781128, 6, x, y - 81, x, y + 105);
                for (int n = 0; n < 4; n++)
                {
                    int size = 68 + n * 19;
                    float v = y + 58 * n;
                    g.Shape(0x180814, x, v - 36, x + size * .7f, v, x + size, v - 14, x + size * .58f, v + 21, x + size * .58f, v + 69, x - size * .58f, v + 69, x - size * .58f, v + 21, x - size, v - 14, x - size * .7f, v);
                    g.Line(0x901324, 5, x - size, v - 12, x, v - 31);
                    g.Line(0xb2253c, 4, x, v - 31, x + size * .72, v - 3);
                    g.Line(0x701631, 4, x + size * .72, v - 3, x + size, v - 14);
                    for (int j = -2; j < 3; j++) g.Line(0xd71d33, 6, x + j * 11, v + 24, x + j * 11, v + 37, 151);
                }
            }
            // Crouching figure. The head and scarf share the neck pivot.
            var state = g.G.Save();
            g.G.TranslateTransform((float)(-39 * m.X), (float)(.41 * my));
            g.Shape(0x080712, -495, 440, 0, 256, 495, 440, 409, 459, 0, 375, -409, 459);
            for (int side = -1; side <= 1; side += 2)
            {
                g.Line(0xc93642, 6, 0, 256, side * 495, 440);
                g.Line(0x74223a, 5, 0, 319, side * 418, 462);
            }
            for (int k = -9; k <= 9; k++)
            {
                float y = 256 + 17 * Abs(k);
                g.Line(0x952132, 5, k * 41, y, k * 44, y + 63);
                g.Line(0x2f0b1d, 11, k * 41 + 9, y, k * 44 + 9, y + 62);
            }
            g.Shape(0x050611, -156, 279, -114, 129, -45, 74, 69, 118, 167, 92, 221, 118, 128, 236, 173, 267, 77, 247, 108, 152, 12, 186, -58, 162, -122, 221, -119, 258);
            g.Shape(0x230b1e, -125, 183, -48, 87, 62, 130, -64, 131);
            g.Shape(0x090511, -123, 72, -53, -106, 42, -141, 119, -74, 152, 115, 59, 148, -31, 105, -111, 242, -130, 189);
            g.Shape(0x370e21, -85, 68, -37, -56, 24, -91, -33, 35, -26, 108);
            g.Shape(0x080612, 67, -113, 147, -47, 155, 24, 103, 89, 51, 56);
            g.Line(0xcf3049, 6, 93, -86, 142, -34);
            g.Curve(0x8c1832, 5, 142, -34, 154, -15, 163, 33, 110, 78);
            g.Curve(0x9e2239, 6, -68, -65, -102, 21, -83, 52, -147, 161);
            for (int band = 0; band < 5; band++)
                g.Line(0xb22d3a, 4, -105 - band * 4, 113 + band * 10, -76 - band * 6, 126 + band * 10);
            g.Line(0x090814, 17, -86, 115, 237, -206);
            g.Line(0xffaf82, 4, 126, -113, 234, -211);
            g.Line(0x19051b, 12, 88, -132, 158, -67);
            g.G.TranslateTransform(24, -126); g.G.RotateTransform((float)(12 * m.Y + 4 * Sin(t * 1.4)));
            g.Shape(0x0c0510, -72, -65, -34, -117, 38, -118, 65, -78, 64, -39, 88, -21, 69, -13, 53, 27, -21, 27, -79, -17);
            g.Shape(0x330d1b, -86, -58, -43, -104, 38, -101, 69, -64, 19, -67);
            g.Shape(0xffb9a0, 16, -42, 65, -52, 47, -31);
            g.Oval(0xff3e29, 43, -43, 6, 7);
            g.Curve(0xb82b42, 5, -70, -65, -32, -71, 34, -68, 71, -58);
            g.Line(0x990920, 9, -69, -17, 37, 6);
            g.Line(0x5f1320, 10, -70, -5, 30, 21);
            for (int k = 0; k < 2; k++)
            {
                double wind = Sin(t * 3.04 + k);
                g.Curve(0x450e28, 37 - k * 15, -24, -14, -157, 69, -226, -169 + 84 * wind, -420 - 77 * wind, -69 + 91 * Cos(t * 2.5 + k));
                g.Curve(0xff1a33, 11 - k * 5, -28, -20, -157, 61, -226, -177 + 84 * wind, -420 - 77 * wind, -77 + 91 * Cos(t * 2.5 + k));
            }
            g.G.Restore(state);
            for (int i = 0; i < 19; i++)
            {
                double f = Frac(Hash(i, 19) + .067 * t);
                double x = 970 * (f - .5), y = -281 + 119 * Sin(i + 3 * f) + 34 * Cos(i + 1.73 * t), wing = 25 * Sin(7 * t + 3 * i);
                g.Curve(0x100718, 8, x - 36, y - wing, x - 11, y - 9, x - 6, y + 3, x, y + 7);
                g.Curve(0x100718, 8, x + 30, y - wing, x + 11, y - 9, x + 6, y + 3, x, y + 7);
            }
            Ash(g, m, 0xff3b26, 96);
        }
        void Chakra(Brushwork g, Motion m)
        {
            double t = m.Time;
            Ash(g, m, 0x1ca9ff, 340);
            var state = g.G.Save();
            g.G.TranslateTransform((float)(m.X * 133), (float)(m.Y * 49));
            // Foreshortened hand, knuckles and a layered forearm wrap.
            g.Shape(0x143153, -544, 512, -261, 301, -248, 235, -207, 172, -187, 136, -146, 143, -116, 184, -58, 201, 104, 139, 176, 81, 199, 91, 197, 123, 218, 106, 238, 119, 209, 176, 162, 218, 130, 267, 21, 329, -113, 363, -298, 507);
            g.Shape(0x4e9fc7, -242, 265, -200, 165, -137, 171, -106, 208, -24, 214, 98, 173, 183, 103, 146, 165, 72, 212, 187, 164, 132, 222, 40, 279, -95, 301, -146, 336);
            g.Shape(0x091731, -555, 515, -261, 285, -100, 362, -127, 507);
            g.Shape(0x397699, -278, 288, -253, 266, -163, 315, -96, 329, -118, 377, -207, 343);
            g.Line(0x8cddff, 9, -261, 290, -117, 355);
            g.Line(0x28628f, 16, -351, 363, -145, 446);
            g.Shape(0x285985, -111, 235, -67, 199, 18, 206, 65, 146, 93, 78, 124, 83, 120, 146, 77, 219, -29, 267);
            g.Shape(0x71cfff, -171, 204, -80, 177, 0, 196, 47, 171, 99, 79, 110, 105, 71, 191, 6, 232);
            g.Shape(0x80e9ff, -227, 191, -209, 115, -235, 58, -221, 38, -186, 55, -135, 119, -85, 163, -4, 190, -147, 213);
            g.Shape(0x173657, -212, 58, -165, 139, -188, 195, -121, 197, -131, 134);
            g.Line(0xd6feff, 10, -214, 45, -143, 125);
            g.Line(0x7bd4ee, 10, 179, 90, 110, 150);
            double bob = 14 * Sin(2.32 * t);
            g.G.TranslateTransform((float)(56 * m.X), (float)(-99 + bob));
            g.Glow(0x00caff, 0, 0, 406, 368, 35);
            double r = 191 + 7 * Sin(3.7 * t) + 21 * m.Activity;
            g.Oval(0x54efff, 0, 0, r + 6, r + 6); g.Oval(0x095dae, 0, 0, r, r);
            g.Glow(0x48caff, -28, -41, 173, 173, 33);
            for (int i = 0; i < 30; i++)
            {
                var orbit = g.G.Save();
                g.G.RotateTransform((float)(142 * i + t * (i % 2 == 0 ? 62 : -71)));
                float u = (float)((i % 4 == 1 ? 1.23 : .97) * r);
                float v = (float)(u * (.15 + .38 * Sin(i + t * 1.2) + .16 * m.Y));
                int col = i % 3 == 1 ? 0xf3ffff : 0x56faff;
                g.Curve(col, 4 + i % 6, -u, 0, -u, -v * 1.47, u, -v * 1.47, u, 0, 140);
                double a = 1.9 * t + i * 1.62;
                g.Oval(0xffffff, Cos(a) * u, Sin(a) * v, 7, 7);
                g.G.Restore(orbit);
            }
            for (int k = 0; k < 47; k++)
            {
                double a = t * 1.19 + 6.28 * Hash(5, k);
                double d = r + 43 + Frac(t * .36 + Hash(1, k)) * 218;
                g.Line(0x10c7ff, 4, Cos(a) * d, Sin(a) * d, Cos(a + .064) * (d + 54), Sin(a + .064) * (d + 54), 132);
            }
            g.Glow(0xffffff, 0, 0, 71, 71, 92);
            g.G.Restore(state);
        }
        void Shrine(Brushwork g, Motion m)
        {
            double t = m.Time;
            double x = -139 + 48 * m.X, y = -131 + 48 * m.Y;
            g.Glow(0xe14b75, x, y, 733, 453, 41);
            g.Oval(0xff8b8f, x, y, 188, 188); g.Oval(0xffceae, x, y, 167, 167);
            for (int i = -110; i < 110; i++)
            {
                double u = i * 9;
                double a = 97 - 233 * Bell((u - 194 + 51 * m.X) / 168) - 65 * Noise(i * .062, 8);
                double b = 125 - 138 * Noise(i * .053, 4);
                g.Line(0x70315a, 13, u, a, u, 161);
                g.Line(0xd06080, 12, u, a, u, a + 47 * Hash(2, i));
                g.Line(0x361333, 13, u, b, u, 161);
            }
            var state = g.G.Save(); g.G.TranslateTransform((float)(-54 * m.X), 0);
            g.Shape(0x180925, -324, -187, -207, -158, 214, -158, 324, -187, 288, -123, 167, -106, -169, -106, -295, -123);
            g.Curve(0xff5775, 11, -334, -198, -163, -148, 169, -148, 334, -198);
            g.Line(0x160720, 31, -278, -43, 278, -43);
            g.Line(0xff5267, 7, -256, -57, 256, -57);
            g.Line(0x1e0b26, 45, 0, -147, 0, -43);
            for (int side = -1; side <= 1; side += 2)
            {
                g.Line(0x260822, 47, side * 172, -117, side * 202, 190);
                g.Line(0xfb3e57, 12, side * 157, -107, side * 187, 163);
                g.Line(0x0f0820, 56, side * 198, 135, side * 202, 198);
            }
            g.Curve(0xb34d67, 7, -172, -31, -72, 61, 70, 61, 172, -31);
            for (int i = -3; i <= 3; i++)
            {
                double u = i * 41, v = 34 - u * u * .002;
                g.Line(0xffaaa4, 8, u, v, u + 9 * Sin(t * 3 + i * .2), v + 28);
            }
            for (int k = 0; k < 63; k++)
            {
                double f = k / 63.0, h = 188 + k * 5, ripple = Sin(f * 39 - 2 * t);
                double a = 165 * (1 - f) * Sin(1.8 + f * 2.7);
                int c = 0xac3e75;
                g.Line(c, 4, -690 + 29 * ripple, h, 650 - 27 * ripple, h, (int)(114 * (1 - f)));
                g.Line(0xff919d, 5, -151 - a + 46 * ripple, h, -97 + a + 29 * ripple, h, (int)(241 * (1 - f)));
                for (int s = -1; s <= 1; s += 2) g.Line(0x140922, 6, s * 186 + 21 * ripple, h, s * 224 + 16 * ripple, h);
            }
            g.G.Restore(state);
            for (int s = -1; s <= 1; s += 2)
            {
                g.Curve(0x46102d, 24, s * 904, -129, s * 580, -141, s * 467, -394, s * 176, -336);
                for (int i = 0; i < 129; i++)
                {
                    double u = Hash(s, i), v = Hash(11, i);
                    double px = s * (241 + 653 * u + 15 * Sin(1.31 * t + i) + 70 * m.X);
                    double py = -393 + 137 * u + 86 * Cos(u * 5.61) + 143 * (v - .5);
                    g.Oval(i % 3 == 0 ? 0xf980ae : 0x9e285c, px, py, 11 + 23 * Hash(i, 3), 18, 174);
                }
            }
            for (int i = 0; i < 230; i++)
            {
                double f = Frac(Hash(i, 48) + t * (.057 + .086 * Hash(14, i)));
                double u = (Hash(6, i) - .5) * 1964 + 106 * Sin(6 * f + i) + m.X * 231 * f;
                double v = f * 1000 - 500;
                g.Oval(i % 4 == 0 ? 0xffdee4 : 0xff77a7, u, v, 6 + 4 * Sin(t * 3.1 + i), 3 + 4 * Hash(1, i));
            }
        }
    }
}
