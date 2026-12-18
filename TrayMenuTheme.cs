using System.Drawing;
using System.Windows.Forms;

namespace ScreenDraw;

static class TrayMenuTheme
{
    static readonly Color Background = Color.FromArgb(0x28, 0x2A, 0x36);
    static readonly Color Foreground = Color.FromArgb(0xF8, 0xF8, 0xF2);
    static readonly Color Muted = Color.FromArgb(0x62, 0x72, 0xA4);
    public static readonly Color Selection = Color.FromArgb(0x44, 0x47, 0x5A);

    static readonly ToolStripRenderer Renderer = new DarkRenderer();

    public static ContextMenuStrip CreateMenu()
    {
        var menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            ShowCheckMargin = false,
            Padding = new Padding(3, 5, 3, 5)
        };
        Apply(menu);
        return menu;
    }

    public static void Apply(ToolStrip strip)
    {
        strip.BackColor = Background;
        strip.ForeColor = Foreground;
        strip.Renderer = Renderer;
    }

    sealed class DarkRenderer : ToolStripRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            => Fill(e.Graphics, Background, e.AffectedBounds);

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var pen = new Pen(Selection);
            var (width, height) = (e.ToolStrip.Width, e.ToolStrip.Height);
            if (width > 0 && height > 0) e.Graphics.DrawRectangle(pen, 0, 0, width - 1, height - 1);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using var pen = new Pen(Selection);
            e.Graphics.DrawLine(pen, 7, y, e.Item.Width - 8, y);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Enabled && (e.Item.Selected || e.Item.Pressed))
                Fill(e.Graphics, Selection, new Rectangle(1, 0, e.Item.Width - 2, e.Item.Height));
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Foreground : Muted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item?.Enabled == false ? Muted : Foreground;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e)
        {
            var button = (ToolStripSplitButton)e.Item;
            if (button.ButtonSelected || button.ButtonPressed)
                Fill(e.Graphics, Selection, button.ButtonBounds);
            if (button.DropDownButtonSelected || button.DropDownButtonPressed)
                Fill(e.Graphics, Selection, button.DropDownButtonBounds);
            DrawArrow(new ToolStripArrowRenderEventArgs(e.Graphics, button,
                button.DropDownButtonBounds, Foreground, ArrowDirection.Down));
        }

        static void Fill(Graphics graphics, Color color, Rectangle bounds)
        {
            using var brush = new SolidBrush(color);
            graphics.FillRectangle(brush, bounds);
        }
    }
}
