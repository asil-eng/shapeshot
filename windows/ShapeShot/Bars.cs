using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace ShapeShot;

/// <summary>Dark rounded panel used for the floating bars.</summary>
internal abstract class FloatingBar : Border
{
    protected FloatingBar()
    {
        CornerRadius = new CornerRadius(10);
        Background = new SolidColorBrush(Color.FromArgb(235, 32, 32, 32));
        BorderBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
        BorderThickness = new Thickness(1);
        Padding = new Thickness(8);
        Cursor = Cursors.Arrow;
        TextElement.SetForeground(this, Brushes.White);
        // Clicks on the bar itself must not start a new selection.
        MouseLeftButtonDown += (_, e) => e.Handled = true;
    }

    protected static Button MakeButton(string text, string tip, Action onClick)
    {
        var button = new Button
        {
            Content = text,
            ToolTip = tip,
            Focusable = false,
            Margin = new Thickness(2),
            Padding = new Thickness(10, 5, 10, 5),
        };
        button.Click += (_, _) => onClick();
        return button;
    }
}

/// <summary>Tool picker shown at the top of the screen.</summary>
internal sealed class ToolbarView : FloatingBar
{
    private readonly Dictionary<ShapeTool, ToggleButton> buttons = new();
    private readonly TextBlock hint;

    public ToolbarView(ShapeTool selected, Action<ShapeTool> onSelect)
    {
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Top;
        Margin = new Thickness(0, 24, 0, 0);

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (ShapeTool tool in Enum.GetValues(typeof(ShapeTool)))
        {
            var button = new ToggleButton
            {
                Content = $"{tool.Glyph()}  {tool.Title()}",
                ToolTip = $"{tool.Title()} ({(int)tool + 1})",
                Focusable = false,
                Margin = new Thickness(2),
                Padding = new Thickness(10, 5, 10, 5),
            };
            button.Click += (_, _) => onSelect(tool);
            buttons[tool] = button;
            row.Children.Add(button);
        }

        hint = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.FromRgb(200, 200, 200)),
            FontSize = 12,
            Margin = new Thickness(0, 6, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        var column = new StackPanel();
        column.Children.Add(row);
        column.Children.Add(hint);
        Child = column;

        Show(selected);
    }

    public void Show(ShapeTool tool)
    {
        foreach (var (t, button) in buttons) button.IsChecked = t == tool;
        hint.Text = $"{tool.Hint()}   ·   Esc to cancel";
    }
}

/// <summary>Copy / Save / Redraw / Cancel, shown after a shape is drawn.</summary>
internal sealed class ActionBarView : FloatingBar
{
    public ActionBarView(Action copy, Action save, Action redraw, Action cancel)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var copyButton = MakeButton("Copy", "Copy to clipboard (Enter)", copy);
        copyButton.FontWeight = FontWeights.SemiBold;
        row.Children.Add(copyButton);
        row.Children.Add(MakeButton("Save", "Save as PNG (Ctrl+S)", save));
        row.Children.Add(MakeButton("Redraw", "Draw again (R)", redraw));
        row.Children.Add(MakeButton("Cancel", "Cancel (Esc)", cancel));
        Child = row;
    }
}
