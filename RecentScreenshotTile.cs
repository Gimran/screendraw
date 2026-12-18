using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace ScreenDraw;

sealed class RecentScreenshotTile : ToolStripControlHost
{
    public RecentScreenshotTile(string path, Action open, Action copyPath, Action showInFolder)
        : base(new Panel { Size = new Size(RecentPreview.Width + 4, RecentPreview.Height + 4) })
    {
        var panel = (Panel)Control;
        var preview = RecentPreview.Load(path);
        var name = Path.GetFileName(path);
        AccessibleName = name;
        AutoSize = false;
        Size = panel.Size;
        Margin = new Padding(2);
        Padding = Padding.Empty;

        var image = MakeButton(name, open, new Rectangle(2, 2, RecentPreview.Width, RecentPreview.Height));
        image.BackColor = TrayMenuTheme.Selection;
        image.Image = preview;
        if (preview == null)
        {
            image.Text = name;
            image.TextAlign = ContentAlignment.BottomCenter;
            image.AutoEllipsis = true;
        }

        var copy = MakeButton(Loc.T("Копировать путь"), copyPath, new Rectangle(RecentPreview.Width - 44, 5, 20, 20));
        var folder = MakeButton(Loc.T("Показать в папке"), showInFolder, new Rectangle(RecentPreview.Width - 21, 5, 20, 20));
        copy.Paint += (_, e) => DrawCopy(e.Graphics);
        folder.Paint += (_, e) => DrawFolder(e.Graphics);

        panel.Controls.Add(image);
        panel.Controls.Add(copy);
        panel.Controls.Add(folder);
        copy.BringToFront();
        folder.BringToFront();

        var tips = new ToolTip();
        tips.SetToolTip(image, path);
        tips.SetToolTip(copy, copy.AccessibleName);
        tips.SetToolTip(folder, folder.AccessibleName);
        Disposed += (_, _) =>
        {
            tips.Dispose();
            preview?.Dispose();
        };
    }

    static Button MakeButton(string label, Action click, Rectangle bounds)
    {
        var button = new Button
        {
            AccessibleName = label,
            Bounds = bounds,
            BackColor = TrayMenuTheme.Background,
            ForeColor = TrayMenuTheme.Foreground,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            UseMnemonic = false,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = TrayMenuTheme.Selection;
        button.FlatAppearance.MouseDownBackColor = TrayMenuTheme.Selection;
        button.Click += (_, _) => click();
        return button;
    }

    static void DrawCopy(Graphics graphics)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(TrayMenuTheme.Foreground, 1.3f) { LineJoin = LineJoin.Round };
        graphics.DrawLines(pen, new Point[] { new(5, 13), new(5, 5), new(12, 5) });
        graphics.DrawRectangle(pen, 8, 8, 7, 8);
    }

    static void DrawFolder(Graphics graphics)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(TrayMenuTheme.Foreground, 1.3f) { LineJoin = LineJoin.Round };
        graphics.DrawPolygon(pen, new Point[] { new(4, 6), new(9, 6), new(11, 8), new(16, 8), new(16, 15), new(4, 15) });
    }
}
