using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Nikse.SubtitleEdit.Logic;
using Nikse.SubtitleEdit.Logic.Media;

namespace Nikse.SubtitleEdit.Features.Main;

/// <summary>
/// The small Find/Replace entry for the OCR fix list, opened from the subtitle text box's context
/// menu. It appears at the mouse pointer, Find is already filled with the selected word, Replace
/// with gets the focus, Add writes the pair and stays open for the next one, OK (or Enter) writes
/// and closes.
/// </summary>
public class OcrWordListWindow : Window
{
    private readonly TextBox _find;
    private readonly TextBox _replace;
    private readonly TextBlock _status;

    public OcrWordListWindow(Window owner, string find, PixelPoint? screenPoint)
    {
        UiUtil.InitializeWindow(this, GetType().Name);
        Title = "Word list";
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        MinWidth = 300;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowInTaskbar = false;

        // Placed here, not in Opened: by then the window is already on screen at the default spot.
        if (screenPoint is { } p)
        {
            Position = new PixelPoint(p.X + 8, p.Y + 8);
        }

        _find = new TextBox
        {
            Text = find ?? string.Empty,
            Width = 260,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        // The label lives in the box as a watermark and disappears as soon as typing starts.
        _replace = new TextBox
        {
            Width = 260,
            Watermark = "Replace with",
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        _status = new TextBlock
        {
            Text = string.Empty,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 280,
        };

        var grid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
            },
            Margin = new Thickness(12),
            RowSpacing = 6,
        };

        grid.Add(_find, 0, 0);
        grid.Add(_replace, 1, 0);
        grid.Add(_status, 2, 0);

        var buttonAdd = new Button { Content = "Add" };
        buttonAdd.Click += (_, _) => Write(keepOpen: true);

        var buttonOk = new Button { Content = "OK", Classes = { "primary" } };
        buttonOk.Click += (_, _) => Confirm();

        var buttonCancel = new Button { Content = "Cancel" };
        buttonCancel.Click += (_, _) => Close();

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { buttonAdd, buttonCancel, buttonOk },
        };
        grid.Add(buttons, 3, 0);

        Content = grid;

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
            _replace.Focus();
        };
    }

    private void Confirm()
    {
        if (Write(keepOpen: false))
        {
            Close();
        }
    }

    private bool Write(bool keepOpen)
    {
        var message = OcrFixListWriter.Add(_find.Text ?? string.Empty, _replace.Text ?? string.Empty);
        _status.Text = message;

        if (!keepOpen || !message.StartsWith("Added", StringComparison.Ordinal))
        {
            return message.StartsWith("Added", StringComparison.Ordinal);
        }

        _replace.Text = string.Empty;
        _replace.Focus();
        return true;
    }
}
