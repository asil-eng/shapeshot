using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Drawing = System.Drawing;

namespace ShapeShot;

/// <summary>A borderless window that covers one display, shows its frozen frame and lets the user draw a shape.</summary>
internal sealed class OverlayWindow : Window
{
    private enum Phase { Idle, Dragging, Polygon, Done }

    private readonly CaptureSession session;

    private readonly Grid root = new();
    private readonly Canvas canvas = new();
    private readonly Path dimPath = new()
    {
        Fill = new SolidColorBrush(Color.FromArgb(115, 0, 0, 0)),
        IsHitTestVisible = false,
    };
    private readonly Path outlineDark = new()
    {
        Stroke = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)),
        StrokeThickness = 3,
        StrokeLineJoin = PenLineJoin.Round,
        IsHitTestVisible = false,
    };
    private readonly Path outlineLight = new()
    {
        Stroke = Brushes.White,
        StrokeThickness = 1.5,
        StrokeDashArray = new DoubleCollection { 4, 2.67 }, // 6px dash, 4px gap
        StrokeLineJoin = PenLineJoin.Round,
        IsHitTestVisible = false,
    };
    private readonly Path handles = new()
    {
        Fill = Brushes.White,
        Stroke = new SolidColorBrush(Color.FromRgb(0, 120, 215)),
        StrokeThickness = 1.5,
        IsHitTestVisible = false,
    };

    private ToolbarView? toolbar;
    private ActionBarView? actionBar;

    private Phase phase = Phase.Idle;
    private Point dragStart;
    private readonly List<Point> freehandPoints = new();
    private readonly List<Point> polygonPoints = new();
    private Geometry? selection;

    /// <summary>The display's area in physical pixels.</summary>
    public Drawing.Rectangle Bounds { get; }

    /// <summary>The frozen frame shown in this window.</summary>
    public BitmapSource Snapshot { get; }

    public Size ViewSize => new(root.ActualWidth, root.ActualHeight);

    private ShapeTool Tool => session.Tool;

    public OverlayWindow(ScreenShot shot, CaptureSession session)
    {
        this.session = session;
        Bounds = shot.Bounds;
        Snapshot = shot.Image;

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Background = Brushes.Black;
        // Position and size are set in physical pixels by PlaceOnScreen, because WPF's
        // Left/Top/Width/Height are in DIPs, which differ per display on mixed-DPI setups.
        WindowStartupLocation = WindowStartupLocation.Manual;
        Cursor = Cursors.Cross;
        Title = "ShapeShot";

        var image = new Image { Source = Snapshot, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);

        canvas.Children.Add(dimPath);
        canvas.Children.Add(outlineDark);
        canvas.Children.Add(outlineLight);
        canvas.Children.Add(handles);

        root.Children.Add(image);
        root.Children.Add(canvas);
        Content = root;

        SourceInitialized += (_, _) => PlaceOnScreen();
        root.SizeChanged += (_, _) => Render(selection ?? CurrentPreview(), CurrentHandles());
    }

    /// <summary>Sizes the window to exactly cover its display, in physical pixels.</summary>
    public void PlaceOnScreen()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        SetWindowPos(hwnd, HWND_TOPMOST, Bounds.Left, Bounds.Top, Bounds.Width, Bounds.Height, SWP_NOACTIVATE);
    }

    // MARK: Toolbar

    public void SetToolbarVisible(bool visible)
    {
        if (visible && toolbar == null)
        {
            toolbar = new ToolbarView(Tool, session.Select);
            root.Children.Add(toolbar);
        }
        else if (!visible && toolbar != null)
        {
            root.Children.Remove(toolbar);
            toolbar = null;
        }
    }

    public void ToolDidChange()
    {
        toolbar?.Show(Tool);
        if (phase != Phase.Done) Reset();
    }

    // MARK: Rendering

    private void Render(Geometry? path, IReadOnlyList<Point>? corners = null)
    {
        var dim = new GeometryGroup { FillRule = FillRule.EvenOdd };
        dim.Children.Add(new RectangleGeometry(new Rect(ViewSize)));
        if (path != null) dim.Children.Add(path);
        dimPath.Data = dim;

        outlineDark.Data = path;
        outlineLight.Data = path;

        if (corners is { Count: > 0 })
        {
            var dots = new GeometryGroup();
            for (int i = 0; i < corners.Count; i++)
            {
                double r = i == 0 && corners.Count >= 3 ? 5 : 3.5; // bigger first dot = "click here to close"
                dots.Children.Add(new EllipseGeometry(corners[i], r, r));
            }
            handles.Data = dots;
        }
        else
        {
            handles.Data = null;
        }
    }

    private Geometry? CurrentPreview() => phase switch
    {
        Phase.Polygon => ShapePaths.Polygon(polygonPoints, closed: false),
        _ => null,
    };

    private IReadOnlyList<Point>? CurrentHandles() => phase == Phase.Polygon ? polygonPoints : null;

    private void SetMarchingAnts(bool on)
    {
        if (on)
        {
            var animation = new DoubleAnimation(0, -6.67, TimeSpan.FromSeconds(0.5)) { RepeatBehavior = RepeatBehavior.Forever };
            outlineLight.BeginAnimation(Shape.StrokeDashOffsetProperty, animation);
        }
        else
        {
            outlineLight.BeginAnimation(Shape.StrokeDashOffsetProperty, null);
        }
    }

    // MARK: State

    public void Reset()
    {
        phase = Phase.Idle;
        freehandPoints.Clear();
        polygonPoints.Clear();
        selection = null;
        if (actionBar != null)
        {
            canvas.Children.Remove(actionBar);
            actionBar = null;
        }
        if (IsMouseCaptured) ReleaseMouseCapture();
        SetMarchingAnts(false);
        Render(null);
    }

    private void Finish(Geometry path)
    {
        var box = path.Bounds;
        if (box.Width < 4 || box.Height < 4)
        {
            Reset();
            return;
        }

        phase = Phase.Done;
        selection = path;
        freehandPoints.Clear();
        polygonPoints.Clear();
        Render(path);
        SetMarchingAnts(true);
        ShowActionBar(box);
    }

    private void ShowActionBar(Rect box)
    {
        if (actionBar != null) canvas.Children.Remove(actionBar);
        actionBar = new ActionBarView(
            copy: () => Output(CaptureSession.Output.Copy),
            save: () => Output(CaptureSession.Output.Save),
            redraw: Reset,
            cancel: session.Cancel);

        actionBar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = actionBar.DesiredSize;
        var view = ViewSize;
        const double gap = 12;

        double y = box.Bottom + gap;                                  // below the shape
        if (y + size.Height > view.Height - gap) y = box.Top - gap - size.Height; // otherwise above it
        if (y < gap) y = Math.Max(Math.Min(box.Bottom - size.Height - gap, view.Height - size.Height - gap), gap); // otherwise inside it
        double x = Math.Min(Math.Max(box.X + box.Width / 2 - size.Width / 2, gap), view.Width - size.Width - gap);

        Canvas.SetLeft(actionBar, x);
        Canvas.SetTop(actionBar, y);
        canvas.Children.Add(actionBar);
    }

    private void Output(CaptureSession.Output output)
    {
        if (phase == Phase.Done && selection != null) session.Complete(selection, this, output);
    }

    // MARK: Mouse

    private Point Position(MouseEventArgs e)
    {
        var p = e.GetPosition(root);
        return new Point(Math.Clamp(p.X, 0, root.ActualWidth), Math.Clamp(p.Y, 0, root.ActualHeight));
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var p = Position(e);
        Focus();

        if (Tool == ShapeTool.Polygon)
        {
            if (phase != Phase.Polygon)
            {
                Reset();
                session.UserBeganSelection(this);
                phase = Phase.Polygon;
            }
            if (polygonPoints.Count >= 3 &&
                (e.ClickCount >= 2 || ShapePaths.Distance(p, polygonPoints[0]) < 10))
            {
                Finish(ShapePaths.Polygon(polygonPoints, closed: true));
                return;
            }
            if (polygonPoints.Count == 0 || ShapePaths.Distance(polygonPoints[^1], p) > 1)
            {
                polygonPoints.Add(p);
            }
            Render(ShapePaths.Polygon(polygonPoints, closed: false), polygonPoints);
            return;
        }

        Reset();
        session.UserBeganSelection(this);
        phase = Phase.Dragging;
        dragStart = p;
        freehandPoints.Add(p);
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = Position(e);

        if (phase == Phase.Dragging && e.LeftButton == MouseButtonState.Pressed)
        {
            if (Tool == ShapeTool.Freehand)
            {
                if (ShapePaths.Distance(freehandPoints[^1], p) >= 1.5)
                {
                    freehandPoints.Add(p);
                    Render(ShapePaths.Smooth(freehandPoints, closed: false));
                }
            }
            else
            {
                var box = ShapePaths.Box(dragStart, p, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
                Render(ShapePaths.For(Tool, box));
            }
        }
        else if (phase == Phase.Polygon && polygonPoints.Count > 0)
        {
            var preview = new List<Point>(polygonPoints) { p };
            Render(ShapePaths.Polygon(preview, closed: false), polygonPoints);
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (phase != Phase.Dragging) return;
        ReleaseMouseCapture();
        var p = Position(e);

        if (Tool == ShapeTool.Freehand)
        {
            freehandPoints.Add(p);
            if (freehandPoints.Count < 3)
            {
                Reset();
                return;
            }
            Finish(ShapePaths.Smooth(freehandPoints, closed: true));
        }
        else
        {
            var box = ShapePaths.Box(dragStart, p, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
            Finish(ShapePaths.For(Tool, box));
        }
    }

    // MARK: Keyboard

    protected override void OnKeyDown(KeyEventArgs e)
    {
        bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        e.Handled = true;

        switch (e.Key)
        {
            case Key.Escape:
                session.Cancel();
                return;
            case Key.Enter:
                if (phase == Phase.Polygon && polygonPoints.Count >= 3)
                    Finish(ShapePaths.Polygon(polygonPoints, closed: true));
                else
                    Output(CaptureSession.Output.Copy);
                return;
            case Key.Back when phase == Phase.Polygon && polygonPoints.Count > 0:
                polygonPoints.RemoveAt(polygonPoints.Count - 1);
                Render(ShapePaths.Polygon(polygonPoints, closed: false), polygonPoints);
                return;
            case Key.S when ctrl:
                Output(CaptureSession.Output.Save);
                return;
            case Key.C when ctrl:
                Output(CaptureSession.Output.Copy);
                return;
            case Key.R when !ctrl:
                Reset();
                return;
        }

        int number = e.Key switch
        {
            >= Key.D1 and <= Key.D6 => e.Key - Key.D1 + 1,
            >= Key.NumPad1 and <= Key.NumPad6 => e.Key - Key.NumPad1 + 1,
            _ => 0,
        };
        if (number > 0 && !ctrl)
        {
            session.Select((ShapeTool)(number - 1));
            return;
        }

        e.Handled = false;
        base.OnKeyDown(e);
    }

    // MARK: Win32

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOACTIVATE = 0x0010;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
}
