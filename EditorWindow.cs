using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;


namespace ScreenDraw;

static class Theme
{
    public static readonly Color Bg = Color.FromRgb(0x20, 0x20, 0x20);
    public static readonly Color Surface = Color.FromRgb(0x2B, 0x2B, 0x2B);
    public static readonly Color Stage = Color.FromRgb(0x18, 0x18, 0x18);
    public static readonly Color Text = Color.FromRgb(0xE6, 0xE6, 0xE6);
    public static SolidColorBrush Brush(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    const string Xaml = """
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style x:Key="IconToggle" TargetType="ToggleButton">
    <Setter Property="Padding" Value="8,4"/>
    <Setter Property="Foreground" Value="#E6E6E6"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ToggleButton">
      <Border x:Name="bd" CornerRadius="4" Background="Transparent" BorderThickness="1" BorderBrush="Transparent" Padding="{TemplateBinding Padding}">
        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="bd" Property="Background" Value="#38383F"/></Trigger>
        <Trigger Property="IsChecked" Value="True"><Setter TargetName="bd" Property="Background" Value="#46464F"/><Setter TargetName="bd" Property="BorderBrush" Value="#5B8DEF"/></Trigger>
        <Trigger Property="IsEnabled" Value="False"><Setter TargetName="bd" Property="Opacity" Value="0.35"/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key="IconButton" TargetType="Button">
    <Setter Property="Padding" Value="8,4"/>
    <Setter Property="Foreground" Value="#E6E6E6"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
      <Border x:Name="bd" CornerRadius="4" Background="Transparent" BorderThickness="1" BorderBrush="Transparent" Padding="{TemplateBinding Padding}">
        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="bd" Property="Background" Value="#38383F"/></Trigger>
        <Trigger Property="IsPressed" Value="True"><Setter TargetName="bd" Property="Background" Value="#46464F"/></Trigger>
        <Trigger Property="IsEnabled" Value="False"><Setter TargetName="bd" Property="Opacity" Value="0.35"/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>
""";

    static ResourceDictionary? dict;
    public static ResourceDictionary Styles => dict ??= (ResourceDictionary)XamlReader.Parse(Xaml);

    public static Image Icon(string name)
    {
        var bi = new BitmapImage(new Uri($"pack://application:,,,/Assets/{name}.png"));
        bi.Freeze();
        var im = new Image { Source = bi, Width = bi.PixelWidth / 3.0, Height = bi.PixelHeight / 3.0, Stretch = Stretch.Fill, IsHitTestVisible = false };
        RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
        return im;
    }

    static BitmapFrame? appIcon;
    public static BitmapFrame AppIcon => appIcon ??= BitmapFrame.Create(new Uri("pack://application:,,,/app_new.ico"));

    public static FrameworkElement BgIcon(int v)
    {
        var g = new Grid { Width = 20, Height = 20, IsHitTestVisible = false };
        var fill = v == 1 ? Color.FromRgb(0xF2, 0xF2, 0xF2) : v == 2 ? Color.FromRgb(0x2A, 0x2A, 0x2A) : Colors.Transparent;
        g.Children.Add(new Border { Background = new SolidColorBrush(fill), BorderBrush = Brush(Color.FromRgb(0x88, 0x88, 0x88)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2) });
        if (v == 0)
            g.Children.Add(new System.Windows.Shapes.Line { X1 = 3, Y1 = 17, X2 = 17, Y2 = 3, Stroke = Brush(Color.FromRgb(0xE5, 0x48, 0x3B)), StrokeThickness = 2 });
        else
            g.Children.Add(new TextBlock { Text = "A", FontWeight = FontWeights.Bold, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = v == 1 ? Brush(Color.FromRgb(0xE5, 0x48, 0x3B)) : Brushes.White });
        return g;
    }

    public static FrameworkElement CheckerIcon()
    {
        var tile = new DrawingGroup();
        using (var g = tile.Open())
        {
            g.DrawRectangle(Brush(Color.FromRgb(0xE6, 0xE6, 0xE6)), null, new Rect(0, 0, 8, 8));
            g.DrawRectangle(Brush(Color.FromRgb(0x6A, 0x6A, 0x6A)), null, new Rect(0, 0, 4, 4));
            g.DrawRectangle(Brush(Color.FromRgb(0x6A, 0x6A, 0x6A)), null, new Rect(4, 4, 4, 4));
        }
        return new Border
        {
            Width = 20, Height = 20, CornerRadius = new CornerRadius(2), IsHitTestVisible = false,
            BorderBrush = Brush(Color.FromRgb(0xBB, 0xBB, 0xBB)), BorderThickness = new Thickness(1),
            Background = new DrawingBrush(tile) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 8, 8), ViewportUnits = BrushMappingMode.Absolute },
        };
    }

    public static FrameworkElement BalloonIcon() => new System.Windows.Shapes.Path
    {
        Data = Geometry.Parse("M 4,3 L 17,3 Q 19,3 19,5 L 19,12 Q 19,14 17,14 L 11,14 L 6,19 L 7,14 L 4,14 Q 2,14 2,12 L 2,5 Q 2,3 4,3 Z"),
        Stroke = new SolidColorBrush(Color.FromRgb(0xDD, 0xDD, 0xDD)), StrokeThickness = 1.8, StrokeLineJoin = PenLineJoin.Round,
        Width = 18, Height = 18, Stretch = Stretch.Uniform, IsHitTestVisible = false,
    };

    public static FrameworkElement CursorIcon() => new System.Windows.Shapes.Path
    {
        Data = Geometry.Parse("M 2,1 L 2,17 L 6.2,13.2 L 9,19.5 L 11.6,18.4 L 8.9,12.2 L 14.5,12 Z"),
        Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 0.5, Width = 16, Height = 20, Stretch = Stretch.Uniform,
        IsHitTestVisible = false,
    };
}

sealed class EditorWindow : Window
{
    static readonly string[] Palette = { "#222222", "#FFFFFF", "#3A7BD5", "#F5D142", "#E5483B", "#7BC043", "#9B59B6", "#8E8E93" };

