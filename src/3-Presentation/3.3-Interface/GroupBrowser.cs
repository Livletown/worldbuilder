// GroupBrowser.cs (subset 3.3 Interface)
//
// WHAT: the searchable list of groups shared by the two group windows
// (0.18.0): a search box, a "Sort by" list, and the groups, one row each:
// a star (click: favourite or not), the colour, the name, the larger group
// and (when known) how many provinces it holds. GroupListing.cs decides
// which rows match and in which order; this control only shows them.
//
// HOW TO USE IT: give it a function that returns the rows (called again by
// Reload, for example after a star changed). It tells its owner:
//   - Picked: a row was double-clicked, or Enter was pressed;
//   - SelectionChanged: another row is selected;
//   - StarClicked: a row's star was clicked (the owner changes the group,
//     then calls Reload).
//
// WHY A VIRTUALISING LIST: with thousands of groups, building one row of
// controls per group would take seconds; the list builds only the rows
// on screen (Avalonia's ListBox does that by itself, as long as the list
// has a limited height, which is why it is NOT inside a ScrollViewer).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The searchable, sortable list of groups (see the file header).</summary>
public sealed class GroupBrowser : UserControl
{
    // The order chosen last, kept while the app runs, so each window opens
    // the way the user left the previous one.
    private static GroupOrder lastOrder = GroupOrder.NameAToZ;

