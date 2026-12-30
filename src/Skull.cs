using System;
using System.IO;
using System.Reflection;
using System.IO.Compression;
using static System.Math;

namespace Nocturne
{
    internal sealed partial class Canvas
    {
        struct Bone
        {
            public float x, y, z, nx, ny, nz, shade;
        }
        static readonly Lazy<Bone[]> model = new Lazy<Bone[]>(LoadBone);
        static Bone[] LoadBone()
        {
            var list = new System.Collections.Generic.List<Bone>();
            using (var asset = Assembly.GetExecutingAssembly().GetManifestResourceStream("bone.bin"))
            using (var zip = new DeflateStream(asset, CompressionMode.Decompress))
            {
                int a;
                while ((a = zip.ReadByte()) != -1)
                {
                    int b = zip.ReadByte(), c = zip.ReadByte();
                    var sample = new Bone
                    {
                        x = a * .008f,
                        y = (b - 122) * .008f,
                        z = (c - 95) * .008f,
                        nx = (sbyte)zip.ReadByte() / 126f,
                        ny = (sbyte)zip.ReadByte() / 126f,
                        nz = (sbyte)zip.ReadByte() / 126f
                    };
                    double s = zip.ReadByte() / 255.0;
                    double cracks = Noise(a * .081 + c * .04, b * .071) * .97 + .03 * Noise(b, c);
                    double pigment = 1 - .42 * Bell((cracks - .41) / .027) * Ease((-sample.y + .26) * 2.5);
                    sample.shade = (float)((.92 + .19 * Hash(a, b)) * pigment * Min(1, s * 1.34));
                    list.Add(sample);
                    if (a > 0) { sample.x *= -1; sample.nx *= -1; list.Add(sample); }
                }
            }
            return list.ToArray();
        }

        float[] depth, gray;
        void ClearDepth()
        {
            if (depth == null)
            {
                depth = new float[Columns * Rows]; gray = new float[depth.Length];
            }
            Array.Clear(depth, 0, depth.Length);
        }
        void Skull(Motion m)
        {
            double t = m.Time;
            double yaw = m.X * .73 + .155 * Sin(t * .67), pitch = -.08 - m.Y * .39 + .053 * Cos(t * .86);
            double bob = .023 * Sin(t * 1.32) + .016;
            float ca = (float)Cos(yaw), sa = (float)Sin(yaw), cb = (float)Cos(pitch), sb = (float)Sin(pitch);
            float keyX = (float)(.54 * Sin(t * .82) - .22), rimX = (float)Cos(t * .65);
            ClearDepth();
            // Project the object-space points through the same depth buffer as the eyes.
            var points = model.Value;
            float dx = (float)(1 / stepX), dy = (float)(1 / stepY);
            float nod = (float)(bob * dy);
            for (int k = 0; k < points.Length; k++)
            {
                Bone p = points[k];
                float nz = p.nz * ca - p.nx * sa;
                float front = nz * cb + p.ny * sb;
                if (front < -.08f) continue;
                float z = p.z * ca - p.x * sa;
                int x = (int)(Columns * .5f + (p.x * ca + p.z * sa) * dx);
                int y = (int)(Rows * .5f + nod + (p.y * cb - z * sb) * dy);
                if (x < 0 || y < 0 || x >= Columns || y >= Rows) continue;
                float distance = 1 + z * cb + p.y * sb;
                int slot = y * Columns + x;
                if (distance <= depth[slot]) continue;
                depth[slot] = distance;
                float nx = p.nx * ca + p.nz * sa, ny = p.ny * cb - nz * sb;
                float shade = .133f + .82f * Max(0, nx * keyX - ny * .575f + front * .62f) + .43f * Max(0, nx * rimX - .19f * front);
                if (p.y > .41f && p.y < .60f && p.z > .269f) shade *= 1.45f;
                gray[slot] = p.shade * (shade + .28f * (1 - front));
            }
            double power = .67 + .17 * Sin(t * 2.6) + .12 * Sin(t * 3.9) + .21 * m.Activity;
            for (int side = -1; side <= 1; side += 2)
            {
                double ex = side * .25 + .028 * m.X, ey = -.035 + .026 * m.Y, ez = .45;
                double tx = ex * ca + ez * sa, tz = ez * ca - ex * sa, ty = bob + ey * cb - tz * sb;
                for (int j = 0; j < Rows; j++)
                {
                    double y = (j - (Rows - 1) * .5) * stepY - ty;
                    if (Abs(y) > .2) continue;
                    for (int i = 0; i < Columns; i++)
                    {
                        double x = (i - (Columns - 1) * .5) * stepX - tx;
                        if (Abs(x) > .24) continue;
                        int k = j * Columns + i;
                        if (depth[k] > 1 + tz * cb + ey * sb + .027) continue;
                        double b = (.37 + power) * (.53 * Bell(x / .123) * Bell(y / .093) + 1.88 * Bell(x / .052) * Bell(y / .045) + .39 * Bell(y / .017) * Bell(x / .179));
                        if (b < .1) continue;
                        depth[k] = 0;
                        Mark(i, j, Tone(b, Hash(i, j)), RGB(b * b * .49, b * .85, b * 1.7), 17);
                    }
                }
            }
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++)
            {
                int k = j * Columns + i;
                double n = Hash(i, j);
                if (depth[k] == 0) continue;
                double light = gray[k] * (.93 + .115 * n);
                if (i > 0 && depth[k - 1] > .3 + depth[k]) light *= .51;
                double glint = .17 * Bell(((j - Rows * .5) * stepY - .91 * Sin(t * .6)) / .13);
                Mark(i, j, Tone(light + glint, n), RGB(light * .84, light * .94 + glint * .6, light * 1.11 + glint), 5);
            }
            for (int k = 0; k < 235; k++)
            {
                double v = Frac(Hash(k, 53) - t * (.041 + Hash(k, 12) * .063));
                double u = (Hash(k, 14) > .5 ? 1 : -1) * (.415 + .54 * Hash(k, 61)) + .047 * Sin(v * 12 + 3 * k + t);
                int i = (int)(Columns * .5 + u * dx), j = (int)(Rows * .5 + (2 * v - 1) * dy);
                if (i < 0 || i >= Columns || j < 0 || j >= Rows || depth[j * Columns + i] > 0) continue;
                double g = Sin(PI * v) * (.18 + .48 * Hash(6, k));
                Mark(i, j, ".:'|+"[k % 5], RGB(g * .34, g * .71, g));
            }
        }
    }
}
