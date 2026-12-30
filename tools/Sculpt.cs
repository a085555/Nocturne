using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using static System.Math;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Sample an original implicit bone sculpture in object space. Store surfels,
// normals and ambient occlusion in a single compressed, embedded resource.
class Sculpt
{
    const int N = 102, Y = 122, Z = 95;
    const double Step = .008;
    static float[,,] field = new float[N, 2 * Y + 1, 2 * Z + 1];
    static double Q(double x) { return x * x; }
    static double Oval(double x, double y, double z, double a, double b, double c)
    {
        return (Sqrt(Q(x / a) + Q(y / b) + Q(z / c)) - 1) * Min(a, Min(b, c));
    }
    static double Join(double a, double b, double k)
    {
        double f = Max(k - Abs(a - b), 0);
        return Min(a, b) - f * f / (4 * k);
    }
    static double Cut(double a, double b, double k) { return -Join(-a, b, k); }
    static double Sdf(double x, double y, double z)
    {
        double face = Oval(x, y + .278, z + .066, .598, .58, .646);
        if (y < -.45 || z < -.5) return face;
        double brow = Oval(x - .222, y + .194 + .23 * (x - .17), z - .393 + .47 * (x - .21), .298, .118, .18);
        face = Join(face, brow, .053);
        face = Join(face, Oval(x, y - .026, z - .269, .446, .373, .188), .108);
        face = Join(face, Oval(x - .416, y - .077, z - .267, .139, .133, .215), .06);
        face = Join(face, Oval(x - .499, y - .002, z - .095, .091, .074, .295), .036);
        face = Join(face, Oval(x - .386, y - .136 - .51 * (x - .33), z - .369, .114, .098, .148), .057);
        face = Join(face, Oval(x, y - .269, z - .363, .289, .191, .173), .058);
        face = Join(face, Oval(x, y - .382, z - .295, .31, .078, .216), .04);
        face = Join(face, Oval(x, y + .017, z - .509, .087, .241, .102), .038);
        double socket = Oval(x - .257, y + .035 + .175 * (x - .21), z - .489 + .44 * (x - .237), .183, .17, .221);
        face = Cut(face, socket, .051);
        double nose = Oval(x - .037, y - .213, z - .556, Max(.036, .064 + .23 * (y - .19)), .128, .195);
        face = Cut(face, nose, .022);
        face = Cut(face, Oval(x - .34, y - .349, z - .493, .081, .157, .144), .04);
        if (y < .13) return face;
        double jaw = Oval(x, y - .693 + .63 * x * x, z - .219, .381, .123, .258);
        jaw = Cut(jaw, Oval(x, y - .66, z - .066, .241, .224, .26), .03);
        jaw = Join(jaw, Oval(x - .379 + .085 * y, y - .462, z - .078, .085, .225, .147), .061);
        jaw = Join(jaw, Oval(x - .387 + .06 * y, y - .351, z - .009, .063, .19, .069), .044);
        jaw = Join(jaw, Oval(x - .312, y - .581 + .49 * (x - .312), z - .169, .087, .087, .189), .063);
        jaw = Join(jaw, Oval(x, y - .745, z - .407, .174, .082, .068), .047);
        if (y > .355 && y < .713 && z > .168 && x < .35)
        {
            for (int i = 0; i < 5; i++)
            {
                double a = .16 + i * .31;
                double tx = .293 * Sin(a), tz = .25 + .251 * Cos(a);
                double u = (x - tx) * Cos(a) - (z - tz) * Sin(a), v = (x - tx) * Sin(a) + (z - tz) * Cos(a);
                double w = .042 + .005 * Cos(a);
                double line = .51 - .017 * Sin(a);
                double top = Max(Abs(u) - w, Max(Abs(v) - .036, Abs(y - line + .052) - .054));
                double low = Max(Abs(u) - w * .88, Max(Abs(v + .021) - .035, Abs(y - line - .073) - .055));
                face = Join(face, Max(top, Oval(u, y - line + .071, v, w * 1.26, .086, .047)), .014);
                jaw = Join(jaw, Max(low, Oval(u, y - line - .091, v + .021, w * 1.12, .084, .042)), .016);
            }
        }
        return Min(face, jaw);
    }
    static float At(int i, int j, int k)
    {
        return field[Min(Abs(i), N - 1), Max(0, Min(j, 2 * Y)), Max(0, Min(k, 2 * Z))];
    }
    static void Model()
    {
        Parallel.For(0, N, i =>
        {
            for (int j = 0; j <= 2 * Y; j++) for (int k = 0; k <= 2 * Z; k++)
                field[i, j, k] = (float)Sdf(i * Step, (j - Y) * Step, (k - Z) * Step);
        });
        using (var fs = File.Create("build/bone.bin"))
        using (var zip = new DeflateStream(fs, CompressionMode.Compress))
        using (var w = new BinaryWriter(zip))
        {
            for (int i = 0; i < N - 1; i++) for (int j = 1; j < 2 * Y; j++) for (int k = 1; k < 2 * Z; k++)
            {
                double f = At(i, j, k);
                if (Abs(f) > Step * 1.6) continue;
                double nx = At(i + 1, j, k) - At(i - 1, j, k);
                double ny = At(i, j + 1, k) - At(i, j - 1, k);
                double nz = At(i, j, k + 1) - At(i, j, k - 1);
                double d = Sqrt(nx * nx + ny * ny + nz * nz);
                if (d == 0 || Abs(f) > .397 * d) continue;
                nx /= d; ny /= d; nz /= d;
                double ao = 0;
                for (int scale = 3; scale <= 19; scale += 5)
                {
                    double fd = At(i + (int)Round(scale * nx), j + (int)Round(scale * ny), k + (int)Round(scale * nz));
                    ao += Min(1, Max(0, fd / Step / scale)) * .25;
                }
                w.Write((byte)i); w.Write((byte)j); w.Write((byte)k);
                w.Write((sbyte)(nx * 126)); w.Write((sbyte)(ny * 126)); w.Write((sbyte)(nz * 126));
                w.Write((byte)(255 * Min(1, ao)));
            }
        }
    }
    static void Icon()
    {
        using (var im = new Bitmap(64, 64))
        using (var g = Graphics.FromImage(im))
        using (var mem = new MemoryStream())
        using (var w = new BinaryWriter(File.Create("build/Nocturne.ico")))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 20, 19, 25)), 1, 1, 62, 62);
            var shape = new GraphicsPath();
            shape.AddBezier(4, 32, 21, 9, 43, 9, 60, 32);
            shape.AddBezier(60, 32, 43, 55, 21, 55, 4, 32);
            g.FillPath(Brushes.WhiteSmoke, shape);
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 252, 66, 86)), 17, 17, 30, 30);
            g.FillEllipse(Brushes.Black, 28, 21, 8, 22);
            g.FillEllipse(Brushes.White, 22, 23, 5, 5);
            im.Save(mem, ImageFormat.Png); w.Write((short)0); w.Write((short)1); w.Write((short)1);
            w.Write((byte)64); w.Write((byte)64); w.Write((ushort)0); w.Write((short)1); w.Write((short)32);
            w.Write((int)mem.Length); w.Write(22); w.Write(mem.ToArray());
        }
    }
    static void Main()
    {
        if (File.GetLastWriteTimeUtc("tools/Sculpt.cs") >= File.GetLastWriteTimeUtc("build/bone.bin")) Model();
        Icon();
    }
}
