// PasteNamesWindow.cs (subset 3.3 Interface)
//
// WHAT: the small window of "Paste a list..." in the Name lists window. The
// user pastes a list of names: a CSV text (from a spreadsheet, a CSV file
// or a web page), separated by commas, semicolons, tabs or line breaks.
// They choose:
//   - what the names are: first names (men, women or both), family names
//     (the lineage names of the list), state names, province names;
//   - when the text has several columns, which column to take (or all);
//   - whether the first line is a heading to skip (ticked by itself when
//     the first line has a word such as "name" or "nom", see
//     NameCsv.LooksLikeHeading; guessed again only when that line changes).
// A line below shows how many names were found and the first few, so a
// wrong column is seen before anything is added. "Add" closes the window
// and the Name lists window adds the names (NameListsWindow.AddNames); a
// name already in the list is not added twice.
//
// WHY "FIRST NAMES (BOTH)": a name list keeps male and female first names
// apart, because Generate picks a name by the person's sex; a pasted list
// of first names often mixes both, or holds names given to both.
//
// WHY BUILT IN CODE (no .axaml file): a box, two choices and a check box,
// like FoundLineageWindow.cs. The reading of the text is in subset 1.10
// (NameCsv), where it is tested without a screen.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Asks for a pasted list of names and what they are (see the file header).</summary>
public sealed class PasteNamesWindow : Window
{
    // What the names can be, with the parts of the list they go into.
    private static readonly (string Words, NameKind[] Kinds)[] Targets =
    {
        ("First names (men)", new[] { NameKind.MaleFirstName }),
        ("First names (women)", new[] { NameKind.FemaleFirstName }),
        ("First names (both men and women)", new[] { NameKind.MaleFirstName, NameKind.FemaleFirstName }),
        ("Family names (lineage names)", new[] { NameKind.LineageName }),
        ("State names", new[] { NameKind.StateName }),
        ("Province and city names", new[] { NameKind.ProvinceName }),
    };

