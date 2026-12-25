using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ScreenDraw;

sealed class SettingsWindow : Window
{
    readonly TextBox dir = new() { MinWidth = 280 };
    readonly TextBox hotkey = new() { IsReadOnly = true, IsReadOnlyCaretVisible = false };
    readonly CheckBox copy = new() { Content = Loc.T("Копировать в буфер при сохранении") };
    readonly CheckBox close = new() { Content = Loc.T("Закрывать редактор после сохранения/копирования") };
    bool accepted;
    bool downloadingUpdate;
    bool closed;
    readonly ComboBox lang = new() { MinWidth = 160, HorizontalAlignment = HorizontalAlignment.Left };
    readonly CheckBox auto = new() { Content = Loc.T("Запускать вместе с Windows") };

    public SettingsWindow(Config cfg)
    {
        Title = Loc.T("ScreenDraw — настройки");
        Icon = Theme.AppIcon;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Closing += (_, e) => e.Cancel = downloadingUpdate;
        Closed += (_, _) => closed = true;

        dir.Text = cfg.SaveDir;
        hotkey.Text = cfg.Hotkey;
        hotkey.ToolTip = Loc.T("Нажмите нужное сочетание клавиш");
        hotkey.PreviewKeyDown += (_, e) =>
        {
            e.Handled = true;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (HotkeyText.IsModifier(key)) return;
            hotkey.Text = HotkeyText.Format(Keyboard.Modifiers, key);
        };
        lang.Items.Add(new ComboBoxItem { Content = Loc.T("Автоматически"), Tag = "auto" });
        lang.Items.Add(new ComboBoxItem { Content = Loc.T("Русский"), Tag = "ru" });
        lang.Items.Add(new ComboBoxItem { Content = "English", Tag = "en" });
        foreach (ComboBoxItem it in lang.Items) { if ((string)it.Tag == cfg.Language) lang.SelectedItem = it; }
        if (lang.SelectedItem == null) lang.SelectedIndex = 0;
        copy.IsChecked = cfg.CopyOnSave;
        close.IsChecked = cfg.CloseAfter;
        auto.IsChecked = cfg.Autostart;

        var browse = new Button { Content = Loc.T("Обзор…"), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(6, 0, 0, 0) };
        browse.Click += (_, _) =>
        {
            var d = new Microsoft.Win32.OpenFolderDialog { InitialDirectory = dir.Text };
            if (d.ShowDialog(this) == true) dir.Text = d.FolderName;
        };
        var ok = new Button { Content = "OK", IsDefault = true, Width = 80, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        ok.Click += (_, _) => { if (!accepted && !downloadingUpdate) { accepted = true; DialogResult = true; } };

        var row = new DockPanel { Margin = new Thickness(0, 2, 0, 10) };
        DockPanel.SetDock(browse, Dock.Right);
        row.Children.Add(browse); row.Children.Add(dir);

        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock { Text = Loc.T("Папка сохранения") });
        root.Children.Add(row);
        root.Children.Add(new TextBlock { Text = Loc.T("Горячая клавиша") });
        hotkey.Margin = new Thickness(0, 2, 0, 10);
        root.Children.Add(hotkey);
        root.Children.Add(new TextBlock { Text = Loc.T("Язык интерфейса"), Margin = new Thickness(0, 4, 0, 0) });
        lang.Margin = new Thickness(0, 2, 0, 10);
        lang.ToolTip = Loc.T("Язык изменится после перезапуска приложения (он произойдёт автоматически)");
        root.Children.Add(lang);
        foreach (var c in new[] { copy, close, auto }) { c.Margin = new Thickness(0, 3, 0, 3); root.Children.Add(c); }
        root.Children.Add(CreateUpdatesSection(cfg));
        root.Children.Add(ok);
        Content = root;
    }

