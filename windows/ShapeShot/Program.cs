using System;
using System.Threading;
using System.Windows;

namespace ShapeShot;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        // Only one copy may run, so the shortcut isn't registered twice.
        using var mutex = new Mutex(true, "ShapeShot.SingleInstance", out bool isFirstInstance);
        if (!isFirstInstance) return;

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        using var tray = new TrayApp(app);
        app.Run();
    }
}
