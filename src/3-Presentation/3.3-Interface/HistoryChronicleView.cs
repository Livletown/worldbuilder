// HistoryChronicleView.cs (subset 3.3 Interface)
//
// WHAT: the "All dates" view of the history panel (0.46.0, the project
// owner's option C): the texts of every date one after the other, in the
// dates' order, as a chronicle to read:
//   Before the first date                       [Write]
//     The old kingdom...
//   ▶ Year 1066  (the date the map shows, marked) [Write]
//     The king died in the spring.
//     • Riots in the north
//   Year 1070                                    [Write]
//     (no text yet)
//   Texts of deleted dates
//     The plague... [Remove]
// A click on a date's name shows the map at that date (the view scrolls
// to it and marks it); "Write" also opens its text in "This date".
//
// WHY TEXTS OF DELETED DATES ARE LISTED: such a text is kept (subset 1.12
// README) and would otherwise be invisible; here it can be read, copied,
// and removed on purpose (one undo step). Nothing disappears silently.
//
// It only shows: every change goes through the panel's events.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Every date's text one after the other (see the file header).</summary>
public sealed class HistoryChronicleView : UserControl
{
    // The pale blue behind the date the map shows.
    private static readonly IBrush MarkedBackground = new SolidColorBrush(Color.FromArgb(0x40, 0x3D, 0x7B, 0xD0));

    private readonly StackPanel list = new StackPanel { Margin = new Thickness(10, 6), Spacing = 2 };

    /// <summary>Creates an empty view.</summary>
    public HistoryChronicleView()
    {
        Content = new ScrollViewer { Content = list };
    }

    /// <summary>Raised when a date's name is clicked: the date's ID, or null for "before the first date".</summary>
    public event EventHandler<string?>? DateClicked;

    /// <summary>Raised when "Write" beside a date is clicked: the date's ID, or null for "before the first date".</summary>
    public event EventHandler<string?>? WriteClicked;

    /// <summary>Raised when "Remove" beside a text of a deleted date is clicked: the text's key.</summary>
    public event EventHandler<string>? RemoveClicked;

    /// <summary>The headings shown, in order (for tests): the dates' names, then the deleted dates' keys.</summary>
    public IReadOnlyList<string> Headings { get; private set; } = new List<string>();

    /// <summary>Shows every date's text.</summary>
    /// <param name="timeline">The map's dates.</param>
    /// <param name="notes">The map's texts.</param>
    /// <param name="markedKey">The key of the date the map shows (marked and scrolled to).</param>
    public void Show(Timeline timeline, HistoryNotes notes, string markedKey)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        ArgumentNullException.ThrowIfNull(notes);
        list.Children.Clear();
        List<string> headings = new List<string>();
        Control? marked = null;
        List<string?> dateIds = new List<string?> { null };
        foreach (HistoryDate date in timeline.Dates)
        {
            dateIds.Add(date.Id);
        }

        foreach (string? dateId in dateIds)
        {
            string key = HistoryNotes.KeyOf(dateId);
            string name = HistoryPanel.NameOf(timeline, key) ?? key;
            headings.Add(name);
            Control entry = DateEntry(dateId, name, notes.Find(key), key == markedKey);
            list.Children.Add(entry);
            marked = key == markedKey ? entry : marked;
        }

