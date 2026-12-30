using System;
using System.Linq;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Threading;
using static System.Math;

namespace Nocturne
{
    sealed class Options
    {
        public const int MinSize = 40, DefaultSize = 65, MaxSize = 180;
        public int Scene, Palette, Size = DefaultSize, Speed = 100;
        public bool Track = true, AutoPause = true;
        public string Display = "";
        public Options Copy() { return (Options)MemberwiseClone(); }
        public string[] Lines()
        {
            return new[]{"Scene="+Scene,"Palette="+Palette,"Size="+Size,"Speed="+Speed,
                "Cursor="+Track,"FullscreenPause="+AutoPause,"Display="+Display};
        }
        public void Read(string[] lines)
        {
            foreach (string line in lines)
            {
                int pos = line.IndexOf('=');
                if (pos < 0) continue;
                string value = line.Substring(pos + 1);
                int n; bool flag;
                bool number = int.TryParse(value, out n), boolean = bool.TryParse(value, out flag);
                switch (line.Substring(0, pos))
                {
                    case "Scene": if (number && n >= 0 && n < Studio.Names.Length) Scene = n; break;
                    case "Palette": if (number && n >= 0 && n < 7) Palette = n; break;
                    case "Size": if (number) Size = Max(MinSize, Min(MaxSize, n)); break;
                    case "Speed": if (number) Speed = Max(25, Min(200, n)); break;
                    case "Cursor": if (boolean) Track = flag; break;
                    case "FullscreenPause": if (boolean) AutoPause = flag; break;
                    case "Display": Display = value; break;
                }
            }
        }
    }
    sealed class Monitor
    {
        public Rectangle Bounds, Work;
        public string Device;
        public int Scale;
        public bool Primary;
        public static Monitor[] List()
        {
            return Screen.AllScreens.OrderByDescending(s => s.Primary).ThenBy(s => s.Bounds.Left).Select(s =>
            {
                uint dpi = 96, y;
                IntPtr target = Native.MonitorFromPoint(s.Bounds.Location, 2);
                if (Native.GetDpiForMonitor(target, 0, out dpi, out y) != 0 || dpi == 0) dpi = 96;
                return new Monitor
                {
                    Bounds = s.Bounds,
                    Device = s.DeviceName,
                    Work = s.WorkingArea,
                    Primary = s.Primary,
                    Scale = (int)Round(100 * dpi / 96.0)
                };
            }).ToArray();
        }
        public static string Signature(Monitor[] monitors)
        {
            return string.Join("|", monitors.Select(m => m.Device + m.Bounds + m.Work + m.Scale));
        }
        public override string ToString()
        {
            return (Primary ? "Main" : "Display " + Device.Replace(@"\\.\DISPLAY", "")) + "  ·  " + Bounds.Width + " × " + Bounds.Height + "  ·  " + Scale + "%";
        }
        public static Size Buffer(int w, int h)
        {
            double k = Min(1, Sqrt(8294400.0 / w / h));
            return new Size(Max(1, (int)Round(w * k)), Max(1, (int)Round(h * k)));
        }
        public static int Cell(int w, int h, int percent)
        {
            // Relative to the smaller dimension, with a safety cap on work for
            // very wide displays. Density is independent of Windows UI scale.
            double px = Max(Min(w, h) / 101.0, Sqrt(w * (double)h / 24500.0));
            return Max(4, Min(34, (int)Round(px * percent * .01)));
        }
    }
    static class Native
    {
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(Point pt, uint flags);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr display, int type, out uint x, out uint y);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern IntPtr FindWindow(string name, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string name, string title);
        [DllImport("user32.dll")] internal static extern IntPtr SendMessageTimeout(IntPtr h, int msg, IntPtr w, IntPtr l, int flags, int ms, out IntPtr result);
        [DllImport("user32.dll")] internal static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte opacity, uint flags);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint flags);
        [DllImport("user32.dll")] internal static extern bool ScreenToClient(IntPtr h, ref Point p);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h, uint command);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h, out Rect rect);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll")] internal static extern bool InvalidateRect(IntPtr h, IntPtr rect, bool erase);
        [DllImport("user32.dll")] internal static extern IntPtr BeginPaint(IntPtr h, out Paint ps);
        [DllImport("user32.dll")] internal static extern bool EndPaint(IntPtr h, ref Paint ps);
        [DllImport("gdi32.dll")]
        internal static extern int StretchDIBits(IntPtr dc, int x, int y, int w, int h, int sx, int sy, int sw, int sh,
            [In] int[] pixels, ref Header header, uint usage, uint op);
        internal delegate bool Visitor(IntPtr window, IntPtr param);
        [DllImport("user32.dll")] internal static extern bool EnumWindows(Visitor callback, IntPtr param);
        [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int l, t, r, b; }
        [StructLayout(LayoutKind.Sequential)]
        internal struct Paint
        {
            public IntPtr dc; public int erase; public Rect area; public int restore, update;
            public long reserved0, reserved1, reserved2, reserved3;
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct Header
        {
            public uint size; public int width, height; public short planes, bits;
            public uint compression, length; public int xp, yp; public uint used, important;
        }
    }
    sealed class ShellLayer
    {
        public IntPtr Program, Parent, Icons, Paper;
        public bool Raised { get { return Parent == Program; } }
        static readonly IntPtr Zero = IntPtr.Zero;
        public static ShellLayer Get()
        {
            var layer = new ShellLayer();
            var p = layer.Program = Native.FindWindow("Progman", null);
            if (p == Zero) throw new InvalidOperationException("Windows Explorer is unavailable.");
            IntPtr result;
            // Explorer uses this message to separate the wallpaper and icons.
            Native.SendMessageTimeout(p, 0x052c, new IntPtr(13), Zero, 2, 800, out result);
            Native.SendMessageTimeout(p, 0x052c, new IntPtr(13), new IntPtr(1), 2, 800, out result);
            var icons = Native.FindWindowEx(p, Zero, "SHELLDLL_DefView", null);
            var worker = Native.FindWindowEx(p, Zero, "WorkerW", null);
            if (icons != Zero && ((Native.GetWindowLong(p, -20) & 0x00200000) != 0 || worker != Zero))
            {
                layer.Icons = icons; layer.Parent = p; layer.Paper = worker;
                return layer;
            }
            Native.EnumWindows(delegate (IntPtr h, IntPtr param)
            {
                var view = Native.FindWindowEx(h, Zero, "SHELLDLL_DefView", null);
                if (view == Zero) return true;
                var host = Native.FindWindowEx(Zero, h, "WorkerW", null);
                if (host == Zero) return true;
                layer.Parent = host; layer.Icons = view; return false;
            }, Zero);
            if (layer.Parent == Zero) throw new InvalidOperationException("Explorer did not expose its wallpaper layer. The gallery is still available.");
            return layer;
        }
        public bool Valid
        {
            get
            {
                return Native.IsWindow(Program) && Native.IsWindow(Parent) && Native.IsWindow(Icons)
                  && (!Raised || Paper == Native.FindWindowEx(Program, Zero, "WorkerW", null));
            }
        }
        public bool Covered(Rectangle bounds)
        {
            var f = Native.GetForegroundWindow();
            if (f == Program || f == Icons || f == Parent || f == Paper || f == Native.GetDesktopWindow() ||
               Native.FindWindowEx(f, Zero, "SHELLDLL_DefView", null) != Zero) return false;
            Native.Rect r;
            return Native.GetWindowRect(f, out r) && r.l <= bounds.Left && r.t <= bounds.Top && r.r >= bounds.Right && r.b >= bounds.Bottom;
        }
    }

    // This window is born as a child of the wallpaper host. There is never a
    // borderless, screen-sized top-level window in front of other applications.
    sealed class Surface : NativeWindow, IDisposable
    {
        public readonly Monitor Target;
        public readonly ShellLayer Layer;
        public bool Covered, Busy;
        public int Frames;
        public Exception Error;
        readonly Motion motion = new Motion();
        readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        readonly Native.Header format;
        Canvas front, back;
        double elapsed;
        bool disposed;

        public Surface(ShellLayer layer, Monitor screen, Options options)
        {
            Layer = layer; Target = screen;
            var b = screen.Bounds;
            var sz = Monitor.Buffer(b.Width, b.Height);
            int cell = Monitor.Cell(sz.Width, sz.Height, options.Size);
            front = new Canvas(sz.Width, sz.Height, cell);
            back = new Canvas(sz.Width, sz.Height, cell);
            motion.Time = options.Scene == 15 ? .08 : 1.74;
            front.Paint(options.Scene, motion, options.Palette, 1);
            format = new Native.Header { size = 40, width = sz.Width, height = -sz.Height, planes = 1, bits = 32 };
            Point origin = b.Location;
            if (!Native.ScreenToClient(layer.Parent, ref origin)) throw new InvalidOperationException("Unable to map the display to the desktop.");
            try
            {
                CreateHandle(new CreateParams
                {
                    Caption = "Nocturne wallpaper",
                    Style = 0x44000000,
                    ExStyle = 0x080000a0 | (layer.Raised ? 0x80000 : 0),
                    Parent = layer.Parent,
                    X = origin.X,
                    Y = origin.Y,
                    Width = b.Width,
                    Height = b.Height
                });
                if (layer.Raised && !Native.SetLayeredWindowAttributes(Handle, 0, 255, 2)) throw new InvalidOperationException("Explorer declined the wallpaper layer.");
                if (!Native.SetWindowPos(Handle, layer.Raised ? layer.Icons : IntPtr.Zero, origin.X, origin.Y, b.Width, b.Height, 0x0050))
                    throw new InvalidOperationException("Could not attach behind the desktop icons.");
                Native.InvalidateRect(Handle, IntPtr.Zero, false);
            }
            catch { Dispose(); throw; }
        }
        public bool Ordered()
        {
            if (!Native.IsWindowVisible(Handle)) return false;
            if (!Layer.Raised) return true;
            for (IntPtr h = Native.GetWindow(Handle, 3); h != IntPtr.Zero; h = Native.GetWindow(h, 3))
            {
                if (h == Layer.Icons) return true;
                if (h == Layer.Paper) return false;
            }
            return false;
        }
        public void Tick(double dt, Point cursor, Options options)
        {
            if (disposed || Covered) return;
            // At high density a frame can span multiple ticks. Keep motion in real time.
            elapsed += dt;
            if (Busy) return;
            var b = Target.Bounds;
            double x = Max(-1, Min(1, 2.0 * (cursor.X - b.Left) / b.Width - 1));
            double y = Max(-1, Min(1, 2.0 * (cursor.Y - b.Top) / b.Height - 1));
            motion.Move(elapsed, options.Speed / 100.0, x, y, options.Track);
            elapsed = 0;
            Busy = true;
            Task.Run(delegate
            {
                Exception failure = null;
                try { back.Paint(options.Scene, motion, options.Palette, 1); } catch (Exception e) { failure = e; }
                if (dispatcher.HasShutdownStarted) return;
                dispatcher.BeginInvoke(new Action(delegate
                {
                    Busy = false;
                    if (disposed) return;
                    if (failure != null) { Error = failure; return; }
                    var swap = front; front = back; back = swap;
                    Native.InvalidateRect(Handle, IntPtr.Zero, false);
                }));
            });
        }
        protected override void WndProc(ref Message msg)
        {
            if (msg.Msg == 0x84) { msg.Result = new IntPtr(-1); return; }
            if (msg.Msg == 0x14) { msg.Result = new IntPtr(1); return; }
            if (msg.Msg != 0xF) { base.WndProc(ref msg); return; }
            Native.Paint paint;
            var dc = Native.BeginPaint(Handle, out paint);
            try
            {
                var h = format;
                var s = Target.Bounds;
                if (Native.StretchDIBits(dc, 0, 0, s.Width, s.Height, 0, 0, front.Width, front.Height, front.Pixels, ref h, 0, 0xcc0020) > 0) Frames++;
            }
            finally { Native.EndPaint(Handle, ref paint); }
        }
        public void Dispose()
        {
            disposed = true;
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }
}
