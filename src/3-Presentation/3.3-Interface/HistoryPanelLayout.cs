// HistoryPanelLayout.cs (subset 3.3 Interface)
//
// WHAT: another part of the HistoryPanel class ("partial class"): how the
// panel is laid out (its top bar and the place of the text), the B, I and
// U buttons following the style at the cursor, and the switch between
// "This date" and "All dates" (0.46.0).
//
// WHY THE BUTTONS CANNOT TAKE THE FOCUS (Focusable = false): clicking B
// must leave the cursor in the text, as in a word processor; a button that
// took the focus would also make the panel hand the typing to the map
// (HistoryPanel.cs, "when typing becomes part of the map") at every click.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Layout and buttons of the history panel (see the file header).</summary>
public sealed partial class HistoryPanel
{
    /// <summary>The B, I and U buttons' states, for tests: which ones are pressed.</summary>
    public TextStyle ButtonsShown
    {
        get
        {
            TextStyle shown = TextStyle.None;
            shown |= boldButton.IsChecked == true ? TextStyle.Bold : TextStyle.None;
            shown |= italicButton.IsChecked == true ? TextStyle.Italic : TextStyle.None;
            shown |= underlineButton.IsChecked == true ? TextStyle.Underline : TextStyle.None;
            return shown;
        }
    }

    // A square button for one style, its letter drawn in that style.
    private static ToggleButton StyleButton(string letter, string tip)
    {
        TextBlock label = new TextBlock { Text = letter, Width = 14, TextAlignment = TextAlignment.Center };
        if (letter == "B")
        {
            label.FontWeight = FontWeight.Bold;
        }
        else if (letter == "I")
        {
            label.FontStyle = FontStyle.Italic;
        }
        else
        {
            label.TextDecorations = TextDecorations.Underline;
        }

        ToggleButton button = new ToggleButton { Content = label, Focusable = false, Margin = new Thickness(0, 0, 2, 0) };
        ToolTip.SetTip(button, tip);
        return button;
    }

    // The top bar, then the text (or the "All dates" view) filling the rest.
    private Control BuildLayout()
    {
        StackPanel styles = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        styles.Children.Add(boldButton);
        styles.Children.Add(italicButton);
        styles.Children.Add(underlineButton);
        bulletButton.Margin = new Thickness(6, 0, 0, 0);
        styles.Children.Add(bulletButton);

        StackPanel views = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Spacing = 8 };
        views.Children.Add(thisDateButton);
        views.Children.Add(allDatesButton);

        DockPanel bar = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(closeButton, Dock.Right);
        bar.Children.Add(closeButton);
        dateName.MinWidth = 140;
        dateName.Margin = new Thickness(0, 0, 14, 0);
        dateName.TextTrimming = TextTrimming.CharacterEllipsis;
        dateName.MaxWidth = 320;
        foreach (Control part in new Control[] { dateName, styles, views })
        {
            DockPanel.SetDock(part, Dock.Left);
            bar.Children.Add(part);
        }

        views.Margin = new Thickness(18, 0, 0, 0);
        Border top = new Border
        {
            Child = bar,
            Padding = new Thickness(8, 4),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x80, 0x80, 0x80, 0x80)),
            BorderThickness = new Thickness(0, 0, 0, 1),
        };

        DockPanel whole = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        whole.Children.Add(top);
        Panel place = new Panel();
        place.Children.Add(box);
        place.Children.Add(chronicle);
        whole.Children.Add(place);
        return whole;
    }

    // "This date" or "All dates" was picked. Both buttons call it (one is
    // switched off, the other on), so it runs twice per switch: harmless,
    // the second time it finds everything already as it should be.
    private void ShowMode()
    {
        bool all = ShowsAllDates;
        if (all)
        {
            SaveTypedText();  // the "All dates" view shows what the map holds
        }

        box.IsVisible = !all;
        chronicle.IsVisible = all;
        boldButton.IsEnabled = !all;
        italicButton.IsEnabled = !all;
        underlineButton.IsEnabled = !all;
        bulletButton.IsEnabled = !all;
        Refresh();
    }

    // The B, I and U buttons show the style at the cursor (or of the whole selection).
    private void ShowStyleButtons()
    {
        TextStyle style = box.StyleAtCursor();
        boldButton.IsChecked = (style & TextStyle.Bold) != 0;
        italicButton.IsChecked = (style & TextStyle.Italic) != 0;
        underlineButton.IsChecked = (style & TextStyle.Underline) != 0;
    }

    // The date's name in the bar, and the "All dates" view when it is shown.
    private void Refresh()
    {
        if (editor == null)
        {
            dateName.Text = "";
            return;
        }

        dateName.Text = NameOf(editor.Timed.Timeline, shownKey) ?? "(a deleted date)";
        if (ShowsAllDates)
        {
            chronicle.Show(editor.Timed.Timeline, editor.Notes, HistoryNotes.KeyOf(editor.ShownDateId));
        }
    }
}
