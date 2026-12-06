// CharacterBrowser.cs (subset 3.3 Interface)
//
// WHAT: the searchable list of characters (format 1.13), shared by the
// Characters window and the "choose a person" window; the Lineages window
// (format 1.14) uses it too, for lineages (a row is any named item): a search box, a
// count, and one row per character (CharacterListing.cs decides which
// rows and in which order). It tells its owner:
//   - SelectionChanged: another row is selected;
//   - Picked: a row was double-clicked, or Enter was pressed.
//
// WHY A VIRTUALISING LIST: a map may hold a few thousand characters (spec
// E2); Avalonia's ListBox builds only the rows on screen, as long as it
// has a limited height (so it is NOT put inside a ScrollViewer), as in
// GroupBrowser.cs.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The searchable list of characters (see the file header).</summary>
public sealed class CharacterBrowser : UserControl
{
    private readonly Func<List<CharacterRow>> rowsSource;
    private readonly string noun;
    private readonly TextBox searchBox = new TextBox { PlaceholderText = "Search a name, a year or a word of the notes...", MinWidth = 220 };
    private readonly ListBox list = new ListBox();
    private readonly TextBlock countText = new TextBlock { Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
    private List<CharacterRow> allRows = new List<CharacterRow>();
    private List<CharacterRow> shown = new List<CharacterRow>();
    private bool showing;          // true while Show swaps the list
    private string? reportedId;    // the selected character last told to the owner

    /// <summary>Creates the list.</summary>
    /// <param name="rowsSource">Returns every row (called by <see cref="Reload"/>).</param>
    /// <param name="noun">What a row is, for the count under the list: "character" unless given (for example "lineage").</param>
    public CharacterBrowser(Func<List<CharacterRow>> rowsSource, string noun = "character")
    {
        ArgumentNullException.ThrowIfNull(rowsSource);
        ArgumentNullException.ThrowIfNull(noun);
        this.rowsSource = rowsSource;
        this.noun = noun;
        list.ItemTemplate = new FuncDataTemplate<CharacterRow>((row, scope) =>
            new TextBlock { Text = row?.Shown ?? "", TextTrimming = TextTrimming.CharacterEllipsis });
        list.SelectionChanged += (sender, e) =>
        {
            if (!showing)
            {
                ReportSelection();
            }
        };
        list.DoubleTapped += (sender, e) => PickSelected();
        list.KeyDown += (sender, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                PickSelected();
            }
        };
        searchBox.TextChanged += (sender, e) => Show();
        searchBox.KeyDown += OnSearchKey;

        DockPanel layout = new DockPanel();
        DockPanel.SetDock(searchBox, Dock.Top);
        DockPanel.SetDock(countText, Dock.Bottom);
        layout.Children.Add(searchBox);
        layout.Children.Add(countText);
        layout.Children.Add(list);
        Content = layout;
    }

    /// <summary>Raised when a row was double-clicked or Enter was pressed.</summary>
    public event EventHandler<CharacterRow>? Picked;

    /// <summary>Raised when another row (or none) is selected.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>The selected row, or null.</summary>
    public CharacterRow? SelectedRow
    {
        get { return list.SelectedItem as CharacterRow; }
    }

    /// <summary>The rows shown now (after the search), in order.</summary>
    public IReadOnlyList<CharacterRow> ShownRows
    {
        get { return shown; }
    }

    /// <summary>The text in the search box.</summary>
    public string SearchText
    {
        get { return searchBox.Text ?? ""; }
        set { searchBox.Text = value; }
    }

    /// <summary>Puts the keyboard in the search box.</summary>
    public void FocusSearch()
    {
        searchBox.Focus();
    }

    /// <summary>Reads the rows again (after a change), keeping or choosing the selected character.</summary>
    /// <param name="selectId">The character to select afterwards, or null to keep the selected one.</param>
    public void Reload(string? selectId = null)
    {
        selectId ??= SelectedRow?.Id;
        allRows = rowsSource();
        Show();
        if (selectId != null)
        {
            CharacterRow? again = shown.Find(row => row.Id == selectId);
            if (again == null && SearchText.Length > 0 && allRows.Exists(row => row.Id == selectId))
            {
                // The person asked for is hidden by the search: clear it.
                searchBox.Text = "";
                again = shown.Find(row => row.Id == selectId);
            }

            if (again != null)
            {
                list.SelectedItem = again;
                list.ScrollIntoView(again);
            }
        }
    }

    // Shows the rows matching the search. Swapping the list clears and sets
    // the selection; the owner hears of it once, and only if another
    // character is now selected.
    private void Show()
    {
        string? selectedId = SelectedRow?.Id;
        showing = true;
        try
        {
            shown = CharacterListing.Matching(allRows, SearchText);
            list.ItemsSource = shown;
            list.SelectedItem = selectedId == null ? null : shown.Find(row => row.Id == selectedId);
        }
        finally
        {
            showing = false;
        }

        countText.Text = shown.Count == allRows.Count
            ? allRows.Count + " " + noun + "(s)"
            : shown.Count + " of " + allRows.Count + " " + noun + "(s)";
        ReportSelection();
    }

    private void ReportSelection()
    {
        string? id = SelectedRow?.Id;
        if (id != reportedId)
        {
            reportedId = id;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // Enter: picks the selected row, or the first one shown. Down: goes to the list.
    private void OnSearchKey(object? sender, KeyEventArgs e)
    {
        if (shown.Count == 0)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            list.SelectedItem ??= shown[0];
            PickSelected();
        }
        else if (e.Key == Key.Down)
        {
            e.Handled = true;
            list.SelectedItem ??= shown[0];
            list.Focus();
        }
    }

    private void PickSelected()
    {
        CharacterRow? row = SelectedRow;
        if (row != null)
        {
            Picked?.Invoke(this, row);
        }
    }
}
