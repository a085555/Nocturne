using System;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using static System.Math;

namespace Nocturne
{
    internal sealed class Motion
    {
        public double Time, X, Y, Activity;
        double previousX, previousY;
        public void Move(double dt, double speed, double x, double y, bool tracking)
        {
            dt = Min(.1, dt);
            Time += dt * speed;
            if (!tracking) x = y = 0;
            double response = 1 - Exp(-dt * 8);
            double delta = Abs(x - previousX) + Abs(y - previousY);
            Activity = tracking ? Min(1, Activity * Exp(-dt * 2.1) + delta * .75) : 0;
            previousX = x; previousY = y;
            X += (x - X) * response; Y += (y - Y) * response;
        }
    }

    // A reusable mask for every printable ASCII character. Supersampling preserves
    // stroke weight even on very small character grids and on the preview cards.
    sealed class Typecase
    {
        public readonly int Width, Height;
        public readonly int[][] Masks = new int[128][];
        static readonly byte[][] Source = MakeSource();
        const int W = 24, H = 36;
        static byte[][] MakeSource()
        {
            var masks = new byte[128][];
            using (var font = new Font("Consolas", 39, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var bitmap = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bitmap))
            using (var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                fmt.FormatFlags |= StringFormatFlags.NoClip;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                for (int i = 32; i < 127; ++i)
                {
                    var bytes = masks[i] = new byte[W * H];
                    g.Clear(Color.Black);
                    g.DrawString(((char)i).ToString(), font, Brushes.White, new PointF(W / 2f, H / 2f - 1), fmt);
                    for (int y = 0; y < H; ++y) for (int x = 0; x < W; ++x) bytes[y * W + x] = bitmap.GetPixel(x, y).R;
                }
            }
            return masks;
        }
        // Share immutable masks across monitors, preview and frame buffers.
        static readonly Typecase[] cache = new Typecase[H + 1];
        public static Typecase At(int height)
        {
            lock (cache) return cache[height] ?? (cache[height] = new Typecase(height));
        }
        Typecase(int height)
        {
            Width = (int)Round(height * .69); Height = height;
            for (int i = 32; i < 127; ++i)
            {
                var mask = Masks[i] = new int[Width * height];
                for (int y = 0; y < height; ++y) for (int x = 0; x < Width; ++x)
                {
                    // Area-weighted downsampling avoids losing a stem or a dot
                    // when one glyph spans only three to five pixels across.
                    int sum = 0;
                    for (int v = y * H / height; v * height < (y + 1) * H; ++v)
                    {
                        int dy = Min((v + 1) * height, (y + 1) * H) - Max(v * height, y * H);
                        for (int u = x * W / Width; u * Width < (x + 1) * W; ++u)
                        {
                            int dx = Min((u + 1) * Width, (x + 1) * W) - Max(u * Width, x * W);
                            sum += Source[i][v * W + u] * dx * dy;
                        }
                    }
                    double alpha = Pow(sum / (255.0 * W * H), .77) * 305;
                    if (height < 9) alpha += (alpha - 90) * (9 - height) * .047;
                    mask[y * Width + x] = Max(0, Min(256, (int)alpha));
                }
            }
        }
    }

    internal sealed partial class Canvas
    {
        public readonly int Width, Height, Columns, Rows;
        public int CellHeight { get { return ch; } }
        public readonly int[] Pixels;
        readonly int cw, ch;
        readonly Typecase type;
        double unit, stepX, stepY;
        int tint;

        public Canvas(int w, int h, int cell)
        {
            Width = w; Height = h;
            type = Typecase.At(cell);
            cw = type.Width; ch = type.Height; Columns = w / cw; Rows = h / ch;
            Pixels = new int[w * h];
        }

