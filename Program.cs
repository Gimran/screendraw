using System;
using System.Collections.Generic;
using GdiFormat = System.Drawing.Imaging.PixelFormat;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace ScreenDraw;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (AppUpdates.TryInstall(args)) return;
        using var mutex = new Mutex(true, "ScreenDraw.SingleInstance", out bool first);
        if (!first && args.Contains("--restarted"))
        {
            try { first = mutex.WaitOne(8000); } catch (AbandonedMutexException) { first = true; }
        }
        string[] files;
        try { files = ImageInput.Paths(args); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "ScreenDraw"); return; }
        if (!first)
        {
            if (files.Length > 0 && !InstanceFiles.Send(InstanceFiles.Name, files).GetAwaiter().GetResult())
                MessageBox.Show(Loc.T("Не удалось передать файл в ScreenDraw. Повторите открытие."), "ScreenDraw", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        CrashLog.Install();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown, ThemeMode = ThemeMode.Dark };
        Controller ctl;
        try { ctl = new Controller(app); }
        catch (Exception ex)
        {
            // e.g. the shell is not ready yet right after logon: log it and try once more a few seconds later
            CrashLog.Write("Startup failed", ex, true);
            if (!args.Contains("--retried"))
            {
                Thread.Sleep(4000);
                try
                {
                    var retry = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!);
                    foreach (string arg in args) retry.ArgumentList.Add(arg);
                    if (!args.Contains("--restarted")) retry.ArgumentList.Add("--restarted");
                    retry.ArgumentList.Add("--retried");
                    System.Diagnostics.Process.Start(retry);
                }
                catch { }
            }
            return;
        }
        using var incomingFiles = new InstanceFiles(InstanceFiles.Name,
            paths => app.Dispatcher.BeginInvoke(new Action(() => ImageDocuments.Open(paths, ctl.Settings))));
        if (!args.Any(a => a.StartsWith("--test-", StringComparison.Ordinal)))
        {
            try { ShellIntegration.Register(); }
            catch (Exception ex) { CrashLog.Write("Open With registration failed", ex); }
        }
        if (files.Length > 0) app.Dispatcher.BeginInvoke(new Action(() => ImageDocuments.Open(files, ctl.Settings)));
        // an error in some event handler must not kill the tray app: log it and carry on
        app.DispatcherUnhandledException += (_, e) =>
        {
            CrashLog.Write("UI thread exception", e.Exception);
            e.Handled = true;
            ctl.ReportError(e.Exception.Message);
        };
        app.SessionEnding += (_, e) => CrashLog.Write("Session ending: " + e.ReasonSessionEnding, null);
        if (args.Contains("--now")) app.Dispatcher.BeginInvoke(ctl.Capture);
        if (args.Contains("--test-crash")) app.Dispatcher.BeginInvoke(new Action(() => throw new InvalidOperationException("test exception (--test-crash)")));
        int ii = Array.IndexOf(args, "--test-image");   // debug: open an image file, enable background removal, optionally save to SCREENDRAW_TEST_OUT
        if (ii >= 0) app.Dispatcher.BeginInvoke(() => ctl.TestImage(args[ii + 1]));
        int ti = Array.IndexOf(args, "--test-rect");   // debug: skip selection, grab x,y,w,h and add sample marks
        if (ti >= 0) { var n = args[ti + 1].Split(',').Select(int.Parse).ToArray(); app.Dispatcher.BeginInvoke(() => ctl.TestRect(n[0], n[1], n[2], n[3])); }
        int qi = Array.IndexOf(args, "--quit-after");   // debug: shut down cleanly after N seconds (reproduces the exit path)
        if (qi >= 0)
        {
            var qt = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(double.Parse(args[qi + 1], System.Globalization.CultureInfo.InvariantCulture)) };
            qt.Tick += (_, _) => app.Shutdown();
            qt.Start();
        }
        app.Dispatcher.BeginInvoke(new Action(() => AppUpdates.SignalReady(args)));
        try { app.Run(); }
        finally
        {
            try { ctl.Dispose(); } catch (Exception ex) { CrashLog.Write("Dispose failed", ex); }
        }
    }
}

