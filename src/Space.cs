using static System.Math;

namespace Nocturne
{
    internal sealed partial class Canvas
    {
        void Stars(Motion m, double rate = 1)
        {
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                double s = Hash(i + 23, j);
                if (s > .019 * rate) continue;
                double h = Hash(i, j), pulse = .53 + .46 * Sin(17 * h + m.Time * (.53 + 1.5 * h));
                double amp = (.2 + .75 * pulse) * (.3 + .69 * h);
                Mark(i, j, Spark[(int)(5.99 * Square(h))], RGB(amp * .83, amp * .86, amp));
            }
        }

        void Horizon(Motion m)
        {
            double t = m.Time, tilt = -.182 + .057 * Sin(t * .31) + m.Y * .265;
            double cs = Cos(tilt), sn = Sin(tilt), bend = m.Y * .127 + .027 * Sin(.54 * t);
            double h = 1 + Cos(t * .37) * .12 + m.Y * .36;
            Stars(m);
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                double u = (i - (Columns - 1) * .5) * stepX - .181 * m.X;
                double v = (j - (Rows - 1) * .5) * stepY - .139 * m.Y;
                double x = cs * u + sn * v, y = cs * v - sn * u;
                y += bend * x * x * .63;
                double d = x * x + y * y;
                if (d > 3.25) continue;
                double r = Sqrt(d), rand = Hash(i, j);
                // Beyond these limits even the outer halo and near-side dust have faded.
                if (r > .98 && Abs(y) > .32 * h + .06) continue;
                double a = Atan2(y, x);
                double peak = Bell((r - .37) / .019) + .31 * Bell((r - .373) / .053);
                double diskR = Sqrt(x * x + Square(y / (.17 * h)));
                double intensity = 0;
                if (y > -.035 && diskR < 1.75)
                {
                    // Project the near plane. Perspective puts a bright, shallow
                    // front edge across the otherwise unlit centre of the ring.
                    double edge = .068 * h + .031 * Cos(x * 4.7) * h;
                    double f = Max(Abs(x), .4) + (y - edge) * 4.6;
                    double theta = Atan2(y * 5, x);
                    double q = theta - t * (.73 + 1.53 / (.6 + diskR));
                    double bands = Sin(f * 98 + 1.43 * Sin(q * 3.0) + Sin(28 * f - t * 2));
                    double whorl = Noise(f * 37, q * 3) * .66 + .34 * Noise(q * 17, f * 10);
                    double plane = Ease((y - edge * Bell(x / .52) + .033) / .053);
                    double dust = Ease((1.73 - diskR) / 1.24) * plane;
                    intensity = dust * (.18 + .41 * whorl + .25 * bands + .35 * rand +
                        .28 * Bell((y - .125 * h) / .043) + .34 * Bell((y - edge) / .024));
                }
                if (r > .305)
                {
                    // The back of the same disc wraps above and below the shadow.
                    double width = y < 0 ? .205 : .057;
                    double ring = (r - .376) / width;
                    double phase = a * 4 + t * (2.55 - .92 * ring);
                    double wind = Noise(ring * 7 + .73 * Sin(phase), a * 9 + t * 2.3);
                    double streak = .5 + .5 * Sin(ring * 39 + wind * 4 + Sin(4 * phase));
                    double cloud = Ease((r - .329) / .055) * Bell((ring - .264) / .705);
                    double halo = cloud * (.07 + .38 * wind + .34 * streak + .34 * rand);
                    double plasma = Ease((r - .34) / .1) * Bell((r - .5) / .26) * .32 * wind;
                    double flat = Bell(y / (.054 + .041 * Abs(x))) * Ease((1.8 - Abs(x)) / 1.4) * Ease((r - .324) / .08);
                    intensity = Max(intensity, halo) + plasma + flat * (.28 + .42 * rand);
                }
                intensity = (intensity + .9 * peak) * (.96 - .226 * x + .13 * Sin(t * 1.4 + 3 * a)) * (.85 + .25 * rand);
                if (intensity < .047)
                {
                    if (r < .362) Mark(i, j, 'M', 0x000001);
                    continue;
                }
                double hot = Sat((intensity - .34) * 1.25);
                Mark(i, j, Tone(intensity, rand), RGB(intensity * 1.61, intensity * (.38 + .6 * hot), intensity * (.154 + .628 * hot * hot)), (int)(16 * Sat(intensity)));
            }
            // Infalling dots follow tightening elliptical orbits.
            for (int k = 0; k < 200; k++)
            {
                double d = Frac(Hash(22, k) - t * (.045 + Hash(42, k) * .03));
                double angle = Hash(17, k) * 6.28 + t * .48 + 5 * Square(1 - d);
                double x = Cos(angle) * (.59 + d * 1.24), y = Sin(angle) * (.144 + .38 * d) - bend * x * x * .63;
                if (x * x + y * y < .2) continue;
                double b = (.3 + Hash(52, k) * .7) * Sin(d * PI);
                int i = (int)(Columns * .5 + (cs * x - sn * y + .181 * m.X) / stepX), j = (int)(Rows * .5 + (cs * y + sn * x + .139 * m.Y) / stepY);
                Mark(i, j, k % 11 == 0 ? '+' : '.', RGB(b, b * .66, b * .4));
            }
        }

        void Planet(Motion m)
        {
            Stars(m, 1.3);
            double t = m.Time, turn = .322 + m.Y * .31 + .053 * Sin(.4 * t), ct = Cos(turn), st = Sin(turn);
            double open = .286 - .105 * m.Y + .046 * Sin(t * .52);
            double lx = -.65 + .39 * m.X, ly = -.39 + .3 * m.Y;
            double planet = .491;
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                double u = (i - (Columns - 1) * .5) * stepX - .105 * m.X;
                double v = (j - (Rows - 1) * .5) * stepY - .075 * m.Y;
                double x = u * ct - v * st, y = v * ct + u * st;
                double d = Sqrt(x * x + y * y), q = Sqrt(x * x + Square(y / open)), h = Hash(i, j);
                double outer = 1.17;
                if (q < outer && q > .624 && (d > planet || y > 0))
                {
                    double angle = Atan2(y / open, x);
                    double b = (.36 + .3 * Cos(q * 137) + .14 * Cos(q * 224) + .26 * h);
                    b *= .74 + .45 * Noise(q * 42, angle * 11 - t * 3) + .12 * Sin(angle * 23 - t * 9 + q * 65);
                    if (q > .843 && q < .89 || q > 1.025 && q < 1.054) b *= .14;
                    if (q > .699 && q < .84) b += .21;
                    if (y < 0 && x > .11 && x < .64) b *= .2;
                    b *= .8 + .1 * Sin(angle + t) + .2 * Ease((outer - q) / .09);
                    Mark(i, j, Tone(b, h), RGB(b * 1.26, b * .99, b * .68));
                }
                else if (d < planet)
                {
                    x /= planet; y /= planet;
                    double z = Sqrt(Max(0, 1 - x * x - y * y));
                    double lon = Atan2(x, z) - t * .364;
                    double lat = y * Cos(open) + z * Sin(open);
                    double storm = Noise(lon * 6, lat * 32 + t * .3);
                    double band = .53 + .2 * Sin(lat * 22 + .9 * Sin(lat * 14) + .84 * storm) + .14 * Sin(52 * lat + storm * 3) + .15 * h;
                    double light = .13 + .94 * Sat(lx * x + ly * y + .68 * z);
                    if (lat > .36 && lat < .48) light *= .51;
                    double edge = Pow(1 - z, 2) * (.51 - .235 * x);
                    double b = light * band;
                    Mark(i, j, Tone(b + edge, h), RGB(b * 1.3 + edge, b * (.72 + .31 * storm) + edge * .92, b * .55 + edge * .6));
                }
                else if (d < planet + .083)
                {
                    double edge = .43 * Bell((d - planet) / .038) * (.67 - x * .8);
                    Mark(i, j, Tone(edge, h), RGB(edge, edge * .74, edge * .63));
                }
            }
            for (int k = 0; k < 3; k++)
            {
                double angle = 1.94 * k + .21 * t / (1 + .35 * k);
                double x = Cos(angle) * (.79 + k * .22), y = Sin(angle) * (.52 + .095 * k) + .092 * m.Y;
                double size = .051 + .018 * k;
                int rx = (int)Ceiling(size / stepX), ry = (int)Ceiling(size / stepY);
                for (int j = -ry; j <= ry; j++) for (int i = -rx; i <= rx; i++)
                {
                    double u = i * stepX / size, v = j * stepY / size;
                    if (u * u + v * v > 1) continue;
                    double b = .15 + Sat(-.63 * u - .33 * v + .52 * Sqrt(1 - u * u - v * v)) * (.66 + .32 * Hash(i, j));
                    Mark((int)(Columns * .5 + x / stepX) + i, (int)(Rows * .5 + y / stepY) + j, Tone(b, .4), RGB(b, b * .91, b * .82));
                }
            }
        }
    }
}
