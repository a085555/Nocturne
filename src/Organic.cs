using static System.Math;
namespace Nocturne
{
    internal sealed partial class Canvas
    {
        void Extra(int scene, Motion m)
        {
            switch (scene)
            {
                case 3: Medusa(m); break;
                case 4: Moth(m); break;
                case 5: Planet(m); break;
                case 6: Helix(m); break;
                case 7: Rose(m); break;
                case 8: Storm(m); break;
                case 9: Knot(m); break;
            }
        }
        void Dot(double x, double y, char glyph, int color, int glow = 4)
        {
            Mark((int)(Columns * .5 + x / stepX), (int)(Rows * .5 + y / stepY), glyph, color, glow);
        }

        void Spores(double t, double hue)
        {
            for (int n = 0; n < 340; n++)
            {
                double p = Frac(Hash(15, n) - t * (.022 + Hash(4, n) * .07));
                double y = p * 2.1 - 1.05, x = (Hash(23, n) - .5) * 3 + .1 * Sin(n + 4 * p + t * .64);
                double k = (1 - Abs(y)) * (.23 + .67 * Hash(2, n)) * (.64 + .31 * Sin(n + 3 * t));
                Dot(x, y, ".,'.:+"[n % 6], RGB(k * hue, k * (1 - hue * .47), k * (1 - .45 * hue)));
            }
        }
        void Medusa(Motion m)
        {
            double t = m.Time, pulse = Sin(2.56 * t + .49 * Sin(2.56 * t)), w = .461 + .049 * pulse;
            double cx = .339 * m.X + .081 * Sin(t * .6), cy = -.318 + .124 * m.Y + .052 * Cos(2.56 * t) + .06 * Sin(.94 * t);
            Spores(t, .3);
            for (int n = 0; n < 39; n++)
            {
                double origin = (n - 19) / 19.0;
                double length = .48 + .66 * Hash(17, n) - .15 * Abs(origin);
                double offset = 2 * PI * Hash(42, n);
                for (double p = 0; p < 1; p += .42 * stepY)
                {
                    double sw = .08 * Sin(9 * p - 2 * t + offset) + .035 * Sin(21 * p - 3.7 * t + offset);
                    double x = cx + w * origin * (.98 - .47 * p) + p * (.109 * Sin(5 * p - t) + sw - .193 * m.X);
                    double y = cy - .053 + p * length + .043 * Sin(7 * p + offset - 2.6 * t);
                    double b = (.21 + .35 * Hash(26, n) + .43 * Bell((p - Frac(t * .55 + .07 * n)) / .083)) * Ease((1 - p) * 4);
                    double core = 1 - Abs(origin);
                    b *= .71 + .37 * Cos(28 * p + offset - t * 3) + core * .27;
                    int col = RGB(b * (.62 + core * .58), b * (.79 - .23 * core), b * 1.74);
                    Dot(x, y, n % 4 == 0 ? '|' : Tone(b + .089, core), col);
                    if (n % 3 == 1) Dot(x + .026 * Cos(38 * p + offset - t * 4), y, '+', col);
                }
            }
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                double x = (i - (Columns - 1) * .5) * stepX - cx, y = (j - (Rows - 1) * .5) * stepY - cy;
                if (Abs(x) > w * 1.06 || y < -.58 || y > .159) continue;
                double u = x / w, v = y / (.465 - .046 * pulse);
                double bottom = .077 * Sat(1 - u * u) + .015 * Cos(43 * u + 2.56 * t);
                double rad = Sqrt(u * u + Square(Min(0, v)));
                if (rad > 1.013 || y > bottom) continue;
                double z = Sqrt(Sat(1 - rad * rad)), a = Atan2(u, z);
                double ribs = Pow(.5 + .5 * Cos(17 * a + 1.8 * Sin(4 * v + t)), 6);
                double r = Hash(i, j);
                double edge = Bell((1 - rad) / .053), lace = Bell((bottom - y) / .032);
                double pulseRing = Bell((v + 1 - Frac(t * .405) * 1.21) / .122);
                double core = Bell(x / .26) * Bell((y + .07) / .174) * (.5 + .5 * Sin(46 * x + t));
                double b = .135 + .13 * r + .31 * ribs + .45 * edge + .59 * lace + .23 * pulseRing + .33 * core + .24 * v * v;
                Mark(i, j, Tone(b, r), RGB(b * (.46 + .47 * lace) + core * .39, b * (1 - .41 * core) + .19 * edge, b * 1.64), 9);
            }
        }

