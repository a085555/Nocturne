using static System.Math;
namespace Nocturne
{
    internal sealed partial class Canvas
    {
        // Sweep a lit sphere along a curve, keeping the front surface per character.
        void Bead(double x, double y, double z, double radius, double hue, double t, bool metal)
        {
            int ix = (int)(Columns * .5 + x / stepX), iy = (int)(Rows * .5 + y / stepY);
            int rx = (int)(radius / stepX) + 1, ry = (int)(radius / stepY) + 1;
            for (int j = Max(0, iy - ry); j <= Min(Rows - 1, iy + ry); j++)
            {
                double v = ((j - (Rows - 1) * .5) * stepY - y) / radius;
                for (int i = Max(0, ix - rx); i <= Min(Columns - 1, ix + rx); i++)
                {
                    double u = ((i - (Columns - 1) * .5) * stepX - x) / radius;
                    double dist = 1 - u * u - v * v;
                    if (dist <= 0) continue;
                    double w = Sqrt(dist), d = z + w * radius + 1.5;
                    int k = j * Columns + i;
                    if (d < depth[k]) continue;
                    depth[k] = (float)d;
                    double b;
                    if (metal)
                    {
                        double ry2 = v * w * 2 + .26 * Sin(4 * u * w + t * .73) + .24 * x;
                        double shine = Bell((ry2 + .62) / .26) + .8 * Bell((ry2 - .41) / .12);
                        double field = .5 + .5 * Sin(9 * ry2 + 2 * x + 3 * u * w);
                        b = (.101 + .32 * field + .724 * shine + .33 * Square(1 - w)) * (.86 + .34 * z);
                    }
                    else b = (.19 + Sat(-.49 * u - .49 * v + .57 * w) * .73 + .47 * Bell((u + .36) / .26) * Bell((v + .33) / .29)) * (.85 + .64 * z);
                    gray[k] = (float)(b + 4 * hue);
                }
            }
        }
        void Material(bool metal)
        {
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                int k = j * Columns + i;
                if (depth[k] == 0) continue;
                int hue = (int)gray[k] / 4;
                double b = gray[k] - 4 * hue, h = Hash(i, j);
                int col = metal ? RGB(.75 * b + .23 * b * b, .73 * b + .23 * b * b, 1.31 * b) :
                    hue == 0 ? RGB(.42 * b * b, b, b * .91) : hue == 1 ? RGB(.36 * b, .59 * b, 1.25 * b) : RGB(.94 * b, b, b);
                Mark(i, j, Tone(b, h), col, 6);
            }
        }
        void Helix(Motion m)
        {
            ClearDepth();
            double t = m.Time, tilt = .74 - .39 * m.X + .063 * Sin(t * .46);
            double cs = Cos(tilt), sn = Sin(tilt);
            Spores(t, .18);
            for (int s = 0; s <= 408; s++)
            {
                double p = s / 408.0, y = (p - .5) * 1.805;
                double turn = p * 13.96 - 1.49 * t + 1.93 * m.Y;
                double wave = .043 * Sin(8 * p + t) + .18 * m.X * Bell(y / .47);
                double dx = .298 * Cos(turn), dz = .298 * Sin(turn);
                double pulse = Bell((p - Frac(t * .27)) / .032);
                double fade = .38 + .62 * Ease(Min(p, 1 - p) * 7);
                for (int a = -1; a <= 1; a += 2)
                {
                    double x = a * dx + wave;
                    Bead(x * cs + y * sn, y * cs - x * sn, a * dz, (.061 + .013 * pulse) * fade, a > 0 ? 1 : 0, t, false);
                    if (s % 17 == 0) Bead(x * cs + y * sn, y * cs - x * sn, a * dz, .078 * fade, pulse > .6 ? 2 : (a > 0 ? 1 : 0), t, false);
                }
                if (s % 17 != 0) continue;
                for (int k = -17; k <= 17; k++)
                {
                    double q = k / 17.0, x = q * dx + wave;
                    Bead(x * cs + y * sn, y * cs - x * sn, q * dz, (.016 + .009 * pulse) * fade, 2, t, false);
                }
            }
            Material(false);
        }
        void Knot(Motion m)
        {
            ClearDepth();
            double t = m.Time, ax = t * .39 + 1.63 * m.Y, ay = t * .29 + 1.96 * m.X, az = .19 * t;
            double u = Sin(ax), v = Cos(ax), w = Sin(ay), q = Cos(ay);
            double c = Cos(az), s = Sin(az);
            Stars(m, .42);
            for (int n = 0; n < 500; n++)
            {
                double p = n / 500.0 * 2 * PI;
                double x = .227 * (Sin(p) + 2 * Sin(2 * p)), y = .227 * (Cos(p) - 2 * Cos(2 * p)), z = -.261 * Sin(3 * p);
                double tx = q * x + w * z, tz = q * z - w * x;
                double ty = v * y - u * tz;
                Bead(tx * c - ty * s, ty * c + tx * s, v * tz + u * y, .147 + .009 * Sin(9 * p - t * 2.6), 0, t, true);
            }
            Material(true);
        }