    private readonly TextBox pasteBox = new TextBox
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.NoWrap,
        Height = 240,
        PlaceholderText = "Paste names here (Ctrl+V), for example:\nAldric, Edwin, Bran\nor one name per line, or cells copied from a spreadsheet.",
    };

    private readonly ComboBox targetBox = new ComboBox { MinWidth = 260 };
    private readonly ComboBox columnBox = new ComboBox { MinWidth = 260 };
    private readonly StackPanel columnRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly CheckBox headingBox = new CheckBox { Content = "Skip the first line" };
    private readonly TextBlock previewText = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.8 };

    private List<List<string>> rows = new List<List<string>>();
    private bool filling;  // true while the column choices are refilled: changes are not the user's
    private bool accepted;
    private int shownColumns;  // the number of columns of the text read last
    private string shownFirstRow = "";  // the first row of the text read last
    private readonly Button addButton = new Button { Content = "Add", IsDefault = true };

    /// <summary>Makes the window (shown by <see cref="AskAsync"/>; public for the tests).</summary>
    /// <param name="listName">The name list the names go into, shown in the title.</param>
    public PasteNamesWindow(string listName)
    {
        Title = "Paste names into '" + listName + "'";
        Width = 560;
        Height = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        targetBox.ItemsSource = TargetWords;
        targetBox.SelectedIndex = 0;
        targetBox.SelectionChanged += (sender, e) => ShowPreview();
        columnBox.SelectionChanged += (sender, e) =>
        {
            if (!filling)
            {
                ShowPreview();
            }
        };
        headingBox.IsCheckedChanged += (sender, e) =>
        {
            if (!filling)
            {
                ShowPreview();
            }
        };
        pasteBox.PropertyChanged += (sender, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                ReadText();
            }
        };
        Content = MakeLayout();
        Opened += (sender, e) => pasteBox.Focus();
        ReadText();
    }

    /// <summary>The words of the "These names are" choices, in order (index 0 = men's first names).</summary>
    public static IReadOnlyList<string> TargetWords
    {
        get
        {
            List<string> words = new List<string>();
            foreach ((string text, NameKind[] parts) in Targets)
            {
                words.Add(text);
            }

            return words;
        }
    }

    /// <summary>The pasted text (setting it reads it again, as pasting does).</summary>
    public string PastedText
    {
        get { return pasteBox.Text ?? ""; }
        set { pasteBox.Text = value; }
    }

    /// <summary>Which "These names are" choice is picked: an index in <see cref="TargetWords"/>.</summary>
    public int TargetIndex
    {
        get { return Math.Max(0, targetBox.SelectedIndex); }
        set { targetBox.SelectedIndex = value; }
    }

    /// <summary>The column taken, from 0, or <see cref="NameCsv.AllColumns"/>.</summary>
    public int Column
    {
        // Item 0 of the column box is "All columns", item 1 is column 0, and so on.
        get { return columnBox.SelectedIndex <= 0 ? NameCsv.AllColumns : columnBox.SelectedIndex - 1; }
        set { columnBox.SelectedIndex = value == NameCsv.AllColumns ? 0 : value + 1; }
    }

    /// <summary>True when the first line is skipped as a heading.</summary>
    public bool SkipFirstRow
    {
        get { return headingBox.IsChecked == true; }
        set { headingBox.IsChecked = value; }
    }

    /// <summary>The line that shows what will be added, for example "3 names: Aldric, Edwin, Bran".</summary>
    public string Preview
    {
        get { return previewText.Text ?? ""; }
    }

    /// <summary>The parts of the list the names go into (two for "First names (both)").</summary>
    public IReadOnlyList<NameKind> ChosenKinds
    {
        get { return Targets[TargetIndex].Kinds; }
    }

    /// <summary>The names found with the choices made now.</summary>
    /// <returns>The names, each once, in the order of the text.</returns>
    public List<string> ChosenNames()
    {
        return NameCsv.Names(rows, Column, SkipFirstRow);
    }

    /// <summary>Opens the window and waits for an answer.</summary>
    /// <param name="owner">The Name lists window.</param>
    /// <param name="listName">The list the names go into.</param>
    /// <returns>The parts and the names to add, or null when cancelled or when no name was found.</returns>
    public static async Task<(IReadOnlyList<NameKind> Kinds, List<string> Names)?> AskAsync(Window owner, string listName)
    {
        ArgumentNullException.ThrowIfNull(owner);
        PasteNamesWindow window = new PasteNamesWindow(listName);
        await ToolWindows.AskAsync(window, owner);
        if (!window.accepted)
        {
            return null;
        }

        List<string> names = window.ChosenNames();
        return names.Count == 0 ? null : (window.ChosenKinds, names);
    }

    private Control MakeLayout()
    {
        StackPanel form = new StackPanel { Spacing = 8 };
        form.Children.Add(InfoButton.Line("Names:", "Separated by commas, semicolons, tabs or line breaks."));
        form.Children.Add(pasteBox);
        StackPanel targetRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        targetRow.Children.Add(new TextBlock { Text = "These names are:", Width = 120, VerticalAlignment = VerticalAlignment.Center });
        targetRow.Children.Add(targetBox);
        form.Children.Add(targetRow);
        columnRow.Children.Add(new TextBlock { Text = "Take the column:", Width = 120, VerticalAlignment = VerticalAlignment.Center });
        columnRow.Children.Add(columnBox);
        form.Children.Add(columnRow);
        form.Children.Add(InfoButton.Beside(headingBox, "For a first line that is a heading, not names."));
        form.Children.Add(previewText);

        addButton.Click += (sender, e) =>
        {
            accepted = true;
            Close();
        };
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close();
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(addButton);
        buttons.Children.Add(cancel);
        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        content.Children.Add(buttons);
        content.Children.Add(new ScrollViewer { Content = form });
        return content;
    }

    // Reads the pasted text again: its rows, the column choices (shown only
    // when there are several columns) and the heading guess.
    private void ReadText()
    {
        rows = NameCsv.ReadRows(pasteBox.Text);
        filling = true;
        int columns = NameCsv.ColumnCount(rows);
        List<string> choices = new List<string> { "All columns" };
        for (int c = 0; c < columns; c++)
        {
            // The first row's field helps to recognise the column: "Column 2 (Family name)".
            string first = rows.Count > 0 && c < rows[0].Count ? rows[0][c] : "";
            choices.Add("Column " + (c + 1) + (first.Length > 0 ? " (" + first + ")" : ""));
        }

        // The column chosen is kept while the text keeps the same columns
        // (the user corrects a name); a text of another shape starts again
        // from "All columns".
        int keptColumn = columns == shownColumns ? Column : NameCsv.AllColumns;
        shownColumns = columns;
        columnBox.ItemsSource = choices;
        Column = keptColumn;
        columnRow.IsVisible = columns > 1;
        // The heading is guessed again only when the first row changes, so a
        // box the user unticked stays unticked while they correct a name.
        string firstRow = rows.Count > 0 ? string.Join("\t", rows[0]) : "";
        if (firstRow != shownFirstRow)
        {
            headingBox.IsChecked = NameCsv.LooksLikeHeading(rows);
            shownFirstRow = firstRow;
        }

        filling = false;
        ShowPreview();
    }

    // "12 names: Aldric, Edwin, Bran, Cedric, Dunstan, ..."
    private void ShowPreview()
    {
        List<string> names = ChosenNames();
        addButton.IsEnabled = names.Count > 0;  // nothing to add: "Add" would do nothing
        if (names.Count == 0)
        {
            previewText.Text = PastedText.Trim().Length == 0 ? "No names pasted yet." : "No names found with these choices.";
            return;
        }

        const int shown = 8;
        List<string> first = names.GetRange(0, Math.Min(shown, names.Count));
        string more = names.Count > shown ? ", ..." : "";
        string count = names.Count == 1 ? "1 name: " : names.Count + " names: ";
        previewText.Text = count + string.Join(", ", first) + more + " (a name already in the list is not added again).";
    }
}
