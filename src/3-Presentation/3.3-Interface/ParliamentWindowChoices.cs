// ParliamentWindowChoices.cs (subset 3.3 Interface)
//
// WHAT: another part of the ParliamentWindow class ("partial class"): the
// two lines of choices at the top of the window.
//   - "Function": the other functions of the same state with several
//     seats (a state may have a senate and a court); choosing one shows it.
//     This only changes what the window shows, not the map.
//   - "Colour by" (the parliament mode), "Layout", "Rows" and the seats'
//     shape: each choice is saved in the function (ParliamentLook, format
//     1.24) by one command, ChangeFunctionCommand, named "Change parliament
//     view", so Ctrl+Z (here or in the main window) undoes it.
// Ctrl+Z and Ctrl+Y work in this window as in the main window.
//
// WHY A FLAG WHILE FILLING: refilling a list after a change selects an
// item, which raises the same event as a click; "filling" tells the two
// apart, so a refresh never runs a command.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Parliaments;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The choice lines of the parliament view (see the file header).</summary>
public sealed partial class ParliamentWindow
{
    // The words of each layout and seat shape, in the order offered.
    private static readonly (string Key, string Words)[] Layouts =
    {
        (ParliamentLook.Hemicycle, "Half circle"),
        (ParliamentLook.Horseshoe, "Horseshoe"),
        (ParliamentLook.Circle, "Round table"),
        (ParliamentLook.RowsLayout, "Straight rows"),
    };

    private static readonly (string Key, string Words)[] Shapes =
    {
        (ParliamentLook.RoundSeats, "Round seats"),
        (ParliamentLook.SquareSeats, "Square seats"),
    };

    private readonly ComboBox functionBox = new ComboBox { MinWidth = 220 };
    private readonly ComboBox modeBox = new ComboBox { MinWidth = 170 };
    private readonly ComboBox layoutBox = new ComboBox { MinWidth = 140 };
    private readonly ComboBox rowsBox = new ComboBox { MinWidth = 110 };
    private readonly ComboBox shapeBox = new ComboBox { MinWidth = 130 };
    private bool filling;  // true while the lists are refilled: their selection events are not the user's

    /// <summary>Chooses an item of one of the lists, as a click does (tests use it). Example: <c>Choose("Layout", "rows")</c>.</summary>
    /// <param name="list">"Function", "Colour by", "Layout", "Rows" or "Seats".</param>
    /// <param name="key">The item's key: a function ID, a mode key, a layout or shape name, or a number of rows ("0" for automatic).</param>
    /// <returns>True when the item was found and chosen.</returns>
    /// <exception cref="ArgumentException">When there is no list of that name.</exception>
    public bool Choose(string list, string key)
    {
        ComboBox box = list switch
        {
            "Function" => functionBox,
            "Colour by" => modeBox,
            "Layout" => layoutBox,
            "Rows" => rowsBox,
            "Seats" => shapeBox,
            _ => throw new ArgumentException("No list named '" + list + "'.", nameof(list)),
        };
        foreach (object? item in box.Items)
        {
            if (item is ComboBoxItem entry && entry.Tag as string == key)
            {
                box.SelectedItem = entry;
                return true;
            }
        }

        return false;
    }

    // "Function [Council ▾]   8 of 10 seats filled, at 1100".
    private Control MakeFunctionLine()
    {
        functionBox.SelectionChanged += (sender, e) =>
        {
            if (!filling && functionBox.SelectedItem is ComboBoxItem item && item.Tag is string id && id != functionId)
            {
                ShowFunction(id);
            }
        };
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        line.Children.Add(new TextBlock { Text = "Function", VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(functionBox);
        summary.Margin = new Thickness(10, 0, 0, 0);
        line.Children.Add(summary);
        return line;
    }

    // "Colour by [Faith ▾]  Layout [Half circle ▾]  Rows [Automatic ▾]  [Round seats ▾]".
    private Control MakeLookLine()
    {
        foreach (ComboBox box in new[] { modeBox, layoutBox, rowsBox, shapeBox })
        {
            box.SelectionChanged += (sender, e) =>
            {
                if (!filling)
                {
                    SaveLook();
                }
            };
        }

        ToolTip.SetTip(modeBox, "What colours the seats: each member, their lineage, or one of their character attributes (like a map mode)");
        ToolTip.SetTip(rowsBox, "How many rows of seats (Automatic: as few as fit)");
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        AddLabelled(line, "Colour by", modeBox);
        AddLabelled(line, "Layout", layoutBox);
        AddLabelled(line, "Rows", rowsBox);
        AddLabelled(line, "Seats", shapeBox);
        return line;
    }

    private static void AddLabelled(WrapPanel line, string label, ComboBox box)
    {
        StackPanel pair = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 16, 4) };
        pair.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        pair.Children.Add(box);
        line.Children.Add(pair);
    }

