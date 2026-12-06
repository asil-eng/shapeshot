using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace ShapeShot;

internal enum ShapeTool { Freehand, Rectangle, Ellipse, Polygon, Star, Heart }

internal static class ShapeToolInfo
{
    public static string Title(this ShapeTool tool) => tool.ToString();

    public static string Glyph(this ShapeTool tool) => tool switch
    {
        ShapeTool.Freehand => "✎",
        ShapeTool.Rectangle => "▭",
        ShapeTool.Ellipse => "◯",
        ShapeTool.Polygon => "⬠",
        ShapeTool.Star => "☆",
        ShapeTool.Heart => "♡",
        _ => "",
    };

    public static string Hint(this ShapeTool tool) => tool switch
    {
        ShapeTool.Freehand => "Hold and draw around what you want to capture",
        ShapeTool.Rectangle => "Drag to select · hold Shift for a square",
        ShapeTool.Ellipse => "Drag to select · hold Shift for a circle",
        ShapeTool.Polygon => "Click to add corners · double-click, Enter or click the first point to finish",
        _ => "Drag to size the shape · hold Shift to keep proportions",
    };
}

/// <summary>All geometry uses WPF view coordinates (origin top-left, y down).</summary>
internal static class ShapePaths
{
    public static Rect Box(Point a, Point b, bool square)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        if (square)
        {
            double side = Math.Max(Math.Abs(dx), Math.Abs(dy));
            dx = dx < 0 ? -side : side;
            dy = dy < 0 ? -side : side;
        }
        return new Rect(Math.Min(a.X, a.X + dx), Math.Min(a.Y, a.Y + dy), Math.Abs(dx), Math.Abs(dy));
    }

    public static Geometry For(ShapeTool tool, Rect r)
    {
        Geometry g = tool switch
        {
            ShapeTool.Ellipse => new EllipseGeometry(r),
            ShapeTool.Star => Star(r),
            ShapeTool.Heart => Heart(r),
            _ => new RectangleGeometry(r),
        };
        g.Freeze();
        return g;
    }

    public static Geometry Star(Rect r, int points = 5, double innerRatio = 0.45)
    {
        var center = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        double rx = r.Width / 2, ry = r.Height / 2;
        var corners = new List<Point>();
        for (int i = 0; i < points * 2; i++)
        {
            double angle = Math.PI / 2 + i * Math.PI / points;
            double k = i % 2 == 0 ? 1 : innerRatio;
            corners.Add(new Point(center.X + Math.Cos(angle) * rx * k, center.Y - Math.Sin(angle) * ry * k));
        }
        return Polygon(corners, closed: true);
    }

    public static Geometry Heart(Rect r)
    {
        // Normalised coordinates with y measured upwards from the bottom tip.
        Point P(double x, double y) => new(r.X + x * r.Width, r.Bottom - y * r.Height);

        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(P(0.5, 0), isFilled: true, isClosed: true);
            c.BezierTo(P(0.38, 0.14), P(0, 0.36), P(0, 0.62), true, true);
            c.BezierTo(P(0, 0.86), P(0.1, 1), P(0.25, 1), true, true);
            c.BezierTo(P(0.4, 1), P(0.5, 0.9), P(0.5, 0.78), true, true);
            c.BezierTo(P(0.5, 0.9), P(0.6, 1), P(0.75, 1), true, true);
            c.BezierTo(P(0.9, 1), P(1, 0.86), P(1, 0.62), true, true);
            c.BezierTo(P(1, 0.36), P(0.62, 0.14), P(0.5, 0), true, true);
        }
        g.Freeze();
        return g;
    }

    /// <summary>Smooths a shaky freehand line with quadratic curves through the midpoints.</summary>
    public static Geometry Smooth(IReadOnlyList<Point> pts, bool closed)
    {
        var g = new StreamGeometry();
        if (pts.Count == 0) return g;
        using (var c = g.Open())
        {
            c.BeginFigure(pts[0], isFilled: true, isClosed: closed);
            if (pts.Count < 3)
            {
                for (int i = 1; i < pts.Count; i++) c.LineTo(pts[i], true, true);
            }
            else
            {
                for (int i = 1; i < pts.Count - 1; i++)
                {
                    var mid = new Point((pts[i].X + pts[i + 1].X) / 2, (pts[i].Y + pts[i + 1].Y) / 2);
                    c.QuadraticBezierTo(pts[i], mid, true, true);
                }
                c.LineTo(pts[^1], true, true);
            }
        }
        g.Freeze();
        return g;
    }

    public static Geometry Polygon(IReadOnlyList<Point> pts, bool closed)
    {
        var g = new StreamGeometry();
        if (pts.Count == 0) return g;
        using (var c = g.Open())
        {
            c.BeginFigure(pts[0], isFilled: true, isClosed: closed);
            for (int i = 1; i < pts.Count; i++) c.LineTo(pts[i], true, true);
        }
        g.Freeze();
        return g;
    }

    public static double Distance(Point a, Point b) => (a - b).Length;
}
