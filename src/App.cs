using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Interop;
using Forms = System.Windows.Forms;
using static System.Math;
[assembly: AssemblyTitle("Nocturne")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyProduct("Nocturne")]
[assembly: AssemblyDescription("Animated ASCII wallpapers for Windows")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace Nocturne
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            bool first;
            using (var signal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, @"Local\Nocturne-Desktop-1", out first))
            {
                if (!first) { signal.Set(); return; }
                try
                {
                    var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                    using (var studio = new Studio(false, args.Contains("--sign-in")))
                    {
                        var handle = System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,
                          (o, b) => app.Dispatcher.BeginInvoke(new Action(studio.Restore)), null, -1, false);
                        app.Run(studio.Window);
                        handle.Unregister(null);
                    }
                }
                catch (Exception e) { MessageBox.Show(e.GetBaseException().Message, "Nocturne", MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
        }
    }
    sealed class Studio : IDisposable
    {
        internal static readonly string[] Names = new[]{"Crimson Eye","Event Horizon","Revenant","Undertow","Ember Moth","Cassini","Double Helix","Velvet Bloom","Night Storm","Liquid Chrome",
            "Oni Fracture","Spirit Blade","Scarlet Moon","Chakra Pulse","Sakura Shrine","The Almighty"}.Take(Canvas.HasClip ? 16 : 15).ToArray();
        static readonly string[] Descriptions ={
            "Move your cursor to guide the gaze.","Bend the orbit with your cursor.","Turn the skull toward your cursor.",
            "Guide the drifting jellyfish.","Move to stir the wings.","Tilt the planet and its rings.",
            "Twist the strands with your cursor.","Tilt the petals as they open.","Steer the rain across the peaks.","Spin the knot in 3D.",
            "Draw the mask apart with a flick.","Sweep the sword through the spirit wind.","Move through the rooftops at dusk.",
            "Guide the energy in your palm.","Steer the falling petals.","Draw the gaze of every eye."};
        static readonly string[] Palettes = { "Original", "Crimson", "Amber", "Ice", "Ultraviolet", "Silver", "Mint" };
        static readonly string[] Colors = { "#FFFFFF", "#FF394C", "#FFAE48", "#50DFFF", "#BB93FF", "#E9EBEF", "#56FFAE" };
        readonly string settings = Path.ChangeExtension(Assembly.GetExecutingAssembly().Location, ".ini");
        readonly SignInShortcut shortcut = new SignInShortcut(Environment.GetFolderPath(Environment.SpecialFolder.Startup));
        double saveAfter = double.PositiveInfinity;
        bool remember;
        readonly bool test;
        public readonly Window Window;
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch time = Stopwatch.StartNew();
        readonly List<Border> labels = new List<Border>();
        readonly List<Button> cards = new List<Button>();
        bool animePage;
        readonly List<System.Windows.Shapes.Ellipse> colors = new List<System.Windows.Shapes.Ellipse>();
        readonly Motion gaze = new Motion { Time = 1.74 };
        readonly List<Surface> walls = new List<Surface>();
        readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
        readonly Forms.ContextMenuStrip trayMenu = new Forms.ContextMenuStrip();
        readonly Options draft = new Options();
        Options active;
        internal int LiveSurfaces { get { return walls.Count(w => w.Frames > 0 && w.Ordered()); } }
        Monitor[] screens;
        string screenState;
        Window big;
        Image bigImage;
        bool loaded, paused, exit, dirty = true;
        double last, check, screenCheck;
        Canvas scene;
        WriteableBitmap frame;
        static SolidColorBrush ColorOf(string hex) { return (SolidColorBrush)new BrushConverter().ConvertFromString(hex); }
        internal T Get<T>(string name) where T : FrameworkElement { return (T)Window.FindName(name); }
        Button Btn(string n) { return Get<Button>(n); }
        TextBlock Text(string n) { return Get<TextBlock>(n); }
        CheckBox Check(string n) { return Get<CheckBox>(n); }
        public Studio(bool testing, bool login = false, string testSettings = null)
        {
            test = testing;
            if (test && testSettings != null) settings = testSettings;
            var saved = new Preferences();
            if (!test && Canvas.HasClip) saved.Selection.Scene = 15;
            using (var xml = Assembly.GetExecutingAssembly().GetManifestResourceStream("Studio.xaml"))
                Window = (Window)XamlReader.Load(xml);
            if (!test || testSettings != null) try { saved.Load(settings); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            draft = saved.Selection;
            Check("Startup").Click += delegate
            {
                try
                {
                    if (test) return;
                    shortcut.Set(Check("Startup").IsChecked == true);
                    Check("Startup").IsChecked = shortcut.Enabled;
                    Save();
                }
                catch (Exception e)
                {
                    Check("Startup").IsChecked = Check("Startup").IsChecked != true;
                    MessageBox.Show(Window, e.GetBaseException().Message, "Could not change Windows startup", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            if (!test) try { Check("Startup").IsChecked = shortcut.Enabled; }
                catch (Exception) { Check("Startup").IsEnabled = false; Check("Startup").ToolTip = "The Windows Startup shortcut is unavailable."; }
            screens = Monitor.List(); screenState = Monitor.Signature(screens);
            Fit(screens[0]);
            if (draft.Display != "" && !screens.Any(s => s.Device == draft.Display)) draft.Display = "";
            Window.SourceInitialized += delegate
            {
                Window.Icon = Imaging.CreateBitmapSourceFromHIcon(tray.Icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                var src = (HwndSource)PresentationSource.FromVisual(Window);
                src.AddHook(Events);
            };
            Get<Grid>("Header").MouseLeftButtonDown += (sender, e) => { if (e.LeftButton == MouseButtonState.Pressed) Window.DragMove(); };
            Window.Closing += (sender, e) =>
            {
                if (!exit && active != null) { e.Cancel = true; Window.Hide(); }
                else exit = true;
            };
            Window.PreviewKeyDown += Keyboard;
            Btn("Close").Click += delegate { if (active != null) Window.Hide(); else Window.Close(); };
            Btn("Minimize").Click += delegate { Window.WindowState = WindowState.Minimized; };
            Btn("Expand").Click += delegate { FullPreview(); };
            Btn("Pause").Click += delegate { Pause(); };
            Btn("Apply").Click += delegate { Apply(draft); };
            Btn("Stop").Click += delegate { Stop(); Save(); };
            Btn("Reset").Click += delegate
            {
                draft.Palette = 0; draft.Speed = 100; draft.Size = Options.DefaultSize; draft.Track = draft.AutoPause = true;
                Sync();
            };
            Btn("Display").Click += delegate { ChooseDisplay(); };
            var sizeSlider = Get<Slider>("Size");
            sizeSlider.Minimum = Options.MinSize;
            sizeSlider.Maximum = Options.MaxSize;
            foreach (string name in new[] { "Size", "Speed" }) Get<Slider>(name).ValueChanged += delegate { Change(); };
            foreach (string name in new[] { "Track", "AutoPause" }) Check(name).Click += delegate { Change(); };
            BuildShelf();
            Btn("Anime").Content = "Anime   " + (Names.Length - 10);
            Btn("Originals").Click += delegate { Page(false); };
            Btn("Anime").Click += delegate { Page(true); };
            Page(draft.Scene >= 10);
            if (draft.Scene == 15) gaze.Time = .08;
            BuildSwatches();
            SetupTray();
            Sync();
            if (saved.Paused) Pause();
            Preview(0);
            remember = !test || testSettings != null;
            if (saved.Applied != null)
            {
                if (login) { Window.ShowActivated = false; Window.WindowState = WindowState.Minimized; }
                Window.Loaded += delegate
                {
                    if (saved.Applied.Display != "" && !screens.Any(s => s.Device == saved.Applied.Display))
                    {
                        Restore(); Text("Status").Text = "Saved display unavailable  ·  Choose a display";
                        return;
                    }
                    Apply(saved.Applied);
                    if (login && active != null) Window.Hide();
                    else if (login) Restore();
                };
            }
            timer.Interval = TimeSpan.FromMilliseconds(31);
            timer.Tick += Tick;
            if (!test) timer.Start();
            else Window.Loaded += delegate { timer.Start(); };
        }

        void Fit(Monitor m)
        {
            double scale = Min(1, Min((m.Work.Width * 100.0 / m.Scale - 16) / 1120, (m.Work.Height * 100.0 / m.Scale - 16) / 818));
            scale = Max(.2, scale);
            Window.Width = Round(1120 * scale); Window.Height = Round(818 * scale);
        }
        IntPtr Events(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x7e || msg == 0x2e0)
            {
                screenState = "";
                Window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    var id = Forms.Screen.FromHandle(h).DeviceName;
                    var displays = Monitor.List();
                    Fit(displays.FirstOrDefault(s => s.Device == id) ?? displays[0]);
                }));
            }
            if (msg == 0x11 || msg == 0x16) exit = true;
            return IntPtr.Zero;
        }
        void BuildShelf()
        {
            var photo = new Canvas(664, 374, 5);
            for (int i = 0; i < Names.Length; i++)
            {
                int index = i;
                bool wide = i >= 10 && Canvas.HasClip;
                bool tall = i >= 10 && !Canvas.HasClip;
                int width = wide ? 344 : 200, height = tall ? 268 : 126;
                if (i == 10) photo = tall ? new Canvas(560, 656, 6) : new Canvas(812, 328, 5);
                photo.Paint(i, new Motion { Time = i == 9 ? .24 : 1.74 }, 0, 1);
                var image = BitmapSource.Create(photo.Width, photo.Height, 96, 96, PixelFormats.Bgr32, null, photo.Pixels, photo.Width * 4);
                image.Freeze();
                var grid = new Grid { Width = width, Height = height };
                var still = new Image { Source = image, Height = height - 32, Width = width, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top };
                RenderOptions.SetBitmapScalingMode(still, BitmapScalingMode.HighQuality);
                var bg = new Border
                {
                    Height = height - 32,
                    Width = width,
                    VerticalAlignment = VerticalAlignment.Top,
                    Background = Brushes.Black,
                    Child = still,
                    Clip = new RectangleGeometry(new Rect(0, 0, width, height - 32), 8, 8)
                };
                grid.Children.Add(bg);
                grid.Children.Add(new TextBlock
                {
                    Text = Names[i],
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(11, 0, 0, 7),
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 13.7
                });
                grid.Children.Add(new TextBlock
                {
                    Text = (i + 1).ToString("00"),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Foreground = ColorOf("#9594A3"),
                    FontFamily = new FontFamily("Consolas"),
                    Margin = new Thickness(0, 0, 10, 8),
                    FontSize = 12
                });
                var outline = new Border { Child = grid, BorderThickness = new Thickness(1.6), CornerRadius = new CornerRadius(9) };
                labels.Add(outline);
                var button = new Button { Content = outline, Width = width + 4, Height = height + 4, Background = ColorOf("#1D1D24"), ToolTip = Names[i] };
                System.Windows.Automation.AutomationProperties.SetName(button, Names[i]);
                button.Click += delegate { Select(index); };
                cards.Add(button);
            }
        }
        void Page(bool anime)
        {
            animePage = anime;
            var shelf = Get<UniformGrid>("Shelf"); shelf.Children.Clear();
            shelf.Rows = anime && !Canvas.HasClip ? 1 : 2; shelf.Columns = anime && Canvas.HasClip ? 3 : 5;
            for (int i = 0; i < cards.Count; i++) if ((i >= 10) == anime) shelf.Children.Add(cards[i]);
            Btn("Originals").Background = anime ? Brushes.Transparent : ColorOf("#36353F");
            Btn("Anime").Background = anime ? ColorOf("#36353F") : Brushes.Transparent;
            Btn("Anime").Foreground = ColorOf(anime ? "#FFFFFF" : "#BCBBCB");
            Btn("Originals").Foreground = ColorOf(anime ? "#BCBBCB" : "#FFFFFF");
        }
        void BuildSwatches()
        {
            for (int i = 0; i < Colors.Length; i++)
            {
                int index = i;
                var outer = new System.Windows.Shapes.Ellipse { Width = 26, Height = 26, StrokeThickness = 1.5 };
                var inner = new System.Windows.Shapes.Ellipse { Width = 18, Height = 18, Fill = ColorOf(Colors[i]) };
                if (i == 0)
                {
                    var fill = new LinearGradientBrush { StartPoint = new Point(0, 1), EndPoint = new Point(1, 0) };
                    fill.GradientStops.Add(new GradientStop(ColorOf("#FF7766").Color, 0));
                    fill.GradientStops.Add(new GradientStop(ColorOf("#CC84FF").Color, .5));
                    fill.GradientStops.Add(new GradientStop(ColorOf("#6AFAFF").Color, 1));
                    inner.Fill = fill;
                }
                var grid = new Grid();
                grid.Children.Add(outer); grid.Children.Add(inner); colors.Add(outer);
                var b = new Button { Content = grid, Width = 30, Height = 30, ToolTip = Palettes[i] };
                System.Windows.Automation.AutomationProperties.SetName(b, Palettes[i]);
                b.Click += delegate { draft.Palette = index; Sync(); };
                Get<StackPanel>("Swatches").Children.Add(b);
            }
        }
        void Select(int i)
        {
            draft.Scene = i; gaze.Time = i == 9 ? .24 : i == 15 ? .08 : 1.74;
            if ((i >= 10) != animePage) Page(i >= 10);
            Sync();
        }
        void Change()
        {
            if (!loaded) return;
            draft.Speed = (int)Get<Slider>("Speed").Value;
            draft.Size = (int)Get<Slider>("Size").Value;
            draft.Track = Check("Track").IsChecked == true;
            draft.AutoPause = Check("AutoPause").IsChecked == true;
            if (!draft.Track) { gaze.X = gaze.Y = gaze.Activity = 0; }
            Text("SizeText").Text = draft.Size + "%";
            Text("SpeedText").Text = (draft.Speed / 100.0).ToString("0.##") + "×";
            dirty = true;
            if (remember) saveAfter = time.Elapsed.TotalSeconds + .4;
        }
        void Save()
        {
            if (!remember) return;
            saveAfter = double.PositiveInfinity;
            try { new Preferences { Selection = draft, Applied = active, Paused = paused }.Save(settings); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { Text("Status").Text = "Preferences could not be saved  ·  Check the app folder"; }
        }
        void Sync()
        {
            loaded = false;
            Get<Slider>("Size").Value = draft.Size; Get<Slider>("Speed").Value = draft.Speed;
            Check("Track").IsChecked = draft.Track; Check("AutoPause").IsChecked = draft.AutoPause;
            Text("SceneTitle").Text = Names[draft.Scene];
            Text("Subtitle").Text = Descriptions[draft.Scene];
            for (int i = 0; i < labels.Count; i++) labels[i].BorderBrush = ColorOf(i == draft.Scene ? "#FF6373" : "#303037");
            for (int i = 0; i < colors.Count; i++) colors[i].Stroke = i == draft.Palette ? Brushes.White : Brushes.Transparent;
            var target = screens.FirstOrDefault(s => s.Device == draft.Display);
            Text("DisplayText").Text = target != null ? target.ToString() : screens.Length == 1 ? screens[0].ToString() : "All displays  ·  " + screens.Length + " connected";
            loaded = true;
            Change();
        }
        void ChooseDisplay()
        {
            var menu = new ContextMenu { PlacementTarget = Btn("Display"), Placement = PlacementMode.Bottom, MinWidth = 295 };
            Action<string, string> add = (text, id) =>
            {
                var item = new MenuItem { Header = text, IsCheckable = true, IsChecked = draft.Display == id, Padding = new Thickness(8, 6, 8, 6) };
                item.Click += delegate { draft.Display = id; Sync(); };
                menu.Items.Add(item);
            };
            add("All displays", "");
            foreach (var s in screens) add(s.ToString(), s.Device);
            menu.IsOpen = true;
        }
        void FullPreview()
        {
            if (big != null) { big.Close(); return; }
            var id = Forms.Screen.FromHandle(new WindowInteropHelper(Window).Handle).DeviceName;
            var monitor = screens.FirstOrDefault(s => s.Device == id) ?? screens[0];
            bigImage = new Image { Stretch = Stretch.Uniform };
            big = new Window
            {
                Owner = Window,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                Background = Brushes.Black,
                Content = bigImage,
                Title = "Nocturne preview"
            };
            big.PreviewKeyDown += Keyboard;
            big.MouseLeftButtonDown += delegate { big.Close(); };
            big.Closed += delegate { big = null; bigImage = null; dirty = true; };
            var pos = monitor.Bounds;
            big.SourceInitialized += delegate
            {
                Native.SetWindowPos(new WindowInteropHelper(big).Handle, IntPtr.Zero, pos.X, pos.Y, pos.Width, pos.Height, 0);
            };
            big.Show(); dirty = true;
        }
        void Keyboard(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F11) { FullPreview(); e.Handled = true; }
            else if (e.Key == Key.Escape && big != null) { big.Close(); e.Handled = true; }
            else if (e.Key == Key.Space && big != null) { Pause(); e.Handled = true; }
            else if (e.Key >= Key.D0 && e.Key <= Key.D9)
            { int i = ((int)e.Key - (int)Key.D0 + 9) % 10 + (animePage ? 10 : 0); if (i < Names.Length) Select(i); e.Handled = true; }
        }
        internal void Preview(double dt)
        {
            if (paused && !dirty) return;
            FrameworkElement area = big != null ? (FrameworkElement)bigImage : Get<Grid>("Stage");
            var p = Mouse.GetPosition(area);
            double x = 0, y = 0;
            if (area.IsMouseOver && area.ActualWidth > 0 && area.ActualHeight > 0)
            { x = 2 * p.X / area.ActualWidth - 1; y = 2 * p.Y / area.ActualHeight - 1; }
            if (!paused) gaze.Move(dt, draft.Speed / 100.0, x, y, draft.Track);
            // Keep the preview grid close to a 1080p desktop, even on the fine end of the slider.
            int w = 1600, h = 900;
            if (big != null)
            {
                var b = Forms.Screen.FromHandle(new WindowInteropHelper(big).Handle).Bounds;
                var size = Monitor.Buffer(b.Width, b.Height);
                w = size.Width; h = size.Height;
            }
            int cell = Monitor.Cell(w, h, draft.Size);
            if (scene == null || scene.Width != w || scene.Height != h || scene.CellHeight != cell)
            {
                scene = new Canvas(w, h, cell);
                frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
            }
            scene.Paint(draft.Scene, gaze, draft.Palette, 1);
            frame.WritePixels(new Int32Rect(0, 0, w, h), scene.Pixels, w * 4, 0);
            if (big != null) bigImage.Source = frame;
            else Get<Image>("Preview").Source = frame;
            dirty = false;
        }
        void Pause()
        {
            paused = !paused;
            Btn("Pause").Content = paused ? "\uE768" : "\uE769";
            Btn("Pause").ToolTip = paused ? "Resume motion" : "Pause motion";
            Text("LiveLabel").Text = paused ? "PAUSED" : "LIVE PREVIEW";
            Get<System.Windows.Shapes.Ellipse>("LiveDot").Fill = paused ? Brushes.Silver : ColorOf("#FF6373");
            Save();
        }
        void Apply(Options options)
        {
            var next = options.Copy();
            var pending = new List<Surface>();
            try
            {
                var layer = ShellLayer.Get();
                foreach (var s in screens.Where(s => next.Display == "" || s.Device == next.Display))
                    pending.Add(new Surface(layer, s, next));
                if (pending.Count == 0) throw new InvalidOperationException("The selected display is no longer connected.");
            }
            catch (Exception e)
            {
                foreach (var s in pending) s.Dispose();
                Stop(); Restore();
                Text("Status").Text = "Could not apply";
                MessageBox.Show(Window, e.Message, "Nocturne", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            Stop();
            active = next;
            walls.AddRange(pending);
            Btn("Stop").Visibility = Visibility.Visible;
            Btn("Close").ToolTip = "Hide in system tray";
            Text("Status").Text = "On desktop  /  " + Names[next.Scene] + "  ·  Close to tray";
            tray.Text = "Nocturne — " + Names[next.Scene];
            tray.Visible = true;
            Save();
        }
        void Stop()
        {
            foreach (var s in walls) s.Dispose();
            walls.Clear(); active = null;
            tray.Visible = false;
            Btn("Stop").Visibility = Visibility.Collapsed; Btn("Close").ToolTip = "Close";
            Text("Status").Text = "ASCII wallpapers";
        }
        void SetupTray()
        {
            tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            tray.MouseClick += (sender, e) => { if (e.Button == Forms.MouseButtons.Left) Restore(); };
            tray.ContextMenuStrip = trayMenu;
            trayMenu.Items.Add("Open Nocturne", null, delegate { Restore(); });
            var scenes = new Forms.ToolStripMenuItem("Change scene");
            for (int i = 0; i < Names.Length; i++)
            {
                int index = i;
                scenes.DropDownItems.Add(Names[i], null, delegate
                {
                    if (active == null) return;
                    var opt = active.Copy(); opt.Scene = index;
                    Select(index); Apply(opt);
                });
            }
            trayMenu.Items.Add(scenes);
            var pauseItem = trayMenu.Items.Add("Pause motion", null, delegate { Pause(); });
            trayMenu.Opening += delegate
            {
                pauseItem.Text = paused ? "Resume motion" : "Pause motion";
                for (int i = 0; i < Names.Length; i++) ((Forms.ToolStripMenuItem)scenes.DropDownItems[i]).Checked = active != null && active.Scene == i;
            };
            trayMenu.Items.Add("Stop wallpaper", null, delegate { Stop(); Save(); Restore(); });
            trayMenu.Items.Add(new Forms.ToolStripSeparator());
            trayMenu.Items.Add("Exit Nocturne", null, delegate { exit = true; Window.Close(); });
        }
        public void Restore()
        {
            if (exit) return;
            Window.ShowActivated = true; Window.Show(); Window.WindowState = WindowState.Normal; Window.Activate(); dirty = true;
        }
        internal void UpdateScreens(Monitor[] list)
        {
            screens = list; screenState = Monitor.Signature(list);
            if (draft.Display != "" && !list.Any(s => draft.Display == s.Device)) draft.Display = "";
            Sync();
            if (active != null && active.Display != "" && !list.Any(s => s.Device == active.Display))
            {
                Stop(); Restore(); Text("Status").Text = "Display disconnected  ·  Choose another display";
            }
            else if (active != null) Apply(active);
        }
        void Tick(object sender, EventArgs e)
        {
            double now = time.Elapsed.TotalSeconds, dt = Min(.1, now - last);
            last = now;
            if (now >= saveAfter) Save();
            if (now >= screenCheck)
            {
                screenCheck = now + 1.65;
                var list = Monitor.List();
                string signature = Monitor.Signature(list);
                if (screenState != signature) UpdateScreens(list);
                else if (walls.Any(s => s.Error != null))
                {
                    Stop(); Restore(); Text("Status").Text = "Rendering stopped  ·  Try a larger character size";
                }
                else if (walls.Any(s => !s.Layer.Valid || !s.Ordered())) Apply(active);
            }
            if (now >= check)
            {
                check = now + .5;
                foreach (var s in walls) s.Covered = active.AutoPause && s.Layer.Covered(s.Target.Bounds);
            }
            bool show = Window.IsVisible && Window.WindowState != WindowState.Minimized;
            if (!paused && walls.Count > 0)
            {
                System.Drawing.Point cursor; Native.GetCursorPos(out cursor);
                foreach (var s in walls) s.Tick(dt, cursor, active);
            }
            if (show) Preview(dt);
            int delay = paused || (!show && walls.All(s => s.Covered)) ? 215 : 31;
            if (timer.Interval.TotalMilliseconds != delay) timer.Interval = TimeSpan.FromMilliseconds(delay);
        }
        public void Dispose()
        {
            timer.Stop(); if (!double.IsPositiveInfinity(saveAfter)) Save(); Stop(); trayMenu.Dispose();
            var icon = tray.Icon; tray.Dispose(); if (icon != null) icon.Dispose();
        }
    }
}