    // Refills the four lists from the map as it is now (see "WHY A FLAG WHILE FILLING").
    private void FillChoices(CharacterBook book, StateFunction? function)
    {
        filling = true;
        try
        {
            List<(string, string)> functions = new List<(string, string)>();
            if (function != null)
            {
                foreach (StateFunction other in book.FunctionsOf(function.StateId))
                {
                    if (other.Seats > 1 || other.Id == function.Id)
                    {
                        functions.Add((other.Id, other.ShownName + "  (" + other.Seats + (other.Seats == 1 ? " seat)" : " seats)")));
                    }
                }
            }

            Fill(functionBox, functions, functionId);
            ParliamentLook look = function?.Parliament ?? ParliamentLook.Default;
            List<(string, string)> modes = new List<(string, string)>();
            foreach (string key in ParliamentModes.KeysOf(book, look.ColourBy))
            {
                modes.Add((key, ParliamentModes.NameOf(book, key)));
            }

            Fill(modeBox, modes, ParliamentModes.Resolve(book, look.ColourBy));
            Fill(layoutBox, WithUnknown(Layouts, look.Layout), look.Layout);
            Fill(shapeBox, WithUnknown(Shapes, look.SeatShape), look.SeatShape);
            List<(string, string)> rows = new List<(string, string)> { ("0", "Automatic") };
            for (int i = 1; i <= ParliamentLook.MostRows; i++)
            {
                rows.Add((i.ToString(System.Globalization.CultureInfo.InvariantCulture), i == 1 ? "1 row" : i + " rows"));
            }

            Fill(rowsBox, rows, look.Rows.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (ComboBox box in new[] { modeBox, layoutBox, rowsBox, shapeBox })
            {
                box.IsEnabled = function != null;
            }
        }
        finally
        {
            filling = false;
        }
    }

    // A layout or shape written by a newer app is listed as it is, so choosing nothing keeps it.
    private static List<(string, string)> WithUnknown((string Key, string Words)[] known, string current)
    {
        List<(string, string)> items = new List<(string, string)>();
        bool found = false;
        foreach ((string key, string words) in known)
        {
            items.Add((key, words));
            found = found || key == current;
        }

        if (!found)
        {
            items.Add((current, current + " (from a newer app)"));
        }

        return items;
    }

    // Fills a list, or only selects in it when its items are already these
    // (so an open drop-down is not closed by a change elsewhere in the map).
    private static void Fill(ComboBox box, List<(string Key, string Words)> items, string selected)
    {
        if (box.ItemsSource is List<ComboBoxItem> shown && SameItems(shown, items))
        {
            box.SelectedItem = shown.Find(entry => (string)entry.Tag! == selected);
            return;
        }

        List<ComboBoxItem> entries = new List<ComboBoxItem>();
        foreach ((string key, string words) in items)
        {
            entries.Add(new ComboBoxItem { Content = words, Tag = key });
        }

        box.ItemsSource = entries;
        box.SelectedItem = entries.Find(entry => (string)entry.Tag! == selected);
    }

    private static bool SameItems(List<ComboBoxItem> shown, List<(string Key, string Words)> items)
    {
        if (shown.Count != items.Count)
        {
            return false;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (shown[i].Tag as string != items[i].Key || shown[i].Content as string != items[i].Words)
            {
                return false;
            }
        }

        return true;
    }

    // Saves the four choices in the function, in one undo step.
    private void SaveLook()
    {
        StateFunction? function = session.Editor.Characters.FindFunction(functionId);
        if (function == null)
        {
            return;
        }

        // "Colour by" shows the mode really used (ParliamentModes.Resolve). When
        // it still shows that one, the SAVED key is kept as it is: "" (the app's
        // choice) stays "", and a mode of a newer app is never lost because
        // only the layout was changed (the owner's file rules, CLAUDE.md).
        string savedMode = function.Parliament.ColourBy;
        string? shownMode = TagOf(modeBox);
        bool modeChanged = shownMode != null && shownMode != ParliamentModes.Resolve(session.Editor.Characters, savedMode);
        ParliamentLook look = function.Parliament with
        {
            ColourBy = modeChanged ? shownMode! : savedMode,
            Layout = TagOf(layoutBox) ?? function.Parliament.Layout,
            Rows = int.Parse(TagOf(rowsBox) ?? "0", System.Globalization.CultureInfo.InvariantCulture),
            SeatShape = TagOf(shapeBox) ?? function.Parliament.SeatShape,
        };
        if (look == function.Parliament)
        {
            return;
        }

        CommandResult result = session.Editor.Execute(new ChangeFunctionCommand(function with { Parliament = look }, "Change parliament view"));
        status(result.WasDone ? "Parliament view changed (Ctrl+Z undoes it)." : "Change parliament view: " + result.RefusalReason);
        Refresh();  // at once; FollowChanges refreshes once more a moment later, which is harmless (ToolWindows.cs)
    }

    private static string? TagOf(ComboBox box)
    {
        return box.SelectedItem is ComboBoxItem item ? item.Tag as string : null;
    }

    // Ctrl+Z and Ctrl+Y (or Ctrl+Shift+Z), as in the main window.
    private void OnUndoKeys(object? sender, KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (!command || (e.Key != Key.Z && e.Key != Key.Y))
        {
            return;
        }

        e.Handled = true;
        bool redo = e.Key == Key.Y || (e.KeyModifiers & KeyModifiers.Shift) != 0;
        string? name = redo ? session.Editor.Redo() : session.Editor.Undo();
        status(name == null ? (redo ? "Nothing to redo." : "Nothing to undo.") : (redo ? "Redone: " : "Undone: ") + name);
        Refresh();  // at once, as in SaveLook
    }
}
