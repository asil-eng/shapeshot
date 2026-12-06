using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShapeShot;

internal static class ImageCropper
{
    /// <summary>
    /// Cuts <paramref name="path"/> out of <paramref name="image"/>. Everything outside the path is
    /// transparent and the result is trimmed to the path's bounds. The path is in view units (DIPs);
    /// <paramref name="viewSize"/> is the size the image was shown at.
    /// </summary>
    public static BitmapSource? Crop(BitmapSource image, Geometry path, Size viewSize)
    {
        var bounds = path.Bounds;
        bounds.Intersect(new Rect(viewSize));
        if (bounds.IsEmpty || bounds.Width < 1 || bounds.Height < 1) return null;

        double sx = image.PixelWidth / viewSize.Width;
        double sy = image.PixelHeight / viewSize.Height;

        // Snap to whole pixels so the copy is 1:1 with the screen (no blur).
        int px = (int)Math.Floor(bounds.X * sx);
        int py = (int)Math.Floor(bounds.Y * sy);
        int pw = Math.Max(1, (int)Math.Ceiling(bounds.Right * sx) - px);
        int ph = Math.Max(1, (int)Math.Ceiling(bounds.Bottom * sy) - py);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (var dc = visual.RenderOpen())
        {
            var m = Matrix.Identity;
            m.Scale(sx, sy);
            m.Translate(-px, -py);
            dc.PushTransform(new MatrixTransform(m));
            dc.PushClip(path);
            dc.DrawImage(image, new Rect(viewSize));
        }

        var output = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32);
        output.Render(visual);
        output.Freeze();
        return output;
    }
}
