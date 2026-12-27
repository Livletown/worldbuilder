// DynastyFilterButton.cs (subset 3.3 Interface)
//
// WHAT: the choice of dynasties in the filter of the lists of people
// (ObjectFilterPanel.cs). A button says what is chosen ("Everyone",
// "Capet", "3 dynasties"); a click opens a box with:
//   [Find a dynasty...]
//   [ ] No dynasty
//   [x] Capet (12 members)          one line per dynasty: any number of ticks
//   [Untick all]
// Nothing ticked: everyone. Several ticked: the people of any of them.
//
// WHY NOT A DROP-DOWN LIST, as before 0.71.0: it holds one choice only (the
// project owner's request was several), and it cannot be searched, though the
// family generator can make hundreds of dynasties. Only the lines in sight
// are made (VirtualizingStackPanel), so that many dynasties stay quick.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses any number of dynasties (see the file header).</summary>
public sealed class DynastyFilterButton : UserControl
{
    private readonly TextBlock summary = new TextBlock { MaxWidth = 220, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
    private readonly TextBox search = new TextBox { PlaceholderText = "Find a dynasty..." };
    private readonly CheckBox noDynasty = new CheckBox { Content = "No dynasty" };
    private readonly ItemsControl list = new ItemsControl();
    private readonly TextBlock noMatch = new TextBlock { Text = "No dynasty has this name.", IsVisible = false };
    private readonly Button untickAll = new Button { Content = "Untick all" };
    private readonly HashSet<string> ticked = new HashSet<string>(StringComparer.Ordinal);  // the IDs of the lineages chosen
    private List<ObjectRow> dynasties = new List<ObjectRow>();  // every lineage of the map, by name
    private bool filling;  // true while the controls are set by code, not by the user

    /// <summary>Creates the button, with nothing ticked.</summary>
    public DynastyFilterButton()
    {
        search.TextChanged += (sender, e) => ShowLines();
        noDynasty.IsCheckedChanged += (sender, e) => Tell();
        untickAll.Click += (sender, e) =>
        {
            Clear();
            Changed?.Invoke(this, EventArgs.Empty);
        };
        list.ItemTemplate = new FuncDataTemplate<ObjectRow>((row, scope) => row == null ? null : MakeLine(row));  // null: Avalonia empties a line it takes away
        list.ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel());

        StackPanel box = new StackPanel { Spacing = 6, Width = 280 };
        box.Children.Add(search);
        box.Children.Add(noDynasty);
        box.Children.Add(new ScrollViewer { Content = list, MaxHeight = 300 });
        box.Children.Add(noMatch);
        box.Children.Add(untickAll);
        Flyout flyout = new Flyout { Content = box, Placement = PlacementMode.BottomEdgeAlignedLeft };
        flyout.Closed += (sender, e) => search.Text = "";  // opened again, it shows every dynasty, the ticked ones too
        DropDownButton button = new DropDownButton { Content = summary, Flyout = flyout };
        ToolTip.SetTip(button, "Keeps the people of the dynasties you tick. Nothing ticked: everyone.");
        Content = button;
        ShowSummary();
    }

    /// <summary>Raised when the user changed the choice.</summary>
    public event EventHandler? Changed;

    /// <summary>The IDs of the dynasties ticked, in the order of the list.</summary>
    public IReadOnlyList<string> LineageIds
    {
        get
        {
            List<string> ids = new List<string>();
            foreach (ObjectRow row in dynasties)
            {
                if (ticked.Contains(row.Id))
                {
                    ids.Add(row.Id);
                }
            }

            return ids;
        }
    }

    /// <summary>True when "No dynasty" is ticked.</summary>
    public bool NoDynasty
    {
        get { return noDynasty.IsChecked == true; }
    }

    /// <summary>True when something is ticked.</summary>
    public bool IsUsed
    {
        get { return NoDynasty || ticked.Count > 0; }
    }

    /// <summary>Brings the lines up to date with the map; a dynasty that was removed is no longer ticked.</summary>
    /// <param name="book">The characters and their lineages.</param>
    public void Follow(CharacterBook book)
    {
        List<ObjectRow> now = LineageListing.RowsOf(book);
        if (SameLines(now, dynasties))
        {
            return;  // the lines are not made again under the mouse at each tick
        }

        dynasties = now;
        ticked.RemoveWhere(id => !now.Exists(row => row.Id == id));
        ShowLines();
        ShowSummary();
    }

    /// <summary>Unticks everything, without raising <see cref="Changed"/>.</summary>
    public void Clear()
    {
        ticked.Clear();
        filling = true;
        noDynasty.IsChecked = false;
        search.Text = "";
        filling = false;
        ShowLines();
        ShowSummary();
    }

    // One line: "Capet (12 members)" with its tick.
    private CheckBox MakeLine(ObjectRow row)
    {
        CheckBox line = new CheckBox { Content = new TextBlock { Text = NameOf(row), TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis }, IsChecked = ticked.Contains(row.Id) };
        line.IsCheckedChanged += (sender, e) =>
        {
            if (line.IsChecked == true)
            {
                ticked.Add(row.Id);
            }
            else
            {
                ticked.Remove(row.Id);
            }

            Tell();
        };
        return line;
    }

    private static string NameOf(ObjectRow row)
    {
        return row.Name + " (" + row.Note + ")";
    }

    private static bool SameLines(List<ObjectRow> a, List<ObjectRow> b)
    {
        bool same = a.Count == b.Count;
        for (int i = 0; same && i < a.Count; i++)
        {
            same = a[i].Id == b[i].Id && NameOf(a[i]) == NameOf(b[i]);
        }

        return same;
    }

    // The dynasties whose name holds the searched text. The ticks of the others are kept.
    private void ShowLines()
    {
        string wanted = (search.Text ?? "").Trim();
        List<ObjectRow> found = dynasties.FindAll(row => row.Name.Contains(wanted, StringComparison.CurrentCultureIgnoreCase));
        list.ItemsSource = found;
        noMatch.IsVisible = found.Count == 0 && wanted.Length > 0;
    }

    private void Tell()
    {
        if (!filling)
        {
            ShowSummary();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // What the button says: one name in full, else how many.
    private void ShowSummary()
    {
        string words = NoDynasty ? "No dynasty" : "Everyone";
        if (ticked.Count > 0)
        {
            string chosen = ticked.Count == 1 ? dynasties.Find(row => ticked.Contains(row.Id))!.Name : ticked.Count + " dynasties";
            words = NoDynasty ? chosen + " + no dynasty" : chosen;
        }

        summary.Text = words;
        untickAll.IsEnabled = IsUsed;
    }
}
