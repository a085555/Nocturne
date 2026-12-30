using static System.Math;

namespace Nocturne
{
    internal sealed partial class Canvas
    {
        // Asymmetric lid movement, long pauses and the occasional double blink.
        static double Blink(double t)
        {
            double phase = Frac((t + 2.7) / 17.8) * 17.8;
            double d = Min(Abs(phase - 6.5), Min(Abs(phase - 12.1), Min(Abs(phase - 12.54), Abs(phase - 16.75))));
            return Ease((.17 - d) / .147);
        }
        void Eye(Motion gaze)
        {
            double t = gaze.Time, blink = Blink(t);
            double cx = .46 * gaze.X + .034 * Sin(t * .86) + .026 * Tanh(5 * Sin(t * .51));
            double cy = .149 * gaze.Y + .023 * Sin(t * 1.13) + .009 * Cos(2.4 * t);
            double iris = .416 + .008 * Sin(t * 1.5);
            double pupil = .083 + .012 * Sin(t * 1.6) + .008 * Cos(t * 2.2) - .039 * gaze.Activity;
            double stretch = 1 / Sqrt(1 - cx * cx * .99);
            double breath = .987 + .038 * Sin(t * 1.25) + .02 * Cos(.7 * t);
            double scroll = t * .14;
            for (int i = 0; i < Columns; i++)
            {
                double x = (i - (Columns - 1) * .5) * stepX;
                if (Abs(x) > 1.29) continue;
                double u = x / 1.026;
                double shape = Sat(1 - u * u);
                double curve = Pow(shape, .81);
                double line = .055 * curve - .018 * u + .015 * Sin(u * 4);
                double upper = line - curve * (.397 * breath - .071 * cy) * (1 - blink);
                double lower = line + curve * (.259 * breath + .11 * cy) * (1 - blink);
                double trailX = x + .006 * Sin(t + .84 * i);
                double streak = Pow(Hash(i, 724), 14) * .55 + .32 * Bell((trailX + .01) / .009) + .24 * Bell((trailX - cx * .6) / .018);
                double dir = Hash(i, 2) > .27 ? 1 : -1;
                double fall = dir * scroll * (.65 + Hash(i, 7));
                for (int j = 0; j < Rows; j++)
                {
                    double y = (j - (Rows - 1) * .5) * stepY;
                    double h = Hash(i, j);
                    double edge = Min(y - upper, lower - y);
                    if (edge <= 0 || shape == 0)
                    {
                        double d = Abs(edge) + Max(0, Abs(u) - 1);
                        if (d > .65) continue;
                        double flow = Frac(y * 1.74 - fall + Hash(i, 471));
                        double streams = streak * (.15 + Pow(flow, 5)) * (1.6 - .8 * Abs(x)) * Ease(1 - d / .65);
                        double arc = Bell((d - .055 - .033 * curve) / .026) * .14 + Bell(d / .021) * .54;
                        double shade = (.12 * Bell(d / .19) + arc) * curve * (.34 + .72 * h) * (y > line ? 1 : .65);
                        double lum = shade + streams;
                        if (lum < .065) continue;
                        char c = streams > shade ? " .:;|!101"[Min(8, (int)(h * 3 + lum * 6))] : Tone(lum + .035, h);
                        Mark(i, j, c, RGB(lum, lum * (.24 + h * .28), lum * .42));
                        continue;
                    }

                    double X = (x - cx) * stretch / iris, Y = (y - cy) / iris;
                    double r2 = X * X + Y * Y, r = Sqrt(r2), angle = Atan2(Y, X);
                    double a = angle + .046 * Sin(.8 * t) + .11 * r;
                    double light = Ease((y - upper) / .162) * .72 + .28;
                    light *= (.61 + .39 * Ease((lower - y) / .074)) * (.5 + .5 * curve);
                    double grain = Noise(18 * x + 3 * y, 25 * y) * .53 + .32 * h + .15;
                    double red, green, blue, weight;
                    if (r < 1.006)
                    {
                        double fibers = Noise(a * 33, 4 * r - .6 * t) * .46 + Noise(a * 71, r * 3 + .36 * t) * .33 +
                            .105 * (1 + Sin(123 * a + 7 * r + 2 * Sin(a * 17 + t)));
                        double pulse = Bell((r - .22 - Frac(t * .29) * .8) / .079);
                        double band = Bell((r - .79) / .18);
                        double frill = Bell((r - .38 - .04 * Sin(17 * a + t) - .028 * Sin(37 * a)) / .057);
                        double irisLight = (.45 + .59 * fibers + .16 * grain + .17 * band + .12 * frill + .18 * pulse + .16 * Y);
                        double border = .045 + .955 * Ease((1 - r) / .108);
                        double slit = Sqrt(Square(X / (pupil * (1.02 - .47 * Abs(Y)))) + Square(Y / (pupil + .314)));
                        double inner = Ease((slit - .86) / .35);
                        double fire = Bell((slit - 1.32) / .29);
                        double glow = light * border * inner;
                        red = irisLight * glow;
                        green = (.041 + .055 * grain + .08 * fibers + .115 * pulse * fibers + .31 * fire + .077 * frill + .092 * band) * glow;
                        blue = (.048 + .052 * grain + .035 * fibers + .12 * fire + .03 * frill) * glow;
                        weight = (irisLight * .67 + fibers * .24 + fire * .18) * glow;
                    }
                    else
                    {
                        // Branching capillaries and a dark limbal ring on the sclera.
                        double veins = Noise(8 * x, 43 * y + Sin(x * 13 + t * .25) * .9 + Sin(39 * x + 31 * y) * .32);
                        double vein = Ease((veins - .63) * 4) * .72;
                        double pearl = (.60 + .64 * grain) * light * Ease((r - 1) / .13) * (.64 + .36 * Ease(shape * 2));
                        red = pearl + .24 * vein * light; green = pearl * (.78 + .19 * h - vein);
                        blue = pearl * (.7 + .18 * grain - .79 * vein);
                        weight = pearl * (.77 + .36 * grain) - .12 * vein;
                    }
                    // Reflections remain on the corneal surface as the iris looks around.
                    double sx = x - cx * .47 + .216 + .019 * Sin(t * .7), sy = y - cy * .34 + .161;
                    double hot = 1.5 * Bell(sx / .046) * Bell(sy / .036) + .76 * Bell((sx - .075) / .018) * Bell((sy + .006) / .019)
                        + .58 * Bell((sx - .416) / .038) * Bell((sy - .312) / .028);
                    double sheen = Bell(sx / .14) * Bell(sy / .071) * .33 + .36 * Bell((lower - y - .024) / .012) * (.25 + .75 * h);
                    double shine = (hot + sheen) * Ease(edge / .035);
                    red += shine; green += shine * .925; blue += shine * .88; weight += shine;
                    double rim = Ease(edge / .023);
                    char glyph = Tone(weight * rim, h);
                    if (weight < .05 && shine < .05) continue;
                    Mark(i, j, glyph, RGB(red * rim, green * rim, blue * rim), (int)(2 + 17 * Sat(weight)));
                }
            }
        }
    }
}
