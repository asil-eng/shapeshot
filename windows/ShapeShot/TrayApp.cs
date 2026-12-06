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

    /// <summary>Loads the app icon embedded in the exe, at the tray's size.</summary>
    private static Drawing.Icon CreateIcon()
    {
        using var stream = typeof(TrayApp).Assembly.GetManifestResourceStream("ShapeShot.ico");
        return stream != null
            ? new Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize)
            : Drawing.SystemIcons.Application;
    }

    public void Dispose()
    {
        hotKey?.Dispose();
        trayIcon.Visible = false;
        trayIcon.Dispose();
    }
}
