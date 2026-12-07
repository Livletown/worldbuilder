// FunctionsWindowHolders.cs (subset 3.3 Interface)
//
// WHAT: the part of the Functions window ("partial class") with the TABLE
// of the shown function's holders, made for long lists (100 kings):
//   - above it: "Find a holder" (part of a name) and "Years from ... to
//     ..." (only holders who hold it at some time between the two
//     numbers; an empty box is no limit), and how many lines are shown;
//   - the column titles "Holder", "From", "To" sort the table when
//     clicked; a second click reverses the order. "From" (time order) is
//     the order at first;
//   - one line per holder: the person (a click opens the family tree),
//     "from" and "to" boxes, then "⚄" (generate the end year,
//     FunctionsWindowDates.cs), "Save" and "✕" (remove);
//   - under it: "Add holder..." and "Generate all dates"
//     (FunctionsWindowDates.cs).
// The search, years and order stay while the window is refreshed after a
// change, and the table keeps its scroll position, so that dating king
// number 60 does not throw the user back to the top.
//
// WHY ONE LINE PER HOLDER IN A GRID: the columns line up like a table, and
// 100 lines fit in a scrolling area without making the window longer.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The holders table of the Functions window (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    // How the table is sorted: by the holder's name, by start (time order), by end.
    private enum HolderOrder
    {
        Name,
        Start,
        End,
    }

    // The column widths, shared by the titles and every line, so they line up.
    private const string Columns = "240,80,80,Auto,Auto,Auto";

    private string searchText = "";
    private string fromText = "";
    private string toText = "";
    private HolderOrder order = HolderOrder.Start;
    private bool reversed;
    private Vector tableScroll;

    // A new function shown: no search, time order, top of the table.
    private void ResetTableChoices()
    {
        searchText = "";
        fromText = "";
        toText = "";
        order = HolderOrder.Start;
        reversed = false;
        tableScroll = default;
    }

    // Fills the right side under the function's fields: filters, titles, lines, buttons.
    private void AddHoldersTable(StateFunction function)
    {
        CharacterBook book = session.Editor.Characters;
        List<Holding> all = HoldingDates.InOrder(book, function.Id);
        List<Holding> shown = Sorted(book, Filtered(book, all));

        StackPanel above = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 0, 4) };
        above.Children.Add(MakeFilters());
        above.Children.Add(new TextBlock
        {
            Text = shown.Count == all.Count ? all.Count + (all.Count == 1 ? " holder" : " holders") : "Showing " + shown.Count + " of " + all.Count + " holders",
            Opacity = 0.75,
        });
        above.Children.Add(MakeTitles());
        DockPanel.SetDock(above, Dock.Top);
        right.Children.Add(above);

        Control below = MakeTableButtons(function);  // FunctionsWindowDates.cs
        DockPanel.SetDock(below, Dock.Bottom);
        right.Children.Add(below);

        StackPanel lines = new StackPanel { Spacing = 2 };
        foreach (Holding holding in shown)
        {
            lines.Children.Add(MakeHolderLine(holding, book.Find(holding.CharacterId)));
        }

        // The scroll position is kept across refreshes (see the file header).
        Vector keep = tableScroll;
        ScrollViewer scroller = new ScrollViewer { Content = lines };
        scroller.ScrollChanged += (sender, e) => tableScroll = scroller.Offset;
        scroller.LayoutUpdated += RestoreScroll;
        void RestoreScroll(object? sender, EventArgs e)
        {
            scroller.LayoutUpdated -= RestoreScroll;
            scroller.Offset = keep;
        }

        right.Children.Add(scroller);
    }

    // "Find a holder" and "Years from ... to ...": each change redraws the table at once.
    private Control MakeFilters()
    {
        TextBox search = new TextBox { Text = searchText, PlaceholderText = "Find a holder (part of a name)", Width = 240 };
        TextBox from = new TextBox { Text = fromText, PlaceholderText = "first year", Width = 80 };
        TextBox to = new TextBox { Text = toText, PlaceholderText = "last year", Width = 80 };
        ToolTip.SetTip(from, "Only holders who hold it at some time between these two numbers (empty: no limit).");
        ToolTip.SetTip(to, "Only holders who hold it at some time between these two numbers (empty: no limit).");

        // Redraw when the user stops on a box (Enter or leaving it), not at each letter:
        // redrawing removes the box being typed in.
        void Apply()
        {
            if (searchText != (search.Text ?? "") || fromText != (from.Text ?? "") || toText != (to.Text ?? ""))
            {
                searchText = search.Text ?? "";
                fromText = from.Text ?? "";
                toText = to.Text ?? "";
                tableScroll = default;
                ShowFunction();
            }
        }

        foreach (TextBox box in new[] { search, from, to })
        {
            box.KeyDown += (sender, e) =>
            {
                if (e.Key == Avalonia.Input.Key.Enter)
                {
                    e.Handled = true;
                    Apply();
                }
            };
            box.LostFocus += (sender, e) => Apply();
        }

        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(search);
        row.Children.Add(new TextBlock { Text = "Years", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) });
        row.Children.Add(from);
        row.Children.Add(new TextBlock { Text = "to", VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(to);
        return row;
    }

    // The column titles; a click sorts by that column, a second click reverses.
    private Control MakeTitles()
    {
        Grid titles = new Grid { ColumnDefinitions = new ColumnDefinitions(Columns) };
        AddTitle(titles, 0, "Holder", HolderOrder.Name);
        AddTitle(titles, 1, "From", HolderOrder.Start);
        AddTitle(titles, 2, "To", HolderOrder.End);
        return titles;
    }

    private void AddTitle(Grid titles, int column, string text, HolderOrder sortBy)
    {
        string arrow = order != sortBy ? "" : reversed ? " ▼" : " ▲";
        Button title = new Button
        {
            Content = text + arrow,
            FontWeight = FontWeight.SemiBold,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(2, 0),
        };
        ToolTip.SetTip(title, "Sort by this column (click again to reverse)");
        title.Click += (sender, e) =>
        {
            reversed = order == sortBy && !reversed;
            order = sortBy;
            ShowFunction();
        };
        Grid.SetColumn(title, column);
        titles.Children.Add(title);
    }

    // One holder: name (opens the family tree), from, to, generate, Save, remove.
    private Control MakeHolderLine(Holding holding, Character? holder)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions(Columns) };
        Button person = new Button
        {
            Content = new TextBlock
            {
                Text = holder == null ? "(a person no longer in the map)" : holder.ShownName + "  " + holder.YearsText,
                TextTrimming = TextTrimming.CharacterEllipsis,
            },
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(2, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = holder != null,
        };
        ToolTip.SetTip(person, "Open the family tree on this person");
        person.Click += async (sender, e) => await FamilyTreeWindow.ShowAsync(this, session, holding.CharacterId);

        TextBox start = NumberBox(holding.Start, "from");
        TextBox end = NumberBox(holding.End, "to");
        Button generate = new Button { Content = "⚄", Padding = new Thickness(6, 0) };
        ToolTip.SetTip(generate, "Generate the end year: a random year between the start (the previous holder's last year) and this person's death, or the death itself when \"until death\" is ticked below.");
        generate.Click += (sender, e) => GenerateOne(holding, start.Text ?? "");  // FunctionsWindowDates.cs
        Button save = new Button { Content = "Save", Padding = new Thickness(6, 0) };
        save.Click += (sender, e) =>
        {
            if (!CharacterDate.TryReadNumber(start.Text ?? "", out double? from) || !CharacterDate.TryReadNumber(end.Text ?? "", out double? to))
            {
                ShowProblem("Type numbers on the history's scale, for example 1032, or leave a box empty.");
                return;
            }

            Run(new ChangeHoldingCommand(holding with { Start = from, End = to }));
        };
        Button remove = new Button { Content = "✕", Padding = new Thickness(6, 0) };
        ToolTip.SetTip(remove, "Remove this holder (Ctrl+Z brings them back)");
        remove.Click += (sender, e) => Run(new RemoveHoldingCommand(holding.Id));

        Control[] cells = { person, start, end, generate, save, remove };
        for (int column = 0; column < cells.Length; column++)
        {
            cells[column].Margin = new Thickness(0, 0, 4, 0);
            Grid.SetColumn(cells[column], column);
            line.Children.Add(cells[column]);
        }

        return line;
    }

    private static TextBox NumberBox(double? number, string placeholder)
    {
        TextBox box = new TextBox
        {
            Text = number == null ? "" : CharacterDate.NumberText(number.Value),
            PlaceholderText = placeholder,
        };
        ToolTip.SetTip(box, "A number on the history dates' scale; empty when not known. The end is excluded: a holding to 1050 ends as the next one starts at 1050.");
        return box;
    }

    // The holders that match the name search and the years (an unreadable year is no limit).
    private List<Holding> Filtered(CharacterBook book, List<Holding> all)
    {
        string search = searchText.Trim();
        double lowest = CharacterDate.TryReadNumber(fromText, out double? from) && from != null ? from.Value : double.NegativeInfinity;
        double highest = CharacterDate.TryReadNumber(toText, out double? to) && to != null ? to.Value : double.PositiveInfinity;
        List<Holding> kept = new List<Holding>();
        foreach (Holding holding in all)
        {
            Character? holder = book.Find(holding.CharacterId);
            string name = holder?.ShownName ?? "";
            bool nameMatches = search.Length == 0 || name.Contains(search, StringComparison.CurrentCultureIgnoreCase);

            // Held from Start (included) to End (excluded), and never after the holder's death
            // (Holding.cs): it meets [lowest, highest] when it starts no later than highest and
            // ends after lowest. A missing number is no limit.
            double start = holding.Start ?? double.NegativeInfinity;
            double end = Math.Min(holding.End ?? double.PositiveInfinity, holder?.Death.Number ?? double.PositiveInfinity);
            bool yearsMatch = start <= highest && end > lowest;
            if (nameMatches && yearsMatch)
            {
                kept.Add(holding);
            }
        }

        return kept;
    }

    // The lines in the chosen order; ties keep time order (the list comes in time order).
    private List<Holding> Sorted(CharacterBook book, List<Holding> holdings)
    {
        List<Holding> timeOrder = new List<Holding>(holdings);
        List<Holding> sorted = new List<Holding>(holdings);
        sorted.Sort((a, b) =>
        {
            int compared = order switch
            {
                HolderOrder.Name => string.Compare(book.Find(a.CharacterId)?.ShownName ?? "", book.Find(b.CharacterId)?.ShownName ?? "",
                    StringComparison.CurrentCultureIgnoreCase),
                HolderOrder.End => (a.End ?? double.PositiveInfinity).CompareTo(b.End ?? double.PositiveInfinity),
                _ => 0,  // Start: the list already comes in time order
            };
            return compared != 0 ? compared : timeOrder.IndexOf(a).CompareTo(timeOrder.IndexOf(b));
        });
        if (reversed)
        {
            sorted.Reverse();
        }

        return sorted;
    }
}