        void Moth(Motion m)
        {
            double t = m.Time;
            double phase = Sin(2.1 * t + .34 * Sin(3 * t)) * .5 + .5;
            double flap = .84 + .16 * phase - .18 * Square(m.Activity);
            double cx = .137 * m.X + .04 * Sin(t), cy = .067 * m.Y + .028 * Sin(2.1 * t);
            Spores(t, .86);
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                double x = (i - (Columns - 1) * .5) * stepX - cx, y = (j - (Rows - 1) * .5) * stepY - cy;
                double u = Abs(x) / (flap + .093 * Sign(x) * m.X);
                if (u > 1.06 || Abs(y) > .82) continue;
                double v = y - .23 * Square(u) * (.88 - phase) - x * .072 * m.Y;
                double h = Hash(i, j), b = 0, ivory = 0;
                double a = Atan2(v, u), r = Sqrt(u * u + v * v);
                double top = -.68 * Sin(1.59 * u) - .089 + .147 * u * u * u + .08 * Cos(6 * u);
                double lower = .175 * Sin(3 * u) + .032 - .6 * Pow(u, 12);
                double lobe = Square((u - .343) / .371) + Square((v - .221 + .22 * (u - .3)) / .37);
                double fringe = .043 * Sin(31 * a + 2 * r);
                bool upper = v >= top && v < lower && u < 1.02;
                if (upper || lobe < 1 + fringe)
                {
                    double line = upper ? Min(v - top, lower - v) : (.985 - lobe + fringe) * .25;
                    double veinAngle = upper ? 12 * Atan2(v + .08, u + .14) : 14 * Atan2(v, u);
                    double vein = .5 + .5 * Sin(veinAngle * 3.41 + 1.25 * Sin(r * 4));
                    double band = r + (upper ? .088 : .039) * Cos(7 * a) + .019 * Sin(26 * a) + .022 * Sin(t + a * 3);
                    double fleck = Noise(u * 42, v * 65 + t * .42);
                    b = .16 + .28 * vein + .19 * fleck + .19 * Sin(27 * band + 2 * vein) + .23 * Bell((band - .72) / .093);
                    b *= .35 + .65 * Ease(line / .068);
                    b += .55 * Bell((line - .033) / .014) + .42 * Bell((line - .088) / .036) * vein;
                    ivory = .29 + .22 * Sin(23 * band) + .36 * Bell((line - .067) / .014);
                    double d = upper ? Sqrt(Square((u - .571) / .123) + Square((v + .215) / .128)) :
                        Sqrt(Square((u - .384) / .148) + Square((v - .343) / .141));
                    if (d < 1.28)
                    {
                        b = .063 + .84 * Bell((d - .878) / .193) + .56 * Bell((d - .381) / .116) + .99 * Bell(d / .189);
                        ivory = .87 * Bell((d - .779) / .21) + Bell(d / .262);
                    }
                    b += (.18 * Bell((r - Frac(t * .36) * 1.15) / .069) + .17 * h);
                    b *= .72 + .28 * phase;
                }
                if (Abs(x) < .071 && Square(x / .069) + Square((y - .04) / .411) < 1)
                {
                    b = (.59 + .26 * Cos(70 * y) + .17 * h) * (1 - .77 * Abs(x) / .071); ivory = .72;
                }
                if (y < -.263 && y > -.678)
                {
                    double q = (-y - .26) * 2.41, dx = Abs(x) - .3 * q * q - .051 * q - .023 * Sin(t * 1.9) * q;
                    if (Abs(dx) < .01 + .02 * q) { b = .58 + .22 * h; ivory = .78; }
                }
                if (b > .04) Mark(i, j, Tone(b, h), RGB(1.35 * b, b * (.47 + .57 * ivory), b * (.09 + .64 * ivory)), 6);
            }
        }
        void Rose(Motion m)
        {
            double t = m.Time, open = .5 + .5 * Sin(t * .67);
            double x0 = .13 * m.X + .021 * Sin(t), y0 = .075 * m.Y;
            Spores(t, 1);
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                double x = (i - (Columns - 1) * .5) * stepX - x0, y = (j - (Rows - 1) * .5) * stepY - y0;
                y = (y + .071) / (.879 - .115 * m.Y);
                x -= y * .14 * m.X;
                double r = Sqrt(x * x + y * y);
                if (r > .92) continue;
                double a = Atan2(y, x) + .18 * Sin(.5 * t) + .49 * m.X, n = Hash(i, j);
                double shade = 0, light = 0;
                // Find the innermost visible petal first. Skip any whorl that cannot reach this radius.
                for (int k = 0; k <= 6; k++)
                {
                    double ring = .103 + .106 * k;
                    if (ring * 1.162 * (.88 + .17 * open) < r) continue;
                    double count = 3 + Floor(k * .62);
                    double ang = count * (a - .672 * k + .39 * r + .051 * Sin(t + .56 * k));
                    double curl = .5 + .5 * Cos(ang + .34 * Sin(ang));
                    double edge = ring * (.91 + .21 * curl + .042 * Sin(3 * a + k)) * (.88 + .17 * open);
                    double d = (edge - r) / (.039 + .025 * k);
                    if (d < 0) continue;
                    double rim = Bell((d - .14) / .19);
                    double layer = Bell((d - .33) / .75);
                    shade = (.13 + .43 * layer + .41 * rim + .145 * curl + .072 * n) * (.89 - .25 * Sin(a + .35 * k));
                    light = rim * (.22 + .65 * curl) + .26 * layer + .11 * n;
                    if (d > 1) shade *= .74;
                    break;
                }
                if (shade > 0) Mark(i, j, Tone(shade + .15 * light, n), RGB(shade * 1.41 + .11 * light, .052 * shade + .41 * light, .25 * shade + .49 * light), 9);
            }
            for (int k = 0; k < 11; k++)
            {
                double q = Frac(.091 * t + Hash(33, k)), x = (k % 2 == 0 ? -1 : 1) * (.62 + .56 * Hash(k, 2)) + .099 * Sin(q * 11 + k);
                for (int v = -2; v <= 2; v++) for (int u = -3; u <= 3; u++)
                {
                    double b = (1 - Square(u / 3.51) - Square((v + .45 * u * Sin(21 * q)) / 2.51)) * Sin(PI * q);
                    if (b > 0) Dot(x + u * stepX, 2.1 * q - 1.05 + v * stepY, Tone(b, .14), RGB(b, .12 * b, .4 * b));
                }
            }
        }
    }
}
