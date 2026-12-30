using System;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Linq;
namespace Nocturne
{
    static class Proof
    {
        [STAThread]
        static void Main(string[] args)
        {
            var displays = Monitor.List();
            Console.WriteLine(Monitor.Signature(displays));
            if (args.Length > 0 && args[0] == "--desktop") { DesktopTest(displays); return; }
            if (args.Length > 0 && args[0] == "--frames") { Movie(); return; }
            if (args.Length > 0 && args[0] == "--sizes") { Sizes(); return; }
            if (args.Length > 0 && args[0] == "--studio") { StudioTest(); return; }
            if (args.Length > 0 && args[0] == "--exercise") { Exercise(); return; }
            for (int s = 0; s < Studio.Names.Length; s++)
            {
                var v = new Canvas(1600, 900, Monitor.Cell(1600, 900, Options.DefaultSize));
                var m = new Motion { Time = 1.74 };
                v.Paint(s, m, 0, 1);
                using (var b = v.Snapshot()) b.Save("previews/scene-" + s + ".png", ImageFormat.Png);
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < 20; i++) { m.Time += .05; v.Paint(s, m, 0, 1); }
                Console.WriteLine("Scene {0} {1:F2} ms/frame", s, sw.Elapsed.TotalMilliseconds / 20);
            }
        }
        static void Movie()
        {
            const int w = 1280, h = 720;
            var pixels = new Canvas(w, h, Monitor.Cell(w, h, Options.DefaultSize));
            var bytes = new byte[w * h * 4];
            string file = Canvas.HasClip ? "previews/The-Almighty.mp4" : "previews/Nocturne.mp4";
            var start = new ProcessStartInfo("ffmpeg", "-loglevel error -y -f rawvideo -pix_fmt bgr0 -s 1280x720 -framerate 30 -i pipe:0 -an -c:v libx264 -preset fast -threads 4 -crf 17 -pix_fmt yuv420p -movflags +faststart " + file)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true
            };
            using (var proc = Process.Start(start))
            {
                using (var stream = proc.StandardInput.BaseStream)
                    for (int s = Canvas.HasClip ? 15 : 0; s < Studio.Names.Length; s++)
                    {
                        var motion = new Motion { Time = s == 0 ? 1.32 : s == 9 || s == 15 ? 0 : .2 };
                        for (int n = 0; n < (Canvas.HasClip ? 420 : 120); n++)
                        {
                            double t = n / 30.0;
                            motion.Move(1.0 / 30, 1, .75 * Math.Sin(t * 1.82), .48 * Math.Sin(t * 2.62), true);
                            pixels.Paint(s, motion, 0, 1);
                            Buffer.BlockCopy(pixels.Pixels, 0, bytes, 0, bytes.Length);
                            stream.Write(bytes, 0, bytes.Length);
                        }
                    }
                proc.WaitForExit();
                if (proc.ExitCode != 0) throw new Exception("Video encoding failed.");
            }
        }
        static void Sizes()
        {
            int[,] sizes ={{800,600},{1024,768},{1280,720},{1366,768},{1440,900},{1920,1080},{1920,1200},{2560,1440},
                {2560,1080},{3440,1440},{3840,2160},{5120,1440},{1080,1920},{1440,2560},{7680,4320}};
            for (int k = 0; k < sizes.GetLength(0); k++)
            {
                int w = sizes[k, 0], h = sizes[k, 1];
                var b = Monitor.Buffer(w, h);
                var canvas = new Canvas(b.Width, b.Height, Monitor.Cell(b.Width, b.Height, Options.DefaultSize));
                if (canvas.CellHeight >= Monitor.Cell(b.Width, b.Height, 100)) throw new Exception("Default grid did not get finer");
                Console.WriteLine("Grid {0} × {1} at {2}px",canvas.Columns,canvas.Rows,canvas.CellHeight);
                if (Math.Abs(canvas.Width / (double)canvas.Height - w / (double)h) > .006) throw new Exception("Aspect ratio error");
                for (int s = 0; s < Studio.Names.Length; s++)
                {
                    var m = new Motion { Time = 1.74, X = -.97, Y = .95 };
                    canvas.Paint(s, m, 0, 1);
                    long first = Sample(canvas);
                    if (first == 0) throw new Exception("Empty scene " + s);
                    m.Time += .52;
                    canvas.Paint(s, m, 0, 1);
                    long second = Sample(canvas);
                    if (second == first) throw new Exception("No motion for scene " + s);
                    m.X = .97; m.Y = -.95;
                    canvas.Paint(s, m, 0, 1);
                    if (Sample(canvas) == second) throw new Exception("No reaction in " + s);
                    if (w == 1080 || w == 3440) using (var snap = canvas.Snapshot()) snap.Save("build/test-" + w + "-" + s + ".png", ImageFormat.Png);
                }
                Console.WriteLine("{0} x {1} -> {2} x {3}, all {4} animated and reactive", w, h, b.Width, b.Height, Studio.Names.Length);
            }
            foreach (int size in new[] { Options.MinSize, Options.MaxSize }) for (int s = 0; s < Studio.Names.Length; s++)
            {
                var content = new Canvas(1366, 768, Monitor.Cell(1366, 768, size));
                for (int p = 0; p < 7; p++) content.Paint(s, new Motion { Time = 1.4 }, p, 1);
            }
            var preset = new Options { Scene = 7, Palette = 5, Size = Options.MinSize, Speed = 165, AutoPause = false, Track = false, Display = @"\\.\DISPLAY2" };
            var saved = new Options(); saved.Read(preset.Lines());
            if (!saved.Lines().SequenceEqual(preset.Lines())) throw new Exception("Settings did not round trip.");
            Console.WriteLine("Palette, size and preference checks passed.");
        }
        static long Sample(Canvas c)
        {
            long sum = 0;
            for (int i = 0; i < c.Pixels.Length; i += 19) sum += c.Pixels[i];
            return sum;
        }
        static void Exercise()
        {
            var app = new System.Windows.Application();
            var settings = Path.GetFullPath("build/test-session.ini");
            new Preferences { Selection = new Options { Scene = 2, Palette = 3, Speed = 135 }, Applied = new Options { Scene = 1 } }.Save(settings);
            using (var studio = new Studio(true, true, settings))
            {
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(330) };
                int step = 0;
                Action<string> click = key => studio.Get<System.Windows.Controls.Button>(key).RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                timer.Tick += delegate
                {
                    try
                    {
                        switch (step++)
                        {
                            case 0:
                                if (studio.Window.IsVisible || studio.LiveSurfaces != Monitor.List().Length)
                                    throw new Exception("Sign-in restore failed");
                                if (studio.Get<System.Windows.Controls.TextBlock>("SceneTitle").Text != Studio.Names[2]
                                    || !studio.Get<System.Windows.Controls.TextBlock>("Status").Text.Contains(Studio.Names[1])
                                    || studio.Get<System.Windows.Controls.Slider>("Speed").Value != 135)
                                    throw new Exception("Preview differs from saved state");
                                studio.Restore(); click("Apply"); break;
                            case 1:
                                if (studio.LiveSurfaces == 0) throw new Exception("Apply failed");
                                click("Close"); break;
                            case 2:
                                if (studio.Window.IsVisible || studio.LiveSurfaces == 0) throw new Exception("Hide failed");
                                studio.Restore(); break;
                            case 3:
                                var next = (System.Windows.Controls.Button)studio.Get<System.Windows.Controls.Primitives.UniformGrid>("Shelf").Children[0];
                                next.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent)); click("Apply"); break;
                            case 4: if (studio.LiveSurfaces == 0) throw new Exception("Switch failed"); click("Pause"); break;
                            case 5: click("Pause"); studio.UpdateScreens(Monitor.List().Take(1).ToArray()); break;
                            case 6:
                                if (studio.LiveSurfaces != 1) throw new Exception("Display removal failed");
                                studio.UpdateScreens(Monitor.List()); break;
                            case 7:
                                if (studio.LiveSurfaces != Monitor.List().Length) throw new Exception("Display reconnection failed");
                                click("Stop"); break;
                            case 8:
                                if (studio.LiveSurfaces != 0) throw new Exception("Stop failed");
                                click("Close"); timer.Stop(); Console.WriteLine("Apply / hide / restore / change / pause / stop / exit passed"); break;
                        }
                    }
                    catch (Exception e) { Console.WriteLine(e); Environment.ExitCode = 1; timer.Stop(); app.Shutdown(); }
                };
                timer.Start();
                app.Run(studio.Window);
            }
            var after = new Preferences(); after.Load(settings);
            if (after.Applied != null || after.Selection.Scene != 0 || after.Selection.Palette != 3) throw new Exception("Stopped wallpaper was not remembered");
            Console.WriteLine("Restored at sign-in, remembered preview and explicit stop.");
        }
        static void StudioTest()
        {
            var dir = Directory.CreateDirectory(Path.GetFullPath("build/shortcut-test"));
            var shortcut = new SignInShortcut(dir.FullName);
            shortcut.Set(true);
            if (!shortcut.Enabled) throw new Exception("Shortcut creation or target check failed.");
            shortcut.Set(false);
            if (shortcut.Enabled) throw new Exception("Shortcut removal failed.");
            Console.WriteLine("Sign-in shortcut creation, target, arguments and removal passed in test folder.");
            var app = new System.Windows.Application();
            using (var studio = new Studio(true))
            {
                var w = (System.Windows.FrameworkElement)studio.Window.Content;
                w.Measure(new System.Windows.Size(1120, 818));
                w.Arrange(new System.Windows.Rect(0, 0, 1120, 818));
                w.UpdateLayout();
                var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(1120, 818, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                bmp.Render(w);
                var writer = new System.Windows.Media.Imaging.PngBitmapEncoder();
                writer.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using (var fs = File.Create("previews/studio.png")) writer.Save(fs);
                Console.WriteLine("Studio rendered");
                var cards = studio.Get<System.Windows.Controls.Primitives.UniformGrid>("Shelf");
                if (cards.Children.Count != 10) throw new Exception("Missing scene");
                for (int i = 0; i < Studio.Names.Length; i++)
                {
                    if (i == 10) studio.Get<System.Windows.Controls.Button>("Anime").RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    var btn = (System.Windows.Controls.Button)cards.Children[i % 10];
                    btn.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    if (studio.Get<System.Windows.Controls.TextBlock>("SceneTitle").Text != Studio.Names[i]) throw new Exception("Invalid title");
                    studio.Preview(.06);
                }
                if (Canvas.HasClip)
                {
                    for (int i = 0; i < 26; i++) studio.Preview(.085);
                    w.UpdateLayout();
                    var final = new System.Windows.Media.Imaging.RenderTargetBitmap(1120, 818, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                    final.Render(w);
                    var photo = new System.Windows.Media.Imaging.PngBitmapEncoder();
                    photo.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(final));
                    using (var fs = File.Create("previews/personal.png")) photo.Save(fs);
                }
                foreach (string item in new[] { "Size", "Speed" }) studio.Get<System.Windows.Controls.Slider>(item).Value = 135;
                foreach (string item in new[] { "Pause", "Pause", "Reset" }) studio.Get<System.Windows.Controls.Button>(item).RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                var sizeSlider = studio.Get<System.Windows.Controls.Slider>("Size");
                if (sizeSlider.Value != Options.DefaultSize || sizeSlider.Minimum != Options.MinSize ||
                    sizeSlider.Maximum != Options.MaxSize || studio.Get<System.Windows.Controls.Slider>("Speed").Value != 100)
                    throw new Exception("Reset or character size range failed");
                Console.WriteLine("Gallery / motion / reset passed");
            }
            app.Shutdown();
        }
        static void DesktopTest(Monitor[] displays)
        {
            var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            var surfaces = new System.Collections.Generic.List<Surface>();
            var opt = new Options();
            try
            {
                var layer = ShellLayer.Get();
                Console.WriteLine("Raised -> " + layer.Raised);
                foreach (var screen in displays) surfaces.Add(new Surface(layer, screen, opt));
                int n = 0;
                var frame = new System.Windows.Threading.DispatcherFrame();
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(36) };
                timer.Tick += delegate
                {
                    System.Drawing.Point point;
                    Native.GetCursorPos(out point);
                    foreach (var s in surfaces) s.Tick(.036, point, opt);
                    if (++n > 30) { timer.Stop(); frame.Continue = false; }
                };
                timer.Start();
                System.Windows.Threading.Dispatcher.PushFrame(frame);
                foreach (var s in surfaces)
                {
                    Native.Rect rect; Native.GetWindowRect(s.Handle, out rect);
                    var r = System.Drawing.Rectangle.FromLTRB(rect.l, rect.t, rect.r, rect.b);
                    Console.WriteLine("{0} | {1} | Ordered -> {2} | Frames -> {3}", s.Target, r, s.Ordered(), s.Frames);
                    if (s.Error != null) throw s.Error;
                    if (!s.Ordered() || s.Frames < 2 || r != s.Target.Bounds) Environment.ExitCode = 2;
                }
            }
            finally { foreach (var s in surfaces) s.Dispose(); }
        }
    }
}
