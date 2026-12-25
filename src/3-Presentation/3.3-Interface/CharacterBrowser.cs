// CharacterBrowser.cs (subset 3.3 Interface)
//
// WHAT: the searchable list of characters (format 1.13), shared by the
// Characters window and the "choose a person" window; the Lineages window
// (format 1.14) uses it too, for lineages (a row is any named item): a search box, a
// count, and one row per character (CharacterListing.cs decides which
// rows and in which order). It tells its owner:
//   - SelectionChanged: other rows are selected;
//   - Picked: a row was double-clicked, or Enter was pressed.
//
// WITH A FILTER (the Characters window, and the choice of a function's
// holder): the filter panel (CharacterFilterPanel.cs) stands under the
// search box.
//
// WITH SEVERAL ROWS (the Characters window only), several can be selected: Ctrl+click (Cmd on a Mac) adds or takes out one,
// Shift+click a range, "Select all shown" everyone the search and the
// filter leave.
//
// The selection is in another part of this class, CharacterBrowserSelection.cs.
//
// WHY A VIRTUALISING LIST: a map may hold a few thousand characters (spec
// E2); Avalonia's ListBox builds only the rows on screen, as long as it
// has a limited height (so it is NOT put inside a ScrollViewer), as in
// GroupBrowser.cs.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The searchable list of characters (see the file header).</summary>
public sealed partial class CharacterBrowser : UserControl
{
    private readonly Func<List<CharacterRow>> rowsSource;
    private readonly string noun;
    private readonly TextBox searchBox = new TextBox { PlaceholderText = "Search a name, a year or a word of the notes...", MinWidth = 220 };
    private readonly ListBox list = new ListBox();
    private readonly TextBlock countText = new TextBlock { Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
    private List<CharacterRow> allRows = new List<CharacterRow>();
    private List<CharacterRow> shown = new List<CharacterRow>();
    private readonly CharacterFilterPanel? filter;
    private HashSet<string>? filteredIds;  // the rows the filter keeps, or null for all
    private double? filteredAliveAt;       // the date of that filter ("alive at"), or null for none
    private double? filteredValuesAt;      // the date at which its attribute values are read, or null for none
    private string? droppedId;             // the selected row last hidden by the search or the filter (CharacterBrowserSelection.cs)
    private bool showing;          // true while the list or its selection is being set
    private List<string> reportedIds = new List<string>();  // the selected rows last told to the owner

    /// <summary>Creates the list.</summary>
    /// <param name="rowsSource">Returns every row (called by <see cref="Reload"/>).</param>
    /// <param name="noun">What a row is, for the count under the list: "character" unless given (for example "lineage").</param>
    /// <param name="filter">A filter to show under the search box, or null for none.</param>
    /// <param name="several">True when several rows can be selected.</param>
    public CharacterBrowser(Func<List<CharacterRow>> rowsSource, string noun = "character", CharacterFilterPanel? filter = null, bool several = false)
    {
        ArgumentNullException.ThrowIfNull(rowsSource);
        ArgumentNullException.ThrowIfNull(noun);
        this.rowsSource = rowsSource;
        this.noun = noun;
        this.filter = filter;
        list.ItemTemplate = new FuncDataTemplate<CharacterRow>((row, scope) =>
            new TextBlock { Text = row?.Shown ?? "", TextTrimming = TextTrimming.CharacterEllipsis });
        list.SelectionChanged += (sender, e) =>
        {
            if (!showing)
            {
                droppedId = null;  // the user chose: nobody hidden comes back any more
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
        Content = MakeLayout(several);
    }

    // The search box, the filter (if any), the list, and the count under it.
    private DockPanel MakeLayout(bool several)
    {
        DockPanel layout = new DockPanel();
        DockPanel.SetDock(searchBox, Dock.Top);
        layout.Children.Add(searchBox);
        DockPanel bottom = new DockPanel();
        DockPanel.SetDock(bottom, Dock.Bottom);
        if (filter != null)
        {
            filter.Changed += (sender, e) =>
            {
                ReadRows();
                Show();
            };
            DockPanel.SetDock(filter, Dock.Top);
            layout.Children.Add(filter);
        }

        if (several)
        {
            list.SelectionMode = SelectionMode.Multiple;
            Button selectAll = new Button { Content = "Select all shown", Margin = new Thickness(0, 4, 0, 0) };
            ToolTip.SetTip(selectAll, "Selects everyone the search and the filter leave. Ctrl+click adds or takes out one person, Shift+click selects a range.");
            selectAll.Click += (sender, e) =>
            {
                Show();  // a row kept listed by Reload although it no longer matches goes first
                list.Selection.SelectAll();
            };
            DockPanel.SetDock(selectAll, Dock.Right);
            bottom.Children.Add(selectAll);
        }

        bottom.Children.Add(countText);
        layout.Children.Add(bottom);
        layout.Children.Add(list);
        return layout;
    }

    /// <summary>Raised when a row was double-clicked or Enter was pressed.</summary>
    public event EventHandler<CharacterRow>? Picked;

    /// <summary>Raised when other rows (or none) are selected.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>The selected row (the highest one in the list when there are several), or null.</summary>
    public CharacterRow? SelectedRow
    {
        get { return list.Selection.SelectedItems.Count > 0 ? list.Selection.SelectedItems[0] as CharacterRow : null; }
    }

    /// <summary>The rows shown now (after the search and the filter), in order.</summary>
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

    /// <summary>
    /// Reads the rows again after a change. The selected rows stay selected;
    /// a single one stays listed even when it no longer matches the search or
    /// the filter, unless a date used by the filter moved
    /// (CharacterBrowserSelection.cs says why).
    /// </summary>
    /// <param name="selectId">The row to select afterwards, or null to keep the selected ones.</param>
    /// <param name="selectedIsEdited">True while the selected row's details hold typing not saved yet: the row then stays listed whatever changed.</param>
    public void Reload(string? selectId = null, bool selectedIsEdited = false)
    {
        double? aliveBefore = filteredAliveAt;
        double? valuesBefore = filteredValuesAt;
        ReadRows();
        bool dateMoved = filteredAliveAt != aliveBefore || filteredValuesAt != valuesBefore;  // the filter follows the date shown, and another one is shown now
        IReadOnlyList<string> selected = SelectedIds;
        Show(selected.Count == 1 && (!dateMoved || selectedIsEdited) ? selected[0] : null);
        if (selectId != null)
        {
            SelectRows(new HashSet<string>(StringComparer.Ordinal) { selectId });
        }
    }

    // Reads the filter, and the rows: they say how people are at the filter's date.
    private void ReadRows()
    {
        filteredIds = filter?.KeptIds();
        filteredAliveAt = filter?.AliveAt;
        filteredValuesAt = filter?.ValuesAt;
        allRows = rowsSource();
    }

    // Shows the rows matching the search and the filter, plus the one
    // with the ID "alwaysListed". Swapping the list clears and sets the selection; the
    // owner hears of it once, and only if other rows are now selected.
    private void Show(string? alwaysListed = null)
    {
        HashSet<string> selected = new HashSet<string>(SelectedIds, StringComparer.Ordinal);
        string? anchorId = AnchorId;
        HashSet<string> matching = new HashSet<string>(StringComparer.Ordinal);
        foreach (CharacterRow row in CharacterListing.Matching(allRows, SearchText))
        {
            matching.Add(row.Id);
        }

        showing = true;
        try
        {
            shown = allRows.FindAll(row => row.Id == alwaysListed
                || (matching.Contains(row.Id) && (filteredIds == null || filteredIds.Contains(row.Id))));
            list.Selection.Clear();  // else Avalonia searches the new list for each row selected: slow for thousands
            list.ItemsSource = shown;
            SelectInList(WithDroppedRow(selected), anchorId);
        }
        finally
        {
            showing = false;
        }

        ReportSelection();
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
