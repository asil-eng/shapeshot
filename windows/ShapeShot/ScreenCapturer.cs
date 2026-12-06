using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace ShapeShot;

/// <param name="Bounds">The display's area in physical pixels (virtual-screen coordinates).</param>
/// <param name="Image">The frozen frame of that display.</param>
internal sealed record ScreenShot(Drawing.Rectangle Bounds, BitmapSource Image);

internal static class ScreenCapturer
{
    /// <summary>Freezes every display by copying one full-resolution frame of each.</summary>
    public static List<ScreenShot> CaptureAll()
    {
        var shots = new List<ScreenShot>();
        foreach (var screen in Forms.Screen.AllScreens)
        {
            var b = screen.Bounds;
            using var bitmap = new Drawing.Bitmap(b.Width, b.Height, Drawing.Imaging.PixelFormat.Format32bppRgb);
            using (var g = Drawing.Graphics.FromImage(bitmap))
            {
                // CaptureBlt includes layered (transparent / acrylic) windows.
                g.CopyFromScreen(b.Left, b.Top, 0, 0, b.Size,
                    Drawing.CopyPixelOperation.SourceCopy | Drawing.CopyPixelOperation.CaptureBlt);
            }
            shots.Add(new ScreenShot(b, ToBitmapSource(bitmap)));
        }
        return shots;
    }

    private static BitmapSource ToBitmapSource(Drawing.Bitmap bitmap)
    {
        var rect = new Drawing.Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var data = bitmap.LockBits(rect, Drawing.Imaging.ImageLockMode.ReadOnly, bitmap.PixelFormat);
        try
        {
            var source = BitmapSource.Create(bitmap.Width, bitmap.Height, 96, 96, PixelFormats.Bgr32, null,
                data.Scan0, data.Stride * bitmap.Height, data.Stride);
            source.Freeze();
            return source;
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }
}
