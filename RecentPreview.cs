using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;

namespace ScreenDraw;

static class RecentPreview
{
    public const int Width = 224;
    public const int Height = 132;

    public static Bitmap? Load(string path)
    {
        Bitmap? preview = null;
        try
        {
            using var stream = File.OpenRead(path);
            using var source = Image.FromStream(stream);
            preview = new Bitmap(Width, Height);
            using var graphics = Graphics.FromImage(preview);
            graphics.Clear(TrayMenuTheme.Selection);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            double scale = Math.Min((double)Width / source.Width, (double)Height / source.Height);
            int width = Math.Clamp((int)Math.Round(source.Width * scale), 1, Width);
            int height = Math.Clamp((int)Math.Round(source.Height * scale), 1, Height);
            graphics.DrawImage(source, (Width - width) / 2, (Height - height) / 2, width, height);
            return preview;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or ExternalException or NotSupportedException)
        {
            preview?.Dispose();
            return null;
        }
    }
}
