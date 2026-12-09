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
/// menu. It appears at the mouse pointer, Find is already filled with the selected word, Add writes
/// the pair and stays open for the next one, OK writes and closes.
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
        MinWidth = 340;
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
            Width = 200,
            Watermark = "wrong word",
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        _replace = new TextBox
        {
            Width = 200,
            Watermark = "correct word",
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        _status = new TextBlock
        {
            Text = string.Empty,
            Foreground = EditorChrome.PanelBrush,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 300,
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
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
            },
            Margin = new Thickness(12),
            RowSpacing = 6,
            ColumnSpacing = 8,
        };

        AddLabel(grid, "Find", 0);
        grid.Add(_find, 0, 1);
        AddLabel(grid, "Replace with", 1);
        grid.Add(_replace, 1, 1);
        grid.Add(_status, 2, 0);
        Grid.SetColumnSpan(_status, 2);

        var buttonAdd = new Button { Content = "Add" };
        buttonAdd.Click += (_, _) => Write(keepOpen: true);

        var buttonOk = new Button { Content = "OK", Classes = { "primary" } };
        buttonOk.Click += (_, _) =>
        {
            if (Write(keepOpen: false))
            {
                Close();
            }
        };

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
        Grid.SetColumnSpan(buttons, 2);

        Content = grid;

        Opened += (_, _) =>
        {
            _find.Focus();
            _find.SelectAll();
        };
    }

    private static void AddLabel(Grid grid, string text, int row)
    {
        grid.Add(new TextBlock
        {
            Text = text,
            VerticalAlignment = VerticalAlignment.Center,
        }, row, 0);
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
