using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Nikse.SubtitleEdit.Logic;
using Nikse.SubtitleEdit.Logic.Config;
using Nikse.SubtitleEdit.Logic.Media;

namespace Nikse.SubtitleEdit.Features.Main;

/// <summary>
/// The small Find/Replace entry for the OCR fix list, opened from the subtitle text box's context
/// menu. No title bar, boxes side by side, Find already filled with the selected word, the caret
/// in Replace with, Enter = OK.
/// </summary>
public class OcrWordListWindow : Window
{
    private readonly TextBox _find;
    private readonly TextBox _replace;
    private readonly TextBlock _status;
    private readonly PixelPoint? _anchor;

    public OcrWordListWindow(Window owner, string find, PixelPoint? screenPoint)
    {
        UiUtil.InitializeWindow(this, GetType().Name);
        Title = "Word list";
        WindowDecorations = WindowDecorations.None;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        FontSize = Math.Max(9, Se.Settings.Appearance.SubtitleTextBoxFontSize - 1);

        _anchor = screenPoint;

        _find = new TextBox
        {
            Text = find ?? string.Empty,
            Width = 150,
        };

        // The label lives in the box as a watermark and disappears as soon as typing starts.
        _replace = new TextBox
        {
            Width = 150,
            Watermark = "Replace with",
        };

        _status = new TextBlock
        {
            Text = string.Empty,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 310,
        };

        var boxes = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { _find, _replace },
        };

        var buttonOk = new Button { Content = "OK", Classes = { "primary" } };
        buttonOk.Click += (_, _) => Confirm();

        var buttonCancel = new Button { Content = "Cancel" };
        buttonCancel.Click += (_, _) => Close();

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { buttonCancel, buttonOk },
        };

        var root = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 6,
            Margin = new Thickness(10),
            Children = { boxes, _status, buttons },
        };
        Content = root;

        // Enter is OK: after typing the correction the hand stays on the keyboard.
        _replace.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                Confirm();
            }
        };

        Opened += (_, _) =>
        {
            PlaceAtAnchor();
            _replace.Focus();
        };

        // No title bar: Escape is the way out.
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };

        Position = ClampToScreen(screenPoint);
    }

    private void PlaceAtAnchor()
    {
        // Set again once the window exists: with SizeToContent the first Position can be overridden
        // by the layout pass, which is what threw the dialog around the screen.
        var target = ClampToScreen(_anchor);
        if (Position != target)
        {
            Position = target;
        }
    }

    private PixelPoint ClampToScreen(PixelPoint? point)
    {
        if (point is not { } p)
        {
            return Position;
        }

        var screen = Screens?.ScreenFromPoint(p) ?? Screens?.Primary;
        var area = screen?.WorkingArea ?? new PixelRect(0, 0, 1920, 1080);
        var width = (int)Math.Max(Bounds.Width, 300);
        var height = (int)Math.Max(Bounds.Height, 90);

        var x = Math.Clamp(p.X + 8, area.X + 4, Math.Max(area.X + 4, area.Right - width - 4));
        var y = Math.Clamp(p.Y + 8, area.Y + 4, Math.Max(area.Y + 4, area.Bottom - height - 4));
        return new PixelPoint(x, y);
    }

    private void Confirm()
    {
        var message = OcrFixListWriter.Add(_find.Text ?? string.Empty, _replace.Text ?? string.Empty);
        _status.Text = message;
        if (message.StartsWith("Added", StringComparison.Ordinal))
        {
            Close();
        }
    }
}
