using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace ShapeShot;

/// <summary>Tray icon, global shortcut, and starting captures.</summary>
internal sealed class TrayApp : IDisposable
{
    private readonly Forms.NotifyIcon trayIcon;
    private readonly HotKey? hotKey;
    private CaptureSession? session;

    public TrayApp(Application app)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Capture Shape\tCtrl+Shift+S", null, (_, _) => StartCaptureAfterMenuCloses());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit ShapeShot", null, (_, _) => app.Shutdown());

        trayIcon = new Forms.NotifyIcon
        {
            Icon = CreateIcon(),
            Text = "ShapeShot — Ctrl+Shift+S",
            ContextMenuStrip = menu,
            Visible = true,
        };
        trayIcon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) StartCaptureAfterMenuCloses();
        };

        try
        {
            hotKey = new HotKey(ModifierKeys.Control | ModifierKeys.Shift, Key.S, StartCapture);
            trayIcon.ShowBalloonTip(3000, "ShapeShot is running",
                "Press Ctrl+Shift+S to capture a shape.", Forms.ToolTipIcon.Info);
        }
        catch (InvalidOperationException)
        {
            trayIcon.ShowBalloonTip(5000, "Shortcut unavailable",
                "Another app is using Ctrl+Shift+S. Click the ShapeShot tray icon to capture instead.",
                Forms.ToolTipIcon.Warning);
        }
    }

    private void StartCaptureAfterMenuCloses()
    {
        // Give the tray menu time to disappear so it isn't in the frozen frame.
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            StartCapture();
        };
        timer.Start();
    }

    private void StartCapture()
    {
        if (session != null) return;
        try
        {
            var shots = ScreenCapturer.CaptureAll();
            if (shots.Count == 0) return;
            session = new CaptureSession(shots, () => session = null);
            session.Begin();
        }
        catch (Exception ex)
        {
            session = null;
            MessageBox.Show($"Couldn't capture the screen.\n\n{ex.Message}", "ShapeShot",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>Draws the tray icon: a dashed lasso on a blue tile.</summary>
    private static Drawing.Icon CreateIcon()
    {
        using var bitmap = new Drawing.Bitmap(32, 32);
        using (var g = Drawing.Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Drawing.Color.Transparent);
            using var tile = new Drawing.SolidBrush(Drawing.Color.FromArgb(0, 120, 215));
            using var tilePath = RoundedRect(new Drawing.RectangleF(1, 1, 30, 30), 7);
            g.FillPath(tile, tilePath);
            using var pen = new Drawing.Pen(Drawing.Color.White, 2.5f)
            {
                DashStyle = Drawing.Drawing2D.DashStyle.Dash,
            };
            g.DrawEllipse(pen, 7, 7, 18, 18);
        }
        return Drawing.Icon.FromHandle(bitmap.GetHicon());
    }

    private static Drawing.Drawing2D.GraphicsPath RoundedRect(Drawing.RectangleF r, float radius)
    {
        var path = new Drawing.Drawing2D.GraphicsPath();
        float d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public void Dispose()
    {
        hotKey?.Dispose();
        trayIcon.Visible = false;
        trayIcon.Dispose();
    }
}