        static double Sat(double x) { return x <= 0 ? 0 : x >= 1 ? 1 : x; }
        static double Ease(double x) { x = Sat(x); return x * x * (3 - 2 * x); }
        static double Square(double x) { return x * x; }
        static double Frac(double x) { return x - Floor(x); }
        static double Bell(double x) { return x < -3 || x > 3 ? 0 : Exp(-x * x); }
        static double Hash(int x, int y)
        {
            unchecked
            {
                uint v = (uint)x * 0x165667b1u + (uint)y * 0x9e3779b9u + 5489u;
                v = (v ^ (v >> 16)) * 0x7feb352du; v = (v ^ (v >> 15)) * 0x846ca68bu;
                return (v ^ (v >> 16)) * (1.0 / 4294967296.0);
            }
        }
        static double Noise(double x, double y)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double a = Ease(x - ix), b = Ease(y - iy);
            return ((1 - a) * Hash(ix, iy) + a * Hash(ix + 1, iy)) * (1 - b)
                + ((1 - a) * Hash(ix, iy + 1) + a * Hash(ix + 1, iy + 1)) * b;
        }
        static int RGB(double r, double g, double b)
        {
            return ((int)(Sat(r) * 255) << 16) | ((int)(Sat(g) * 255) << 8) | (int)(Sat(b) * 255);
        }
        public void Paint(int scene, Motion motion, int palette, double zoom)
        {
            Array.Clear(Pixels, 0, Pixels.Length);
            double fit = scene == 0 ? 1.19 : scene == 1 ? 1.42 : scene == 2 ? .82 : scene == 4 || scene == 5 ? 1.36 : scene == 6 ? 1.34 : 1.08;
            unit = .5 * Min(Height, Width / fit) * zoom;
            if (scene == 3 || scene == 5) unit *= .93;
            if (scene >= 10) unit = .5 * Min(Height, Width / (scene == 11 ? 1.64 : scene == 12 ? 1.31 : scene == 14 ? 1.45 : 1.11)) * zoom;
            stepX = cw / unit; stepY = ch / unit;
            tint = palette;
            if (scene == 0) Eye(motion);
            else if (scene == 1) Horizon(motion);
            else if (scene == 2) Skull(motion);
            else if (scene < 10) Extra(scene, motion);
            else if (scene < 15) Anime(scene, motion);
            else if (HasClip) Vision(motion);
        }

        const string InkScale = "  ..,,::;i!+==?xvcoxzjuwZXS9$#&%@M";
        const string Spark = ".,.:+*";
        static char Tone(double brightness, double grain)
        {
            return InkScale[(int)(Sat(brightness * .93 + grain * .16) * (InkScale.Length - 1))];
        }
        static readonly int[] Accents = { 0, 0xff303b, 0xffa448, 0x50dfff, 0xb589ff, 0xf9fbff, 0x56ffae };
        void Mark(int x, int y, char letter, int rgb, int glow = 2)
        {
            if (letter == ' ' || rgb == 0 || x < 0 || y < 0 || x >= Columns || y >= Rows) return;
            if (tint != 0)
            {
                int r = rgb >> 16, g = (rgb >> 8) & 255, b = rgb & 255;
                int mx = Max(r, Max(g, b)), mn = Min(r, Min(g, b));
                int c = Accents[tint];
                int white = (int)(mn * .65 * Ease((mx - 155) / 100.0));
                rgb = (((((c >> 16) * (mx - white)) >> 8) + white) << 16) |
                    ((((((c >> 8) & 255) * (mx - white)) >> 8) + white) << 8) |
                    ((((c & 255) * (mx - white)) >> 8) + white);
            }
            int rb = rgb & 0xff00ff, green = rgb & 0xff00;
            int pos = (y * ch + (Height - Rows * ch) / 2) * Width + x * cw + (Width - Columns * cw) / 2;
            int[] mask = type.Masks[letter]; int k = 0;
            for (int row = 0; row < ch; row++, pos += Width)
                for (int col = 0; col < cw; col++)
                {
                    int a = mask[k++]; a = a == 0 ? glow : Min(256, a + glow);
                    Pixels[pos + col] = (((rb * a >> 8) & 0xff00ff) | ((green * a >> 8) & 0xff00));
                }
        }
        public Bitmap Snapshot()
        {
            var bm = new Bitmap(Width, Height, PixelFormat.Format32bppRgb);
            var b = bm.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            Marshal.Copy(Pixels, 0, b.Scan0, Pixels.Length); bm.UnlockBits(b); return bm;
        }
    }
}