    readonly Config cfg;
    readonly CanvasView view;
    readonly Canvas overlay = new();
    readonly TextBlock status = new() { Margin = new Thickness(10, 5, 10, 5), Foreground = Theme.Brush(Color.FromRgb(0xAA, 0xAA, 0xAA)) };
    readonly Dictionary<Tool, ToggleButton> toolButtons = new();
    readonly List<(string hex, Border b)> swatches = new();
    readonly List<(double w, ToggleButton b)> presets = new();
    readonly List<(int v, ToggleButton b)> bgButtons = new();
    readonly Button undoBtn, redoBtn;
    readonly Slider width = new() { Minimum = 1, Maximum = 20, Width = 90, VerticalAlignment = VerticalAlignment.Center, IsSnapToTickEnabled = true, TickFrequency = 1 };
    readonly TextBlock widthLbl = new() { Width = 22, VerticalAlignment = VerticalAlignment.Center, Foreground = Theme.Brush(Theme.Text) };

    TextBox? tb;
    Ann? editing;
    Point editPos;

    readonly List<(int v, ToggleButton b)> arrowButtons = new();
    FrameworkElement arrowGroup = null!, textGroup = null!;
    Border cropBar = null!;
    ScrollViewer scroll = null!;
    readonly Slider zoomSlider = new() { Minimum = 0.1, Maximum = 800, Value = 100, Width = 150, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0) };
    readonly Button zoomLbl = new() { Content = "100%", Width = 60, Padding = new Thickness(2, 2, 2, 2), Focusable = false, ToolTip = Loc.T("Сбросить масштаб (Ctrl+0)"), Margin = new Thickness(8, 4, 2, 4) };
    ToggleButton bgToggle = null!, pipette = null!;
    WrapPanel bgRow = null!;
    Border keySwatch = null!;
    Slider tolSlider = null!;
    TextBlock tolLbl = null!;
    Color KeyColor => (Color)ColorConverter.ConvertFromString(cfg.BgKey);
    bool syncingZoom, panning;
    Point panStart;
    double panH, panV;

    readonly bool openedFile;

    public EditorWindow(BitmapSource image, double dpiScale, Config cfg, bool openedFile = false)
    {
        this.cfg = cfg;
        this.openedFile = openedFile;
        Resources.MergedDictionaries.Add(Theme.Styles);
        Title = "ScreenDraw";
        Icon = Theme.AppIcon;
        Background = Theme.Brush(Theme.Bg);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SizeToContent = SizeToContent.WidthAndHeight;
        var wa = SystemParameters.WorkArea;
        if (openedFile)
        {
            SizeToContent = SizeToContent.Manual;
            WindowState = WindowState.Maximized;
        }
        else { MaxWidth = wa.Width; MaxHeight = wa.Height; }

        view = new CanvasView(image, dpiScale)
        {
            CurColor = (Color)ColorConverter.ConvertFromString(cfg.Color),
            CurW = cfg.Width,
            CurTextBg = cfg.TextBg,
            CurArrowStyle = cfg.ArrowStyle,
        };
        view.Changed += RefreshUndo;
        view.TextRequested += BeginText;
        view.StepRequested += step => BeginLabel(step, step.A);
        view.ImageChanged += FitWindow;
        ContentRendered += OnFirstRender;
        view.ToolChanged += t => { SetToolButtons(t); UpdateContext(); };
        view.SelectionChanged += a =>
        {
            if (a is TextAnn ta) { view.CurTextBg = ta.Bg; RefreshBg(ta.Bg); }
            if (a is ArrowAnn aa) { view.CurArrowStyle = aa.Style; RefreshArrow(aa.Style); }
            UpdateContext();
        };

        var iconToggle = (Style)Resources["IconToggle"];
        var iconButton = (Style)Resources["IconButton"];
        var dim = Theme.Brush(Color.FromRgb(0xAA, 0xAA, 0xAA));

        WrapPanel Row() => new() { Margin = new Thickness(8, 3, 8, 3) };
        var row1 = Row();
        var row2 = Row();
        var row3 = Row();
        bgRow = row3;
        row3.Visibility = cfg.BgRemove ? Visibility.Visible : Visibility.Collapsed;
        void Add(Panel row, UIElement el, double right = 4) { if (el is FrameworkElement f) f.Margin = new Thickness(0, 2, right, 2); row.Children.Add(el); }

        object Label(UIElement icon, string text) => new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { icon, new TextBlock { Text = text, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Foreground = Theme.Brush(Theme.Text) } },
        };

        // ---- row 1: primitives
        foreach (var (tool, icon, label, tip) in new (Tool, UIElement, string, string)[] {
            (Tool.Select, Theme.CursorIcon(), Loc.T("Выбор"), Loc.T("Выбрать и преобразовать (V). Клик по выбранному — режим поворота. Ctrl — временно")),
            (Tool.Arrow, Theme.Icon("arrow"), Loc.T("Стрелка"), "A"),
            (Tool.Line, Theme.Icon("line"), Loc.T("Линия"), "L"),
            (Tool.Rect, Theme.Icon("rect"), Loc.T("Рамка"), "R"),
            (Tool.Ellipse, Theme.Icon("ellipse"), Loc.T("Овал"), "O"),
            (Tool.Balloon, Theme.BalloonIcon(), Loc.T("Выноска"), Loc.T("Выноска с указателем (K). Узел — куда указывает")),
            (Tool.Text, Theme.Icon("text"), Loc.T("Текст"), "T"),
            (Tool.Step, new TextBlock { Text = "①", FontSize = 17, Foreground = Theme.Brush(Color.FromRgb(0xBD, 0x93, 0xF9)) },
                Loc.T("Шаг"), Loc.T("Маркеры шагов (N). Двойной клик по маркеру — изменить номер")),
            (Tool.Marker, Theme.Icon("marker"), Loc.T("Маркер"), Loc.T("Выделитель (M)")),
            (Tool.Blur, Theme.Icon("blur"), Loc.T("Размыть"), Loc.T("Пикселизация области (B)")),
            (Tool.Crop, Theme.Icon("crop"), Loc.T("Обрезать"), Loc.T("Обрезка (C). Enter — применить, Esc — отмена")) })
        {
            var t = tool;
            var b = new ToggleButton { Content = Label(icon, label), ToolTip = tip, Style = iconToggle, Focusable = false };
            b.Click += (_, _) => SetTool(t);
            toolButtons[tool] = b; Add(row1, b, 2);
        }
        AllowDrop = true;
        Drop += OnDrop;
        bgToggle = new ToggleButton
        {
            Content = Theme.CheckerIcon(), Style = iconToggle, Focusable = false, Padding = new Thickness(6),
            IsChecked = cfg.BgRemove, ToolTip = Loc.T("Прозрачный фон: выбранный цвет станет прозрачным при сохранении в PNG и копировании"),
        };
        bgToggle.Click += (_, _) =>
        {
            cfg.BgRemove = bgToggle.IsChecked == true; cfg.Save();
            row3.Visibility = cfg.BgRemove ? Visibility.Visible : Visibility.Collapsed;
            if (!cfg.BgRemove) view.PickMode = false;
            ApplyBg();
        };
        Add(row1, bgToggle, 2);

        // ---- row 2: options (arrow style / text background, colour, thickness, undo)
        var ag = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0) };
        foreach (var (v, icon, tip) in new[] { (0, "arrow_normal", Loc.T("Обычная стрелка")), (1, "arrow_taper", Loc.T("Сужающаяся стрелка")), (2, "arrow_dots", Loc.T("Пунктирная изогнутая стрелка (средний узел — изгиб)")) })
        {
            var vv = v;
            var b = new ToggleButton { Content = Theme.Icon(icon), ToolTip = tip, Style = iconToggle, Focusable = false, Padding = new Thickness(6, 5, 6, 5) };
            b.Click += (_, _) => { view.SetArrowStyle(vv); cfg.ArrowStyle = vv; cfg.Save(); RefreshArrow(vv); };
            arrowButtons.Add((v, b)); ag.Children.Add(b);
        }
        arrowGroup = ag; row2.Children.Add(ag);

        var tg = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0) };
        tg.Children.Add(new TextBlock { Text = Loc.T("Фон текста"), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, Foreground = dim });
        foreach (var (v, tip) in new[] { (1, Loc.T("Светлый фон")), (2, Loc.T("Тёмный фон")), (0, Loc.T("Без фона")) })
        {
            var vv = v;
            var b = new ToggleButton { Content = Theme.BgIcon(v), ToolTip = tip, Style = iconToggle, Focusable = false, Padding = new Thickness(5) };
            b.Click += (_, _) => { view.SetTextBg(vv); cfg.TextBg = vv; cfg.Save(); RefreshBg(vv); };
            bgButtons.Add((v, b)); tg.Children.Add(b);
        }
        textGroup = tg; row2.Children.Add(tg);

        foreach (var hex in Palette)
        {
            var h = hex;
            var sw = new Border
            {
                Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Cursor = Cursors.Hand,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
            };
            sw.MouseLeftButtonUp += (_, _) => SetColor(h);
            swatches.Add((hex, sw)); Add(row2, sw, 6);
        }
        var more = new Button { Content = new TextBlock { Text = "…", Foreground = Theme.Brush(Theme.Text) }, ToolTip = Loc.T("Другой цвет"), Width = 26, Style = iconButton, Focusable = false };
        more.Click += (_, _) =>
        {
            using var d = new System.Windows.Forms.ColorDialog { FullOpen = true };
            if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                SetColor($"#{d.Color.R:X2}{d.Color.G:X2}{d.Color.B:X2}");
        };
        Add(row2, more, 10);

        foreach (var (w, icon, tip) in new[] { (2.0, "thin", Loc.T("Тонкая")), (5.0, "mid", Loc.T("Средняя")), (10.0, "thick", Loc.T("Толстая")) })
        {
            var ww = w;
            var b = new ToggleButton { Content = Theme.Icon(icon), ToolTip = tip, Style = iconToggle, Focusable = false, Padding = new Thickness(6) };
            b.Click += (_, _) => { width.Value = ww; };
            presets.Add((w, b)); Add(row2, b, 2);
        }
        width.Value = cfg.Width; widthLbl.Text = cfg.Width.ToString("0");
        width.ValueChanged += (_, e) =>
        {
            view.CurW = e.NewValue; cfg.Width = e.NewValue; cfg.Save();
            widthLbl.Text = e.NewValue.ToString("0");
            foreach (var (pw, pb) in presets) pb.IsChecked = Math.Abs(pw - e.NewValue) < 0.01;
            view.StyleSelected(null, e.NewValue);
        };
        Add(row2, width, 0); Add(row2, widthLbl, 10);
        foreach (var (pw, pb) in presets) pb.IsChecked = Math.Abs(pw - cfg.Width) < 0.01;

        undoBtn = new Button { Content = Theme.Icon("undo"), ToolTip = Loc.T("Отменить (Ctrl+Z)"), Style = iconButton, Focusable = false };
        redoBtn = new Button { Content = Theme.Icon("redo"), ToolTip = Loc.T("Повторить (Ctrl+Y)"), Style = iconButton, Focusable = false };
        undoBtn.Click += (_, _) => view.Undo(); redoBtn.Click += (_, _) => view.Redo();
        Add(row2, undoBtn, 2); Add(row2, redoBtn, 0);

        // ---- row 3: background removal options (only while enabled)
        Add(row3, new TextBlock { Text = Loc.T("Удалить цвет:"), VerticalAlignment = VerticalAlignment.Center, Foreground = dim }, 6);
        keySwatch = new Border
        {
            Width = 26, Height = 22, CornerRadius = new CornerRadius(3), Cursor = Cursors.Hand, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1),
            ToolTip = Loc.T("Цвет фона (клик — выбрать из палитры)"),
        };
        keySwatch.MouseLeftButtonUp += (_, _) =>
        {
            using var d = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(KeyColor.R, KeyColor.G, KeyColor.B) };
            if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) SetKey(Color.FromRgb(d.Color.R, d.Color.G, d.Color.B));
        };
        Add(row3, keySwatch, 4);
        pipette = new ToggleButton
        {
            Content = new TextBlock { Text = "\uEF3C", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 15, Foreground = Theme.Brush(Theme.Text) },
            Style = iconToggle, Focusable = false, Padding = new Thickness(6), ToolTip = Loc.T("Пипетка: кликните по цвету фона на картинке"),
        };
        pipette.Click += (_, _) => view.PickMode = pipette.IsChecked == true;
        view.ColorPicked += c => { pipette.IsChecked = false; SetKey(c); };
        Add(row3, pipette, 2);
        var white = new Button { Content = new TextBlock { Text = Loc.T("Белый"), Foreground = Theme.Brush(Theme.Text) }, Style = iconButton, Focusable = false, ToolTip = Loc.T("Вернуть белый цвет") };
        white.Click += (_, _) => SetKey(Colors.White);
        Add(row3, white, 10);
        Add(row3, new TextBlock { Text = Loc.T("Допуск"), VerticalAlignment = VerticalAlignment.Center, Foreground = dim }, 6);
        tolSlider = new Slider { Minimum = 0, Maximum = 50, Width = 140, Value = cfg.BgTol, VerticalAlignment = VerticalAlignment.Center, IsSnapToTickEnabled = true, TickFrequency = 1 };
        tolLbl = new TextBlock { Width = 36, VerticalAlignment = VerticalAlignment.Center, Foreground = Theme.Brush(Theme.Text), Text = cfg.BgTol + "%" };
        tolSlider.ValueChanged += (_, ev) => { cfg.BgTol = (int)ev.NewValue; tolLbl.Text = cfg.BgTol + "%"; cfg.Save(); ApplyBg(); };
        Add(row3, tolSlider, 4); Add(row3, tolLbl, 0);
        SetKeySwatch();

        var line = Theme.Brush(Color.FromRgb(0x3A, 0x3A, 0x3A));
        var toolbar = new StackPanel { Children = { row1, row2, row3 } };
        var toolbarBox = new Border { Background = Theme.Brush(Theme.Surface), BorderBrush = line, BorderThickness = new Thickness(0, 0, 0, 1), Child = toolbar };

        // ---- crop bar (visible only in crop mode)
        var apply = new Button { Content = Loc.T("Применить"), Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 6, 0), Focusable = false, Background = Theme.Brush(Color.FromRgb(0xF5, 0xD1, 0x42)), Foreground = Brushes.Black };
        var cancel = new Button { Content = Loc.T("Отмена"), Padding = new Thickness(12, 4, 12, 4), Focusable = false };
        apply.Click += (_, _) => ApplyCrop(); cancel.Click += (_, _) => CancelCrop();
        cropBar = new Border
        {
            Background = Theme.Brush(Color.FromRgb(0x33, 0x33, 0x33)), BorderBrush = Theme.Brush(Color.FromRgb(0x3A, 0x3A, 0x3A)), BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(8, 5, 8, 5), Visibility = Visibility.Collapsed,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { apply, cancel } },
        };

        // ---- bottom bar: status + actions
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0) };
        foreach (var (text, tip, act) in new (string, string, Action)[] {
            (Loc.T("Копировать"), "Ctrl+C", Copy), (Loc.T("Копировать путь"), Loc.T("Ctrl+Shift+C — путь к файлу в папке сохранения (файл создаётся, если ещё не сохранён)"), CopyPath),
            (Loc.T("Сохранить"), "Ctrl+S", Save), (Loc.T("Сохранить как…"), "Ctrl+Shift+S", SaveAs),
            (Loc.T("Открыть файл…"), "Ctrl+O", () => ImageDocuments.Choose(cfg, this)) })
        {
            var b = new Button { Content = text, ToolTip = tip, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(6, 6, 0, 6), Focusable = false };
            if (copyBtn == null) copyBtn = b;
            b.Click += (_, _) => act();
            actions.Children.Add(b);
        }
        var bottom = new Grid { Background = Theme.Brush(Theme.Surface) };
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        status.VerticalAlignment = VerticalAlignment.Center; status.TextTrimming = TextTrimming.CharacterEllipsis;

        var zoomMinus = new Button { Content = "−", Width = 26, Focusable = false, ToolTip = Loc.T("Уменьшить (Ctrl+колесо)"), Style = iconButton, Padding = new Thickness(0, 2, 0, 2) };
        var zoomPlus = new Button { Content = "+", Width = 26, Focusable = false, ToolTip = Loc.T("Увеличить (Ctrl+колесо)"), Style = iconButton, Padding = new Thickness(0, 2, 0, 2) };
        zoomMinus.Foreground = zoomPlus.Foreground = Theme.Brush(Theme.Text);
        zoomMinus.Click += (_, _) => ApplyZoom(view.Zoom - 0.1);
        zoomPlus.Click += (_, _) => ApplyZoom(view.Zoom + 0.1);
        zoomLbl.Click += (_, _) => ApplyZoom(1);
        zoomSlider.ValueChanged += (_, ev) => { if (!syncingZoom) ApplyZoom(ev.NewValue / 100); };
        view.ZoomChanged += () =>
        {
            syncingZoom = true;
            zoomSlider.Value = view.Zoom * 100;
            zoomLbl.Content = $"{Math.Round(view.Zoom * 100)}%";
            syncingZoom = false;
        };
        var zoomGroup = new StackPanel { Orientation = Orientation.Horizontal, Children = { zoomLbl, zoomMinus, zoomSlider, zoomPlus } };
        Grid.SetColumn(status, 1); Grid.SetColumn(actions, 2);
        bottom.Children.Add(zoomGroup); bottom.Children.Add(status); bottom.Children.Add(actions);
        var bottomBox = new Border { BorderBrush = line, BorderThickness = new Thickness(0, 1, 0, 0), Child = bottom };

        var stage = new Grid();
        stage.Children.Add(view);
        stage.Children.Add(overlay);
        scroll = new ScrollViewer
        {
            Content = stage, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Theme.Brush(Theme.Stage),
        };

        // middle mouse button: pan
        scroll.PreviewMouseDown += (_, ev) =>
        {
            if (ev.ChangedButton != MouseButton.Middle) return;
            panning = true; panStart = ev.GetPosition(scroll); panH = scroll.HorizontalOffset; panV = scroll.VerticalOffset;
            scroll.CaptureMouse(); scroll.Cursor = Cursors.SizeAll;
            ev.Handled = true;
        };
        scroll.PreviewMouseMove += (_, ev) =>
        {
            if (!panning) return;
            var p = ev.GetPosition(scroll);
            view.AddPan(new Vector((p.X - panStart.X) * view.S, (p.Y - panStart.Y) * view.S));
            panStart = p;
        };
        scroll.PreviewMouseUp += (_, ev) =>
        {
            if (!panning || ev.ChangedButton != MouseButton.Middle) return;
            panning = false; scroll.ReleaseMouseCapture(); scroll.ClearValue(CursorProperty);
            ev.Handled = true;
        };

        var root = new DockPanel();
        var top = new StackPanel { Children = { toolbarBox, cropBar } };
        DockPanel.SetDock(top, Dock.Top); root.Children.Add(top);
        DockPanel.SetDock(bottomBox, Dock.Bottom); root.Children.Add(bottomBox);
        root.Children.Add(scroll);
        Content = root;

        // window is at least as wide as the widest toolbar row, otherwise it hugs the captured area
        // the arrow-style and text-background groups are never shown together, so measure each separately
        double need = 0;
        foreach (var (ag2, tg2) in new[] { (Visibility.Visible, Visibility.Collapsed), (Visibility.Collapsed, Visibility.Visible) })
        {
            arrowGroup.Visibility = ag2; textGroup.Visibility = tg2;
            foreach (var r in new[] { row1, row2 })
            {
                r.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                need = Math.Max(need, r.DesiredSize.Width);
            }
        }
        MinWidth = need + 24;
        bottom.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        MinWidth = Math.Max(MinWidth, bottom.DesiredSize.Width + 24);

        SetTool(Tool.Arrow);
        SetColor(cfg.Color, apply: false);
        RefreshBg(cfg.TextBg); RefreshArrow(cfg.ArrowStyle);
        ApplyBg();
        RefreshUndo();
    }

    /// <summary>Set the zoom keeping the image point under <paramref name="anchorDip"/> (view coordinates) fixed; default = viewport centre.</summary>
    void ApplyZoom(double z, Point? anchorDip = null)
    {
        z = Math.Clamp(z, 0.001, 8);
        if (Math.Abs(z - view.Zoom) < 1e-6) return;
        var a = anchorDip ?? scroll.TranslatePoint(new Point(scroll.ViewportWidth / 2, scroll.ViewportHeight / 2), view);
        var img = view.ViewToImage(a);
        view.SetZoom(z);
        view.UpdateLayout();
        var na = view.ImageToView(img);
        double h0 = scroll.HorizontalOffset, v0 = scroll.VerticalOffset;
        scroll.ScrollToHorizontalOffset(h0 + (na.X - a.X));
        scroll.ScrollToVerticalOffset(v0 + (na.Y - a.Y));
        scroll.UpdateLayout();
        double rx = (na.X - a.X) - (scroll.HorizontalOffset - h0), ry = (na.Y - a.Y) - (scroll.VerticalOffset - v0);
        if (Math.Abs(rx) > 0.01 || Math.Abs(ry) > 0.01) view.AddPan(new Vector(-rx * view.S, -ry * view.S));
    }

    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            e.Handled = true;
            ApplyZoom(view.Zoom * (e.Delta > 0 ? 1.1 : 1 / 1.1), Mouse.GetPosition(view));
            return;
        }
        base.OnPreviewMouseWheel(e);
    }

    // ---------------------------------------------------------------- pasted / dropped images
    static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".ico" };

    static BitmapSource? LoadFile(string path)
    {
        if (!ImageExt.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant())) return null;
        try
        {
            var b = new BitmapImage();
            b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(path); b.EndInit(); b.Freeze();
            return b;
        }
        catch { return null; }
    }

    void Paste()
    {
        try
        {
            BitmapSource? bmp = null;
            var data = Clipboard.GetDataObject();
            if (data?.GetDataPresent("PNG") == true && data.GetData("PNG") is Stream ps)
            {
                ps.Position = 0;
                var f = new PngBitmapDecoder(ps, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
                f.Freeze(); bmp = f;
            }
            else if (Clipboard.ContainsImage()) { bmp = Clipboard.GetImage(); bmp?.Freeze(); }
            else if (Clipboard.ContainsFileDropList())
                foreach (var f in Clipboard.GetFileDropList()) { bmp = f == null ? null : LoadFile(f); if (bmp != null) break; }
            if (bmp == null) { status.Text = Loc.T("В буфере нет изображения"); return; }
            PlaceImage(bmp, null);
        }
        catch (Exception ex) { status.Text = Loc.T("Не удалось вставить: ") + ex.Message; }
    }

    void OnDrop(object sender, DragEventArgs e)
    {
        try
        {
            BitmapSource? bmp = null;
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
                foreach (var f in files) { bmp = LoadFile(f); if (bmp != null) break; }
            if (bmp == null) { status.Text = Loc.T("Это не изображение"); return; }
            PlaceImage(bmp, e.GetPosition(view));
        }
        catch (Exception ex) { status.Text = Loc.T("Не удалось вставить: ") + ex.Message; }
    }

    /// <summary>Add the bitmap as a selectable object (at a view point, or the middle of the visible area).</summary>
    void PlaceImage(BitmapSource bmp, Point? viewPoint)
    {
        CommitText();
        SetTool(Tool.Select);
        var c = viewPoint ?? scroll.TranslatePoint(new Point(scroll.ViewportWidth / 2, scroll.ViewportHeight / 2), view);
        view.AddImage(bmp, view.ViewToImage(c));
        status.Text = Loc.T("Изображение вставлено — тяните за рамку, Delete — удалить");
    }

    void SetKeySwatch() => keySwatch.Background = new SolidColorBrush(KeyColor);

    void SetKey(Color c)
    {
        cfg.BgKey = $"#{c.R:X2}{c.G:X2}{c.B:X2}"; cfg.Save();
        SetKeySwatch();
        ApplyBg();
    }

    void ApplyBg() { dirty = true; view.SetBackgroundRemoval(cfg.BgRemove, KeyColor, cfg.BgTol / 100.0); }

    public void EnableBgForTest() { cfg.BgRemove = true; bgToggle.IsChecked = true; bgRow.Visibility = Visibility.Visible; ApplyBg(); }

    void SetToolButtons(Tool t) { foreach (var (k, b) in toolButtons) b.IsChecked = k == t; }

    void UpdateContext()
    {
        arrowGroup.Visibility = view.Tool == Tool.Arrow || view.Selected is ArrowAnn ? Visibility.Visible : Visibility.Collapsed;
        textGroup.Visibility = view.Tool == Tool.Text || view.Selected is TextAnn ? Visibility.Visible : Visibility.Collapsed;
    }

    void RefreshArrow(int v) { foreach (var (av, ab) in arrowButtons) ab.IsChecked = av == v; }

    public void SaveTest(string path) => WriteFile(path);
    public void TestZoom(double z) => ApplyZoom(z);
    public void TestCopyPath() => CopyPath();

    /// <summary>Neutral demo annotations for the README screenshots (debug hook).</summary>
    public void AddDemo()
    {
        view.Items.Add(new MarkerAnn { Color = Colors.Gold, W = 1, A = new Point(518, 137), B = new Point(714, 137) });
        view.Items.Add(new RectAnn { Color = Color.FromRgb(0xE5, 0x48, 0x3B), W = 3, A = new Point(364, 226), B = new Point(452, 366) });
        view.Items.Add(new ArrowAnn { Color = Color.FromRgb(0xE5, 0x48, 0x3B), W = 4, Style = 1, A = new Point(380, 70), B = new Point(302, 124) });
        view.Items.Add(new BlurAnn { W = 2, A = new Point(518, 200), B = new Point(704, 220) });
        view.Items.Add(new TextAnn { Color = Color.FromRgb(0x20, 0x63, 0xCC), W = 2, A = new Point(496, 300), B = new Point(496, 300), Text = "Costs above plan" });
        view.Items.Add(new BalloonAnn { Color = Color.FromRgb(0x20, 0x63, 0xCC), W = 3, A = new Point(484, 286), B = new Point(676, 334), Tip = new Point(458, 312), AutoTip = false });
        view.Select(view.Items[^1]);
        SetTool(Tool.Select);
    }

    public void AddSamples()
    {
        view.Items.Add(new ArrowAnn { Color = Colors.Red, W = 4, A = new Point(30, 30), B = new Point(200, 120) });
        view.Items.Add(new RectAnn { Color = Colors.DodgerBlue, W = 3, A = new Point(60, 150), B = new Point(220, 230), Rot = 20 });
        view.Items.Add(new EllipseAnn { Color = Colors.Orange, W = 3, A = new Point(300, 150), B = new Point(420, 230) });
        view.Items.Add(new TextAnn { Color = Colors.LimeGreen, W = 4, A = new Point(240, 40), B = new Point(240, 40), Text = "Привет", Rot = -10, Bg = 1 });
        view.Items.Add(new ArrowAnn { Color = Colors.Red, W = 4, Style = 1, A = new Point(40, 260), B = new Point(260, 200) });
        view.Items.Add(new ArrowAnn { Color = Colors.Red, W = 4, Style = 2, A = new Point(300, 280), B = new Point(470, 240), MidU = 0.5, MidV = -0.3 });
        view.Items.Add(new MarkerAnn { Color = Colors.Gold, W = 4, A = new Point(20, 80), B = new Point(220, 80) });
        view.Items.Add(new BlurAnn { W = 4, A = new Point(250, 20), B = new Point(380, 70) });
        view.Items.Add(new BalloonAnn { Color = Colors.Orange, W = 3, A = new Point(40, 100), B = new Point(200, 160) });
        var px = new byte[60 * 40 * 4];
        for (int i = 0; i < 60 * 40; i++) { px[i * 4] = (byte)(i % 60 * 4); px[i * 4 + 1] = (byte)(i / 60 * 6); px[i * 4 + 2] = 200; px[i * 4 + 3] = 255; }
        var sample = BitmapSource.Create(60, 40, 96, 96, PixelFormats.Bgra32, null, px, 60 * 4); sample.Freeze();
        view.Items.Add(new ImageAnn { Src = sample, A = new Point(300, 10), B = new Point(420, 90), Rot = 12 });
        view.Select(view.Items[^1]);
        SetTool(Tool.Select);
    }

    // ---------------------------------------------------------------- toolbar state
    void SetTool(Tool t)
    {
        CommitText();
        if (view.CropMode && t != Tool.Crop) view.CancelCrop();
        view.Tool = t;
        if (t == Tool.Crop) view.BeginCrop();
        cropBar.Visibility = view.CropMode ? Visibility.Visible : Visibility.Collapsed;
        SetToolButtons(t);
        UpdateContext();
    }

    void ApplyCrop()
    {
        view.ApplyCrop();
        SetTool(Tool.Select);
        FitWindow();
    }

    void CancelCrop() => SetTool(Tool.Select);

    void FitWindow()
    {
        if (openedFile || WindowState == WindowState.Maximized) return;
        // re-fit the window to the new image size once, then freeze it again (zoom must not resize the window)
        SizeToContent = SizeToContent.Manual;
        Width = double.NaN; Height = double.NaN;
        SizeToContent = SizeToContent.WidthAndHeight;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, FreezeSize);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    Button? copyBtn;

    void OnFirstRender(object? s, EventArgs e)
    {
        ContentRendered -= OnFirstRender;
        if (openedFile)
        {
            FitImageToViewport();
            return;
        }
        if (!Config.NoSave && copyBtn is { IsLoaded: true })   // park the mouse pointer on "Copy" so the common action is one click away
        {
            var p = copyBtn.PointToScreen(new Point(copyBtn.ActualWidth / 2, copyBtn.ActualHeight / 2));
            SetCursorPos((int)p.X, (int)p.Y);
        }
        FreezeSize();   // the initial size fits the capture; after that only an explicit re-fit may change it
    }

    void FitImageToViewport()
    {
        CommitText();
        view.AddPan(-view.Pan);
        // Repeat after layout: shrinking a large image can remove the scroll bars.
        for (int i = 0; i < 2; i++)
        {
            scroll.UpdateLayout();
            double w = scroll.ViewportWidth - 2 * CanvasView.PadDip - 2;
            double h = scroll.ViewportHeight - 2 * CanvasView.PadDip - 2;
            if (w <= 0 || h <= 0) return;
            view.SetZoom(Math.Min(w * view.S / view.Image.PixelWidth, h * view.S / view.Image.PixelHeight));
        }
        scroll.ScrollToHorizontalOffset(0);
        scroll.ScrollToVerticalOffset(0);
    }

    void FreezeSize()
    {
        double w = ActualWidth, h = ActualHeight;
        SizeToContent = SizeToContent.Manual;
        Width = w; Height = h;
    }

    void SetColor(string hex, bool apply = true)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        view.CurColor = c;
        cfg.Color = hex; cfg.Save();
        foreach (var (h, b) in swatches)
        {
            bool on = string.Equals(h, hex, StringComparison.OrdinalIgnoreCase);
            b.BorderBrush = on ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));
            b.BorderThickness = new Thickness(on ? 3 : 1);
        }
        if (apply) view.StyleSelected(c, null);
    }

    void RefreshBg(int v) { foreach (var (bv, bb) in bgButtons) bb.IsChecked = bv == v; }

    string? lastPath;
    bool dirty = true;   // edited since the last file was written

    void RefreshUndo() { dirty = true; undoBtn.IsEnabled = view.CanUndo; redoBtn.IsEnabled = view.CanRedo; }

    // ---------------------------------------------------------------- inline text editing
    void BeginText(TextAnn? existing, Point imgPos) => BeginLabel(existing, imgPos);

    void BeginLabel(Ann? existing, Point imgPos)
    {
        CommitText();
        view.EndTextEdit();
        editing = existing; editPos = imgPos;
        double s = view.S;
        var text = existing as TextAnn;
        var step = existing as StepAnn;
        double px = step != null ? 18 * s / view.Zoom : text?.Px ?? TextAnn.FontPx(view.CurW);
        var color = step != null ? Color.FromRgb(0xF8, 0xF8, 0xF2) : text?.Color ?? view.CurColor;
        tb = new TextBox
        {
            Text = step?.Number.ToString() ?? text?.Text ?? "", AcceptsReturn = step == null, FontFamily = new FontFamily("Segoe UI"), FontSize = px * view.Zoom / s,
            Foreground = new SolidColorBrush(color), Background = new SolidColorBrush((step == null && (text?.Bg ?? view.CurTextBg) == 1) ? Color.FromArgb(235, 250, 250, 250) : Color.FromArgb(150, 20, 20, 20)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x5B, 0x8D, 0xEF)), BorderThickness = new Thickness(1), Padding = new Thickness(0), MinWidth = 80,
            CaretBrush = Brushes.White,
        };
        var od = view.OriginDip; Canvas.SetLeft(tb, imgPos.X * view.Zoom / s + od.X - 1); Canvas.SetTop(tb, imgPos.Y * view.Zoom / s + od.Y - 1);
        view.Hidden = existing;
        overlay.Children.Add(tb);
        view.InvalidateVisual();
        tb.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && (step != null || !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))) { e.Handled = true; CommitText(); }
            else if (e.Key == Key.Escape) { e.Handled = true; CommitText(cancel: true); }
        };
        tb.LostKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(() => CommitText());
        tb.Loaded += (_, _) => { tb.Focus(); tb.SelectAll(); };
    }

    void CommitText(bool cancel = false)
    {
        if (tb == null) return;
        var box = tb; tb = null;
        var text = box.Text;
        overlay.Children.Remove(box);
        view.Hidden = null;
        if (!cancel)
        {
            if (editing is StepAnn step)
            {
                if (int.TryParse(text, out int number) && number is > 0 and <= 9999)
                    view.SetStepNumber(step, number);
            }
            else view.CommitText((TextAnn?)editing, editPos, text);
        }
        view.InvalidateVisual();
        view.Focus();
    }

    // ---------------------------------------------------------------- keys
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.O && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            e.Handled = true;
            ImageDocuments.Choose(cfg, this);
            return;
        }
        if (Keyboard.FocusedElement is TextBox) return;
        bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control), shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        e.Handled = true;
        switch (e.Key)
        {
            case Key.Escape: if (view.CropMode) CancelCrop(); else Close(); break;
            case Key.Enter when view.CropMode: ApplyCrop(); break;
            case Key.Z when ctrl && shift: view.Redo(); break;
            case Key.Z when ctrl: view.Undo(); break;
            case Key.Y when ctrl: view.Redo(); break;
            case Key.C when ctrl && shift: CopyPath(); break;
            case Key.C when ctrl: Copy(); break;
            case Key.S when ctrl && shift: SaveAs(); break;
            case Key.S when ctrl: Save(); break;
            case Key.D0 or Key.NumPad0 when ctrl: ApplyZoom(1); break;
            case Key.OemPlus or Key.Add when ctrl: ApplyZoom(view.Zoom + 0.1); break;
            case Key.OemMinus or Key.Subtract when ctrl: ApplyZoom(view.Zoom - 0.1); break;
            case Key.Delete: case Key.Back: view.DeleteSelected(); break;
            case Key.V when ctrl: Paste(); break;
            case Key.V when !ctrl: SetTool(Tool.Select); break;
            case Key.A when !ctrl: SetTool(Tool.Arrow); break;
            case Key.L when !ctrl: SetTool(Tool.Line); break;
            case Key.R when !ctrl: SetTool(Tool.Rect); break;
            case Key.O when !ctrl: SetTool(Tool.Ellipse); break;
            case Key.K when !ctrl: SetTool(Tool.Balloon); break;
            case Key.T when !ctrl: SetTool(Tool.Text); break;
            case Key.N when !ctrl: SetTool(Tool.Step); break;
            case Key.M when !ctrl: SetTool(Tool.Marker); break;
            case Key.B when !ctrl: SetTool(Tool.Blur); break;
            case Key.C when !ctrl: SetTool(Tool.Crop); break;
            case Key.Left: view.Nudge(new Vector(-view.U, 0)); break;
            case Key.Right: view.Nudge(new Vector(view.U, 0)); break;
            case Key.Up: view.Nudge(new Vector(0, -view.U)); break;
            case Key.Down: view.Nudge(new Vector(0, view.U)); break;
            default: e.Handled = false; break;
        }
    }

    // ---------------------------------------------------------------- output
    void Finish(string msg)
    {
        status.Text = msg;
        if (cfg.CloseAfter) Close();
    }

    static string NewName() => DateTime.Now.ToString("'screenshot_'yyyy-MM-dd_HH-mm-ss-fffffff'.png'");

    BitmapSource Result(bool keyed = true) { CommitText(); return view.Render(keyed); }

    static void ToClipboard(BitmapSource bmp, bool alpha = false)
    {
        if (alpha)   // transparent result: WPF's SetImage would blacken the transparent area
        {
            ClipboardImage.SetWithAlpha(bmp);
            return;
        }
        var data = new DataObject();
        data.SetImage(bmp);
        var ms = new MemoryStream();
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp)); enc.Save(ms);
        data.SetData("PNG", ms);
        Clipboard.SetDataObject(data, true);
    }

    string? ChooseSaveFolder(string? failed, Exception error)
    {
        status.Text = Loc.T("Не удалось сохранить: ") + error.Message;
        var message = Loc.T("Не удалось сохранить скриншот в папку:") + "\n" + failed + "\n\n" + error.Message
            + "\n\n" + Loc.T("Выбрать другую папку? При отмене скриншот останется в редакторе.");
        if (MessageBox.Show(this, message, "ScreenDraw", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return null;
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = Loc.T("Папка сохранения") };
        return dialog.ShowDialog(this) == true ? dialog.FolderName : null;
    }

    bool SaveToFolder(bool forceCopy = false, bool forPath = false)
    {
        string? folder = SaveLocation.Save(cfg.SaveDir,
            dir => WriteFile(System.IO.Path.Combine(dir, NewName()), forceCopy, forPath, finish: false),
            ChooseSaveFolder);
        if (folder == null) return false;
        if (!forPath) Finish((forceCopy ? Loc.T("Скопировано и сохранено: ") : Loc.T("Сохранено: ")) + lastPath);
        return true;
    }

    void Copy()
    {
        try { SaveToFolder(forceCopy: true); }
        catch (Exception ex) { status.Text = Loc.T("Не удалось сохранить: ") + ex.Message; }
    }

    void Save()
    {
        try { SaveToFolder(); }
        catch (Exception ex) { status.Text = Loc.T("Не удалось сохранить: ") + ex.Message; }
    }

    void SaveAs()
    {
        var d = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "PNG (*.png)|*.png|JPEG (*.jpg)|*.jpg", FileName = NewName(),
            InitialDirectory = Directory.Exists(cfg.SaveDir) ? cfg.SaveDir : null,
        };
        if (d.ShowDialog(this) == true)
        {
            try { WriteFile(d.FileName); }
            catch (Exception ex) { status.Text = Loc.T("Не удалось сохранить: ") + ex.Message; }
        }
    }

    /// <summary>Saves the result to <paramref name="path"/>. <paramref name="forPath"/>: only the file is wanted (the path goes to the clipboard afterwards).</summary>
    void WriteFile(string path, bool forceCopy = false, bool forPath = false, bool finish = true)
    {
        bool jpg = path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase);
        var bmp = Result(keyed: !jpg);
        BitmapEncoder enc = jpg ? new JpegBitmapEncoder { QualityLevel = 95 } : new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using (var fs = File.Create(path)) enc.Save(fs);
        // Remember only a successfully written file's folder, before clipboard/close.
        path = System.IO.Path.GetFullPath(path);
        cfg.SaveDir = System.IO.Path.GetDirectoryName(path)!;
        if (!Config.NoSave) cfg.RememberScreenshot(path);
        lastPath = path; dirty = false;
        if (forPath) return;
        if (forceCopy || cfg.CopyOnSave) { try { ToClipboard(bmp, alpha: !jpg && view.KeyedImage != null); } catch (Exception ex) { throw new InvalidOperationException(Loc.T("Буфер обмена: ") + ex.Message, ex); } }
        if (finish) Finish((forceCopy ? Loc.T("Скопировано и сохранено: ") : Loc.T("Сохранено: ")) + path);
    }

    /// <summary>Copies the file path as text; the image is saved first if it has not been saved yet or was edited since.</summary>
    void CopyPath()
    {
        try
        {
            if (lastPath == null || dirty || !File.Exists(lastPath))
            {
                if (!SaveToFolder(forPath: true)) return;
            }
            Clipboard.SetText(lastPath!);
            Finish(Loc.T("Путь скопирован: ") + lastPath);
        }
        catch (Exception ex) { status.Text = Loc.T("Не удалось скопировать путь: ") + ex.Message; }
    }
}