sealed class Controller : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    const int HotkeyId = 0x5D01, WM_HOTKEY = 0x0312;
    const uint MOD_NOREPEAT = 0x4000;

    readonly Application app;
    readonly Config cfg = Config.Load();
    public Config Settings => cfg;
    readonly Forms.NotifyIcon tray;
    readonly HwndSource msgWindow;
    readonly List<SelectionWindow> overlays = new();
    bool hotkeyOk;
    bool checkingUpdates;

    public Controller(Application app)
    {
        this.app = app;
        Loc.Init(Environment.GetEnvironmentVariable("SCREENDRAW_TEST_LANG") ?? cfg.Language);
        msgWindow = new HwndSource(new HwndSourceParameters("ScreenDrawHotkey") { ParentWindow = new IntPtr(-3), Width = 0, Height = 0 });
        msgWindow.AddHook(WndProc);

        var menu = TrayMenuTheme.CreateMenu();
        menu.Items.Add(Loc.T("Сделать скриншот"), null, (_, _) => Capture());
        menu.Items.Add(Loc.T("Открыть файл…"), null, (_, _) => ImageDocuments.Choose(cfg));
        var recentItems = new List<Forms.ToolStripItem>();
        menu.Opening += (_, _) => PopulateRecentScreenshots(menu, recentItems);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(Loc.T("Настройки…"), null, (_, _) => ShowSettings());
        menu.Items.Add(Loc.T("Проверить обновления…"), null, async (_, _) => await CheckForUpdates());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(Loc.T("Выход"), null, (_, _) => app.Shutdown());
        tray = new Forms.NotifyIcon { Icon = MakeIcon(), ContextMenuStrip = menu, Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Capture(); };

        ApplyHotkey();
    }

    void PopulateRecentScreenshots(Forms.ContextMenuStrip menu, List<Forms.ToolStripItem> previous)
    {
        menu.SuspendLayout();
        try
        {
            foreach (var item in previous) item.Dispose();
            previous.Clear();
            var paths = (cfg.RecentScreenshots ?? Array.Empty<string>()).Where(System.IO.File.Exists).ToArray();
            if (paths.Length == 0) return;

            void Add(Forms.ToolStripItem item)
            {
                menu.Items.Insert(2 + previous.Count, item);
                previous.Add(item);
            }

            Add(new Forms.ToolStripSeparator());
            Add(new Forms.ToolStripLabel(Loc.T("Последние снимки")));
            foreach (var path in paths.Take(3)) Add(CreateRecentEntry(path, menu));

            if (paths.Length > 3)
            {
                var more = new Forms.ToolStripMenuItem(Loc.T("Показать ещё"));
                var gallery = new Forms.ToolStripDropDown
                {
                    LayoutStyle = Forms.ToolStripLayoutStyle.Table, Padding = new Forms.Padding(6),
                    ShowItemToolTips = true
                };
                TrayMenuTheme.Apply(gallery);
                var layout = (Forms.TableLayoutSettings)gallery.LayoutSettings!;
                layout.ColumnCount = 3;
                layout.GrowStyle = Forms.TableLayoutPanelGrowStyle.AddRows;
                more.DropDown = gallery;
                gallery.Items.Add(new Forms.ToolStripLabel(Loc.T("Последние снимки")));
                more.DropDownOpening += (_, _) =>
                {
                    if (gallery.Items[0] is not Forms.ToolStripLabel) return;
                    gallery.SuspendLayout();
                    try
                    {
                        gallery.Items[0].Dispose();
                        foreach (var path in paths.Skip(3)) gallery.Items.Add(CreateRecentEntry(path, menu));
                    }
                    finally { gallery.ResumeLayout(); }
                };
                more.Disposed += (_, _) => gallery.Dispose();
                Add(more);
            }
        }
        finally { menu.ResumeLayout(); }
    }

    Forms.ToolStripSplitButton CreateRecentEntry(string path, Forms.ContextMenuStrip trayMenu)
    {
        string name = System.IO.Path.GetFileName(path);
        var preview = RecentPreview.Load(path);
        var entry = new Forms.ToolStripSplitButton
        {
            AccessibleName = name,
            ToolTipText = path,
            Image = preview,
            ImageScaling = Forms.ToolStripItemImageScaling.None,
            DisplayStyle = preview == null ? Forms.ToolStripItemDisplayStyle.Text : Forms.ToolStripItemDisplayStyle.Image,
            Text = preview == null ? name.Replace("&", "&&") : "",
            AutoSize = false,
            Size = new Drawing.Size(136, 74),
            Margin = new Forms.Padding(2)
        };
        entry.ButtonClick += (_, _) =>
        {
            (entry.Owner as Forms.ToolStripDropDown)?.Close();
            trayMenu.Close();
            ImageDocuments.Open(new[] { path }, cfg);
        };
        var actions = TrayMenuTheme.CreateMenu();
        entry.DropDown = actions;
        entry.Disposed += (_, _) =>
        {
            actions.Dispose();
            preview?.Dispose();
        };
        actions.Items.Add(Loc.T("Открыть в редакторе"), null, (_, _) => ImageDocuments.Open(new[] { path }, cfg));
        actions.Items.Add(Loc.T("Копировать путь"), null, (_, _) => RunRecentAction(() => Clipboard.SetText(path)));
        actions.Items.Add(Loc.T("Показать в папке"), null, (_, _) => RunRecentAction(() =>
        {
            var explorer = new System.Diagnostics.ProcessStartInfo("explorer.exe");
            explorer.Arguments = "/select,\"" + path + "\"";
            using var process = System.Diagnostics.Process.Start(explorer);
        }));
        return entry;
    }

    async System.Threading.Tasks.Task CheckForUpdates()
    {
        if (checkingUpdates) return;
        checkingUpdates = true;
        try
        {
            var release = await AppUpdates.Check();
            if (release == null)
            {
                MessageBox.Show(Loc.F("Установлена актуальная версия ScreenDraw ({0}).", AppUpdates.CurrentVersion), "ScreenDraw");
                return;
            }
            if (app.Windows.Count > 0)
            {
                MessageBox.Show(Loc.T("Закройте окна ScreenDraw перед обновлением."), "ScreenDraw");
                return;
            }
            if (MessageBox.Show(Loc.F("Доступна версия {0}. Скачать, установить и перезапустить ScreenDraw?", release.Version),
                    "ScreenDraw", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            string package = await AppUpdates.Download(release);
            try
            {
                if (app.Windows.Count > 0)
                {
                    MessageBox.Show(Loc.T("Закройте окна ScreenDraw перед обновлением."), "ScreenDraw");
                    return;
                }
                AppUpdates.LaunchInstaller(package);
                package = "";
                app.Shutdown();
            }
            finally { AppUpdates.DeleteIfPresent(package); }
        }
        catch (Exception ex) { MessageBox.Show(Loc.T("Не удалось обновить ScreenDraw: ") + ex.Message, "ScreenDraw", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { checkingUpdates = false; }
    }

    void RunRecentAction(Action action)
    {
        try { action(); }
        catch (Exception ex) { ReportError(ex.Message); }
    }

    static Drawing.Icon MakeIcon()
    {
        var res = Application.GetResourceStream(new Uri("pack://application:,,,/app_new.ico"));
        return new Drawing.Icon(res.Stream);
    }

    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            app.Dispatcher.BeginInvoke(Capture);
        }
        return IntPtr.Zero;
    }

    void ApplyHotkey()
    {
        UnregisterHotKey(msgWindow.Handle, HotkeyId);
        hotkeyOk = HotkeyText.TryParse(cfg.Hotkey, out var mods, out var vk)
                   && RegisterHotKey(msgWindow.Handle, HotkeyId, mods | MOD_NOREPEAT, vk);
        int err = hotkeyOk ? 0 : Marshal.GetLastWin32Error();
        tray.Text = $"ScreenDraw ({cfg.Hotkey})";
        if (!hotkeyOk)
            tray.ShowBalloonTip(5000, "ScreenDraw", Loc.F("Не удалось занять {0} — сочетание занято другой программой (код {1}). Выберите другое в настройках.", cfg.Hotkey, err), Forms.ToolTipIcon.Warning);
    }

    void ShowSettings()
    {
        var w = new SettingsWindow(cfg);
        if (w.ShowDialog() == true)
        {
            var oldLang = cfg.Language;
            w.ApplyTo(cfg);
            cfg.Save();
            cfg.ApplyAutostart();
            ApplyHotkey();
            if (cfg.Language != oldLang)   // texts are built once at startup: restart to apply the language
            {
                System.Diagnostics.Process.Start(Environment.ProcessPath!, "--restarted");
                app.Shutdown();
            }
        }
    }

    // ---------------------------------------------------------------- capture
    static BitmapSource Grab(Drawing.Rectangle r)
    {
        using var bmp = new Drawing.Bitmap(r.Width, r.Height, GdiFormat.Format32bppRgb);
        using (var g = Drawing.Graphics.FromImage(bmp))
            g.CopyFromScreen(r.X, r.Y, 0, 0, r.Size, Drawing.CopyPixelOperation.SourceCopy);
        var data = bmp.LockBits(new Drawing.Rectangle(0, 0, r.Width, r.Height), ImageLockMode.ReadOnly, GdiFormat.Format32bppRgb);
        try
        {
            var src = BitmapSource.Create(r.Width, r.Height, 96, 96, PixelFormats.Bgr32, null, data.Scan0, data.Stride * r.Height, data.Stride);
            src.Freeze();
            return src;
        }
        finally { bmp.UnlockBits(data); }
    }

    public void Capture()
    {
        try { CaptureCore(); }
        catch (Exception ex)
        {
            CloseOverlays();
            tray.ShowBalloonTip(5000, "ScreenDraw", Loc.T("Ошибка: ") + ex.Message, Forms.ToolTipIcon.Error);
        }
    }

    void CaptureCore()
    {
        if (overlays.Count > 0) return;
        var screens = Forms.Screen.AllScreens;
        var shots = screens.Select(s => Grab(s.Bounds)).ToList();
        var cursor = Forms.Cursor.Position;
        SelectionWindow? active = null;
        for (int i = 0; i < screens.Length; i++)
        {
            var w = new SelectionWindow(screens[i].Bounds, shots[i]);
            w.Selected += OnSelected;
            w.Cancelled += CloseOverlays;
            overlays.Add(w);
            if (screens[i].Bounds.Contains(cursor)) active = w;
        }
        foreach (var w in overlays) w.Show();
        (active ?? overlays[0]).Activate();
    }

    public void TestImage(string path)
    {
        Config.NoSave = true;
        var b = new BitmapImage();
        b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(path); b.EndInit(); b.Freeze();
        if (int.TryParse(Environment.GetEnvironmentVariable("SCREENDRAW_TEST_TOL"), out var tt)) cfg.BgTol = tt;
        var ed = new EditorWindow(b, 1, cfg);
        ed.Show();
        if (Environment.GetEnvironmentVariable("SCREENDRAW_TEST_NOBG") != "1") ed.EnableBgForTest();
        var smp = Environment.GetEnvironmentVariable("SCREENDRAW_TEST_SAMPLES");
        if (smp == "1") ed.AddSamples(); else if (smp == "demo") ed.AddDemo();
        var outPath = Environment.GetEnvironmentVariable("SCREENDRAW_TEST_OUT");
        if (!string.IsNullOrEmpty(outPath)) ed.SaveTest(outPath);
    }

    public void TestRect(int x, int y, int w, int h)
    {
        Config.NoSave = true;
        var ed = new EditorWindow(Grab(new Drawing.Rectangle(x, y, w, h)), 1, cfg);
        ed.Show();
        ed.AddSamples();
        if (Environment.GetEnvironmentVariable("SCREENDRAW_TEST_DIR") is { Length: > 0 } td) cfg.SaveDir = td;
        if (Environment.GetEnvironmentVariable("SCREENDRAW_TEST_COPYPATH") == "1") ed.TestCopyPath();
        if (double.TryParse(Environment.GetEnvironmentVariable("SCREENDRAW_TEST_ZOOM"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var tz)) ed.TestZoom(tz);
        var outPath = Environment.GetEnvironmentVariable("SCREENDRAW_TEST_OUT");
        if (!string.IsNullOrEmpty(outPath)) ed.SaveTest(outPath);
    }

    void CloseOverlays()
    {
        var list = overlays.ToList();
        overlays.Clear();
        foreach (var w in list) w.Close();
    }

    void OnSelected(BitmapSource crop, double dpiScale)
    {
        CloseOverlays();
        var ed = new EditorWindow(crop, dpiScale, cfg);
        ed.Show();
        ed.Activate();
    }

    public void ReportError(string message) => tray.ShowBalloonTip(5000, "ScreenDraw", Loc.T("Ошибка: ") + message, Forms.ToolTipIcon.Error);

    public void Dispose()
    {
        UnregisterHotKey(msgWindow.Handle, HotkeyId);
        msgWindow.Dispose();
        tray.Visible = false;
        var menu = tray.ContextMenuStrip;
        tray.Dispose();
        menu?.Dispose();
    }
}
