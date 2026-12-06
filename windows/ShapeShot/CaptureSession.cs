using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace ShapeShot;

/// <summary>One capture, from the frozen screen to copy or save. Owns one overlay per display.</summary>
internal sealed class CaptureSession
{
    public enum Output { Copy, Save }

    private const string SettingsKey = @"Software\ShapeShot";

    private readonly List<OverlayWindow> windows;
    private readonly Action onEnd;
    private bool ended;

    public ShapeTool Tool { get; private set; }

    public CaptureSession(IEnumerable<ScreenShot> shots, Action onEnd)
    {
        this.onEnd = onEnd;
        Tool = LoadTool();
        windows = shots.Select(s => new OverlayWindow(s, this)).ToList();
    }

    public void Begin()
    {
        var cursor = Forms.Cursor.Position;
        foreach (var w in windows) w.Show();
        foreach (var w in windows) w.PlaceOnScreen();

        var keyWindow = windows.FirstOrDefault(w => w.Bounds.Contains(cursor)) ?? windows[0];
        foreach (var w in windows) w.SetToolbarVisible(w == keyWindow);
        keyWindow.Activate();
        keyWindow.Focus();
    }

    public void Select(ShapeTool tool)
    {
        Tool = tool;
        SaveTool(tool);
        foreach (var w in windows) w.ToolDidChange();
    }

    /// <summary>Only one display can hold a selection at a time.</summary>
    public void UserBeganSelection(OverlayWindow window)
    {
        foreach (var w in windows.Where(w => w != window)) w.Reset();
        if (!window.IsActive) window.Activate();
    }

    public void Complete(Geometry path, OverlayWindow window, Output output)
    {
        var result = ImageCropper.Crop(window.Snapshot, path, window.ViewSize);
        End();
        if (result == null)
        {
            SystemSounds.Beep.Play();
            return;
        }

        if (output == Output.Copy)
        {
            CopyToClipboard(result);
        }
        else
        {
            // Show the dialog once the overlays are gone.
            Application.Current.Dispatcher.InvokeAsync(() => Save(result));
        }
    }

    public void Cancel() => End();

    private void End()
    {
        if (ended) return;
        ended = true;
        foreach (var w in windows) w.Close();
        windows.Clear();
        onEnd();
    }

    private static void CopyToClipboard(BitmapSource image)
    {
        var data = new DataObject();
        data.SetImage(image);                                   // for apps that only read bitmaps
        data.SetData("PNG", new MemoryStream(EncodePng(image)), false); // keeps transparency (Office, browsers, Figma…)

        // The clipboard can be briefly locked by another app.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(data, true);
                return;
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                Thread.Sleep(50);
            }
        }
        SystemSounds.Beep.Play();
    }

    private static void Save(BitmapSource image)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "PNG image (*.png)|*.png",
            DefaultExt = ".png",
            FileName = $"ShapeShot {DateTime.Now:yyyy-MM-dd 'at' HH.mm.ss}.png",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            File.WriteAllBytes(dialog.FileName, EncodePng(image));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Couldn't save the image.\n\n{ex.Message}", "ShapeShot",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static byte[] EncodePng(BitmapSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static ShapeTool LoadTool()
    {
        using var key = Registry.CurrentUser.OpenSubKey(SettingsKey);
        return key?.GetValue("LastTool") is int value && Enum.IsDefined(typeof(ShapeTool), value)
            ? (ShapeTool)value
            : ShapeTool.Freehand;
    }

    private static void SaveTool(ShapeTool tool)
    {
        using var key = Registry.CurrentUser.CreateSubKey(SettingsKey);
        key.SetValue("LastTool", (int)tool, RegistryValueKind.DWord);
    }
}
