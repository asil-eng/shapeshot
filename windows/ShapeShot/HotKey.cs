using System;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace ShapeShot;

/// <summary>A system-wide keyboard shortcut (Win32 RegisterHotKey).</summary>
internal sealed class HotKey : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;
    private const int HotKeyId = 0x5348;

    private readonly HwndSource source;
    private readonly Action action;

    public HotKey(ModifierKeys modifiers, Key key, Action action)
    {
        this.action = action;

        // Hidden window that receives the WM_HOTKEY message.
        source = new HwndSource(new HwndSourceParameters("ShapeShotHotKey") { Width = 0, Height = 0, WindowStyle = 0 });
        source.AddHook(WndProc);

        // WPF's ModifierKeys values match the Win32 MOD_* flags.
        uint mods = (uint)modifiers | MOD_NOREPEAT;
        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        if (!RegisterHotKey(source.Handle, HotKeyId, mods, vk))
        {
            source.Dispose();
            throw new InvalidOperationException("The shortcut is already in use.");
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotKeyId)
        {
            action();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterHotKey(source.Handle, HotKeyId);
        source.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
