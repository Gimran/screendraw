using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;

namespace ScreenDraw;

static class RecentPreview
{
    const int Width = 112;
    const int Height = 66;

    public static Bitmap? Load(string path)
    {
        Bitmap? preview = null;
        try
        {
            using var stream = File.OpenRead(path);
            using var source = Image.FromStream(stream);
            preview = new Bitmap(Width, Height);
            using var graphics = Graphics.FromImage(preview);
            graphics.Clear(Color.FromArgb(0x44, 0x47, 0x5A));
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