        double Ridge(double x, int k)
        {
            return .23 + .179 * k - .365 * Noise(2.7 * x, 3 + k * 37) - .186 * Noise(x * 7.1, 10 + k * 7)
                - .075 * Noise(23 * x, 87 + k * 4) - .04 * Noise(68 * x, 18 * k);
        }
        void Storm(Motion m)
        {
            double t = m.Time;
            int cycle = (int)((t + 1.25) / 4.65);
            double phase = Frac((t + 1.25) / 4.65);
            double flash = Bell((phase - .58) / .099) + .59 * Bell((phase - .713) / .028);
            double bolt = .47 * m.X + .66 * (Hash(7, cycle) - .5);
            double mx = -.453 + .095 * m.X, my = -.445 + .094 * m.Y;
            Stars(m, .45);
            for (int i = 0; i < Columns; i++)
            {
                double x = (i - (Columns - 1) * .5) * stepX;
                double a = Ridge(x + .049 * m.X, 0), b = Ridge(x + .088 * m.X, 1), c = Ridge(x + .13 * m.X, 2);
                for (int j = 0; j < Rows; j++)
                {
                    double y = (j - (Rows - 1) * .5) * stepY;
                    double rnd = Hash(i, j), light;
                    if (y < Min(a, Min(b, c)))
                    {
                        double d = Sqrt(Square(x - mx) + Square(y - my));
                        light = .15 * Bell(d / .35) + .23 * Bell((y + .148) / .27);
                        if (d < .161) light = .98 - .23 * Noise(32 * x, 17 * y);
                        double cloud = Noise(x * 2.9 + t * .06, y * 9) * .69 + Noise(x * 9 + t * .11, y * 28) * .31;
                        double mist = Ease((cloud - .29) * 2.21) * Bell((y + .348) / .54);
                        light = light * (1 - mist * .97) + mist * (.182 + .49 * flash * Bell((x - bolt) / .52));
                        if (light < .058) continue;
                    }
                    else
                    {
                        int layer = y >= c ? 2 : y >= b ? 1 : 0;
                        double top = layer == 2 ? c : layer == 1 ? b : a;
                        double h = y - top;
                        double rock = Noise(28 * x - 12 * y, 9 * y) * .45 + .26 * Noise(52 * x, 79 * y) + .29 * rnd;
                        double snow = Ease((rock - .36 - h) * 4.6) * Bell(h / .29);
                        light = (.127 + .29 * rock + .54 * snow + .17 * flash) * (.87 - .254 * layer) * Bell(h / .58);
                        light += .166 * Bell((y - .256 - .05 * Sin(x * 8 + t * .41)) / .081);
                        if (layer == 2) light *= Ease((.833 - y) * 2);
                    }
                    Mark(i, j, Tone(light, rnd), RGB(light * .77, light * .79, light * 1.31));
                }
            }
            for (int branch = 0; branch < 6; branch++)
            {
                double f = branch == 0 ? 0 : .12 + branch * .113;
                for (double p = f; p < 1; p += .0045)
                {
                    double x = bolt + .261 * (Noise(p * 7, cycle) - .5) + .082 * (Noise(39 * p, cycle) - .5);
                    if (branch > 0) x += (p - f) * (branch % 2 == 0 ? 1 : -1) * .57 + .036 * Noise(p * 41, branch);
                    double y = -.81 + p * .96;
                    if (y > Ridge(x + .049 * m.X, 0)) break;
                    double lum = flash * (branch == 0 ? 1.7 : .73) * Ease((phase - .458 - p * .065) * 27);
                    if (lum > .068) Dot(x, y, branch == 0 ? '#' : '+', RGB(lum, lum, lum * 1.36), 18);
                }
            }
            for (int k = 0; k < 630; k++)
            {
                double v = Frac(Hash(7, k) + t * (.55 + .38 * Hash(1, k)));
                double x = (Hash(k, 99) - .5) * 5 + (.34 * m.X - .25) * (v - .5), y = (v - .5) * 2;
                double b = Hash(2, k) * .35;
                Dot(x, y, m.X > .79 ? '|' : '/', RGB(b * .66, b * .71, b * 1.21));
            }
        }
    }
}