        AddDeletedDates(timeline, notes, headings);
        Headings = headings;
        if (marked != null)
        {
            // After the layout, so the entry has its place on the screen.
            Control target = marked;
            Dispatcher.UIThread.Post(() => target.BringIntoView(), DispatcherPriority.Background);
        }
    }

    /// <summary>The pieces of a text as styled runs and line breaks, for a TextBlock's Inlines.</summary>
    /// <param name="rich">The text.</param>
    /// <returns>The pieces, in order.</returns>
    public static List<Inline> InlinesOf(RichText rich)
    {
        ArgumentNullException.ThrowIfNull(rich);
        List<Inline> pieces = new List<Inline>();
        TextStyle[] styles = rich.StylesPerCharacter();
        int start = 0;
        while (start < rich.Text.Length)
        {
            if (rich.Text[start] == '\n')
            {
                pieces.Add(new LineBreak());
                start++;
                continue;
            }

            // A piece runs while the style stays the same and the line goes on.
            int end = start + 1;
            while (end < rich.Text.Length && rich.Text[end] != '\n' && styles[end] == styles[start])
            {
                end++;
            }

            pieces.Add(StyledRun(rich.Text.Substring(start, end - start), styles[start]));
            start = end;
        }

        return pieces;
    }

    private static Run StyledRun(string text, TextStyle style)
    {
        Run run = new Run(text);
        if ((style & TextStyle.Bold) != 0)
        {
            run.FontWeight = FontWeight.Bold;
        }

        if ((style & TextStyle.Italic) != 0)
        {
            run.FontStyle = FontStyle.Italic;
        }

        if ((style & TextStyle.Underline) != 0)
        {
            run.TextDecorations = TextDecorations.Underline;
        }

        return run;
    }

    // One date: its name (a button), "Write", and its text below.
    private Control DateEntry(string? dateId, string name, RichText text, bool isMarked)
    {
        Button nameButton = new Button
        {
            Content = new TextBlock { Text = name, FontWeight = FontWeight.SemiBold, FontSize = 15 },
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(2, 1),
        };
        ToolTip.SetTip(nameButton, "Show the map at this date");
        nameButton.Click += (sender, e) => DateClicked?.Invoke(this, dateId);
        Button write = new Button { Content = "Write", Padding = new Thickness(6, 1), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(write, "Show the map at this date and write its text");
        write.Click += (sender, e) => WriteClicked?.Invoke(this, dateId);
        StackPanel heading = new StackPanel { Orientation = Orientation.Horizontal };
        heading.Children.Add(nameButton);
        heading.Children.Add(write);

        StackPanel entry = new StackPanel { Spacing = 2 };
        entry.Children.Add(heading);
        entry.Children.Add(TextOf(text));
        return new Border
        {
            Child = entry,
            Background = isMarked ? MarkedBackground : Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(4, 2, 4, 8),
        };
    }

    // The texts whose date no longer exists, with "Remove".
    private void AddDeletedDates(Timeline timeline, HistoryNotes notes, List<string> headings)
    {
        bool titleAdded = false;
        foreach (KeyValuePair<string, RichText> note in notes.All)
        {
            if (HistoryPanel.NameOf(timeline, note.Key) != null)
            {
                continue;
            }

            if (!titleAdded)
            {
                list.Children.Add(new TextBlock { Text = "Texts of deleted dates", FontWeight = FontWeight.SemiBold, Margin = new Thickness(2, 12, 0, 2) });
                titleAdded = true;
            }

            string key = note.Key;
            headings.Add(key);
            Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 1), HorizontalAlignment = HorizontalAlignment.Left };
            ToolTip.SetTip(remove, "Remove this text from the map (Ctrl+Z brings it back)");
            remove.Click += (sender, e) => RemoveClicked?.Invoke(this, key);
            StackPanel entry = new StackPanel { Spacing = 2, Margin = new Thickness(6, 0, 0, 8) };
            entry.Children.Add(TextOf(note.Value));
            entry.Children.Add(remove);
            list.Children.Add(entry);
        }
    }

    // A date's text, styled; or a faint "(no text yet)".
    private static Control TextOf(RichText text)
    {
        if (text.IsEmpty)
        {
            return new TextBlock { Text = "(no text yet)", Opacity = 0.55, Margin = new Thickness(6, 0, 0, 0) };
        }

        SelectableTextBlock block = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 0, 0, 0), FontSize = 14 };
        block.Inlines = new InlineCollection();
        block.Inlines.AddRange(InlinesOf(text));
        return block;
    }
}
