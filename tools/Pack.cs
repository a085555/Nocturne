using System;
using System.IO;
using System.IO.Compression;
using static System.Math;

// Turn a local, silent frame sequence into a 6-bit luma field and a movable
// red ink channel. Only the optional personal build embeds this resource.
static class Pack
{
    static void Main()
    {
        const int area = 498 * 210;
        using (var source = File.OpenRead("build/frames.rgb"))
        using (var output = File.Create("build/vision.bin"))
        using (var data = new DeflateStream(output, CompressionMode.Compress))
        {
            var bytes = new byte[area * 3];
            var map = new byte[area];
            int count = 0;
            while (source.Read(bytes, 0, bytes.Length) == bytes.Length)
            {
                for (int i = 0, k = 0; i < area; i++, k += 3)
                {
                    var r = bytes[k]; var g = bytes[k + 1]; var b = bytes[k + 2];
                    bool red = r > g + 21 && r > b + 16 && r > 56;
                    map[i] = (byte)(red ? 128 + Min(126, (r - g) * 2) : ((3 * r + 5 * g + 2 * b) / 40));
                }
                data.Write(map, 0, area); count++;
            }
            if (count < 60) throw new Exception("The loop needs at least two seconds of footage.");
            Console.WriteLine("Packed " + count + " frames for the local edition.");
        }
    }
}