    GroupBox CreateUpdatesSection(Config cfg)
    {
        var version = new TextBlock { Text = Loc.F("Установленная версия: {0}", AppUpdates.CurrentVersion) };
        var status = new TextBlock
        {
            Text = AppUpdates.GetInstallError() is { Length: > 0 } error
                ? Loc.T("Не удалось обновить ScreenDraw: ") + error : "",
            TextWrapping = TextWrapping.Wrap, MaxWidth = 420, HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 6, 0, 0)
        };
        var check = new Button { Content = Loc.T("Проверить обновления…"), Padding = new Thickness(8, 3, 8, 3) };
        var install = new Button
        {
            Content = Loc.T("Скачать и установить"), Visibility = Visibility.Collapsed,
            Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(6, 0, 0, 0)
        };
        var releases = new Button
        {
            Content = Loc.T("Открыть последний релиз"), ToolTip = AppUpdates.LatestReleasePage,
            Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(6, 0, 0, 0)
        };
        releases.Click += (_, _) =>
        {
            try
            {
                using var browser = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    AppUpdates.LatestReleasePage) { UseShellExecute = true });
            }
            catch (Exception ex) { status.Text = Loc.T("Не удалось открыть страницу релиза: ") + ex.Message; }
        };
        var buttons = new WrapPanel { Margin = new Thickness(0, 6, 0, 0), Children = { check, releases, install } };
        var content = new StackPanel { Children = { version, buttons, status } };
        AppUpdates.Release? release = null;

        check.Click += async (_, _) =>
        {
            check.IsEnabled = false;
            install.Visibility = Visibility.Collapsed;
            status.Text = Loc.T("Проверяем обновления…");
            try
            {
                release = await AppUpdates.Check();
                if (closed) return;
                status.Text = release == null
                    ? Loc.F("Установлена актуальная версия ScreenDraw ({0}).", AppUpdates.CurrentVersion)
                    : Loc.F("Доступна версия {0}.", release.Version);
                if (release != null) install.Visibility = Visibility.Visible;
            }
            catch (Exception ex) { status.Text = Loc.T("Не удалось обновить ScreenDraw: ") + ex.Message; }
            finally { check.IsEnabled = true; }
        };

        bool OtherWindowsOpen() => Application.Current.Windows.Cast<Window>().Any(w => w != this);
        install.Click += async (_, _) =>
        {
            if (release == null || downloadingUpdate) return;
            if (OtherWindowsOpen())
            {
                status.Text = Loc.T("Закройте редактор перед обновлением.");
                return;
            }
            downloadingUpdate = true;
            check.IsEnabled = install.IsEnabled = false;
            status.Text = Loc.T("Скачиваем и проверяем обновление…");
            string package = "";
            try
            {
                package = await AppUpdates.Download(release);
                if (closed) return;
                if (OtherWindowsOpen())
                {
                    status.Text = Loc.T("Закройте редактор перед обновлением.");
                    return;
                }
                ApplyTo(cfg);
                cfg.Save();
                cfg.ApplyAutostart();
                AppUpdates.LaunchInstaller(package);
                package = "";
                status.Text = Loc.T("Устанавливаем обновление и перезапускаем ScreenDraw…");
                downloadingUpdate = false;
                Application.Current.Shutdown();
            }
            catch (Exception ex) { status.Text = Loc.T("Не удалось обновить ScreenDraw: ") + ex.Message; }
            finally
            {
                AppUpdates.DeleteIfPresent(package);
                downloadingUpdate = false;
                check.IsEnabled = install.IsEnabled = true;
            }
        };

        return new GroupBox
        {
            Header = Loc.T("Обновления"), Margin = new Thickness(0, 10, 0, 0),
            Padding = new Thickness(8), Content = content
        };
    }

    public void ApplyTo(Config cfg)
    {
        if (!string.IsNullOrWhiteSpace(dir.Text)) cfg.SaveDir = dir.Text.Trim();
        cfg.Hotkey = hotkey.Text;
        cfg.CopyOnSave = copy.IsChecked == true;
        cfg.CloseAfter = close.IsChecked == true;
        if (lang.SelectedItem is ComboBoxItem li) cfg.Language = (string)li.Tag;
        cfg.Autostart = auto.IsChecked == true;
    }
}