    private readonly Func<List<GroupRow>> rowsSource;
    private readonly Func<string, int>? countOf;
    private readonly TextBox searchBox = new TextBox { PlaceholderText = "Search a group or a larger group...", MinWidth = 220 };
    private readonly ComboBox orderBox = new ComboBox { ItemsSource = GroupListing.OrderNames, MinWidth = 150 };
    private readonly ListBox list = new ListBox();
    private readonly TextBlock countText = new TextBlock { Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
    private List<GroupRow> allRows = new List<GroupRow>();
    private List<GroupRow> shown = new List<GroupRow>();
    private bool showing;            // true while Show swaps the list (see Show)
    private string? reportedId;      // the selected group last told to the owner

    /// <summary>Creates the list.</summary>
    /// <param name="rowsSource">Returns every row of the level (called by <see cref="Reload"/>).</param>
    /// <param name="countOf">How many provinces a group holds, by group ID; null: not shown.</param>
    /// <param name="searchHint">The grey hint in the empty search box; null for the groups' one (format 1.12: the States window has its own).</param>
    public GroupBrowser(Func<List<GroupRow>> rowsSource, Func<string, int>? countOf, string? searchHint = null)
    {
        ArgumentNullException.ThrowIfNull(rowsSource);
        this.rowsSource = rowsSource;
        this.countOf = countOf;
        if (searchHint != null)
        {
            searchBox.PlaceholderText = searchHint;
        }

        orderBox.SelectedIndex = (int)lastOrder;
        orderBox.SelectionChanged += (sender, e) =>
        {
            if (orderBox.SelectedIndex >= 0)
            {
                lastOrder = (GroupOrder)orderBox.SelectedIndex;
                Show();
            }
        };
        searchBox.TextChanged += (sender, e) => Show();
        searchBox.KeyDown += OnSearchKey;
        // "false": no recycling. Each row's star button remembers its own row
        // (MakeRow), so a row's controls must never be reused for another row.
        list.ItemTemplate = new FuncDataTemplate<GroupRow>((row, scope) => MakeRow(row), false);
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

        StackPanel top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        top.Children.Add(searchBox);
        top.Children.Add(new TextBlock { Text = "Sort by", VerticalAlignment = VerticalAlignment.Center });
        top.Children.Add(orderBox);
        top.Children.Add(countText);

        DockPanel panel = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        panel.Children.Add(top);
        top.Margin = new Thickness(0, 0, 0, 6);
        panel.Children.Add(list);
        Content = panel;
        Reload();
    }

    /// <summary>Raised when a row is double-clicked, or Enter is pressed.</summary>
    public event EventHandler<GroupRow>? Picked;

    /// <summary>Raised when another row is selected.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Raised when a row's star is clicked.</summary>
    public event EventHandler<GroupRow>? StarClicked;

    /// <summary>The selected row, or null.</summary>
    public GroupRow? SelectedRow
    {
        get { return list.SelectedItem as GroupRow; }
    }

    /// <summary>The rows shown now, in order (after the search).</summary>
    public IReadOnlyList<GroupRow> ShownRows
    {
        get { return shown; }
    }

    /// <summary>The search text (setting it filters the list at once).</summary>
    public string SearchText
    {
        get
        {
            return searchBox.Text ?? "";
        }

        set
        {
            searchBox.Text = value;
            Show();  // at once: the box tells of its change a moment later
        }
    }

    /// <summary>Puts the keyboard in the search box (call once the window is shown).</summary>
    public void FocusSearch()
    {
        searchBox.Focus();
    }

    /// <summary>Reads the rows again (after a change), keeping the selected group selected.</summary>
    /// <param name="selectId">The group to select afterwards, or null to keep the selected one.</param>
    public void Reload(string? selectId = null)
    {
        selectId ??= SelectedRow?.Id;
        allRows = rowsSource();
        Show();
        if (selectId != null)
        {
            GroupRow? again = shown.Find(row => row.Id == selectId);
            if (again != null)
            {
                list.SelectedItem = again;  // reported by the list's SelectionChanged
                list.ScrollIntoView(again);
            }
        }
    }

    // Arranges and shows the rows for the search and order chosen. Swapping
    // the list clears and sets the selection, which the ListBox reports
    // each time; the owner hears of it once, and only if another group is
    // now selected (otherwise the group window would rebuild its editor
    // for nothing, even while one of its buttons is being clicked).
    private void Show()
    {
        string? selectedId = SelectedRow?.Id;
        showing = true;
        try
        {
            shown = GroupListing.Arrange(allRows, SearchText, CurrentOrder());
            list.ItemsSource = shown;
            GroupRow? again = selectedId == null ? null : shown.Find(row => row.Id == selectedId);
            list.SelectedItem = again;
        }
        finally
        {
            showing = false;
        }

        countText.Text = shown.Count == allRows.Count
            ? allRows.Count + " group(s)"
            : shown.Count + " of " + allRows.Count + " group(s)";
        ReportSelection();
    }

    // Tells the owner when another group (or none) is selected.
    private void ReportSelection()
    {
        string? id = SelectedRow?.Id;
        if (id != reportedId)
        {
            reportedId = id;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // The order chosen in the "Sort by" list (name A to Z when none is chosen).
    private GroupOrder CurrentOrder()
    {
        int index = orderBox.SelectedIndex;
        return index >= 0 ? (GroupOrder)index : GroupOrder.NameAToZ;
    }

    // Enter: picks the selected row, or the first one shown. Down: goes to the list.
    private void OnSearchKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && shown.Count > 0)
        {
            e.Handled = true;
            list.SelectedItem ??= shown[0];
            PickSelected();
        }
        else if (e.Key == Key.Down && shown.Count > 0)
        {
            e.Handled = true;
            list.SelectedItem ??= shown[0];
            list.Focus();
        }
    }

    private void PickSelected()
    {
        GroupRow? row = SelectedRow;
        if (row != null)
        {
            Picked?.Invoke(this, row);
        }
    }

    // One row: star, colour, name, larger group, number of provinces.
    private Control MakeRow(GroupRow? row)
    {
        if (row == null)
        {
            return new TextBlock();
        }

        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        Button star = new Button
        {
            Content = row.Favourite ? "★" : "☆",
            Padding = new Thickness(4, 0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = row.Favourite ? Brushes.Goldenrod : Brushes.Gray,
        };
        ToolTip.SetTip(star, row.Favourite ? "Favourite: click to take the star away" : "Click to make it a favourite (shown first)");
        star.Click += (sender, e) => StarClicked?.Invoke(this, row);
        line.Children.Add(star);

        Border swatch = new Border { Width = 14, Height = 14, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1) };
        if (MapColour.TryParse(row.ColourText, out MapColour colour))
        {
            swatch.Background = new SolidColorBrush(Color.FromRgb(colour.Red, colour.Green, colour.Blue));
        }

        line.Children.Add(swatch);
        line.Children.Add(new TextBlock { Text = row.ShownName, VerticalAlignment = VerticalAlignment.Center });
        if (row.LargerName.Length > 0)
        {
            line.Children.Add(new TextBlock { Text = "in " + row.LargerName, Opacity = 0.6, VerticalAlignment = VerticalAlignment.Center });
        }

        if (countOf != null)
        {
            line.Children.Add(new TextBlock { Text = countOf(row.Id) + " prov.", Opacity = 0.6, VerticalAlignment = VerticalAlignment.Center });
        }

        return line;
    }
}
