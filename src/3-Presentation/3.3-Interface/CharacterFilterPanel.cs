// CharacterFilterPanel.cs (subset 3.3 Interface)
//
// WHAT: the filter of the Characters window (and of the window that chooses
// a function's holder, CharacterChooserWindow.cs), under the search box:
//   Family [Everyone v]  [x] With spouses  [+ Attribute]  [Clear]
//   Alive [at any time v]                      any date (CharacterAliveChooser.cs)
//   [Religion v] [Catholic v] [×]              one line per condition
//   [x] Only values at the date shown          while there is a condition;
//       with "Alive at 1066" chosen: "Only values at 1066", so that
//       "alive and Catholic in 1066" can be asked
// "Family" offers everyone, the people without a lineage, and each lineage.
// A person must meet every condition. The rules are in CharacterFilter
// (subset 1.9); this panel only builds the filter from its controls.
//
// THE LISTS FOLLOW THE MAP: KeptIds is called after every change
// (CharacterBrowser.Reload); it first puts the current lineages and
// attributes in the lists, and drops what no longer exists (a removed
// lineage, a condition on a removed attribute).
//
// HIDDEN ATTRIBUTES are left out unless View > Show hidden is ticked, as in
// the window's "Set a value" row (CharactersWindowAttributes.cs); a condition
// on an attribute that becomes hidden goes too.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The filter by family, date and attributes (see the file header).</summary>
public sealed class CharacterFilterPanel : UserControl
{
    // The first two lines of the "Family" list; the lineages follow.
    private const int EveryoneIndex = 0;
    private const int NoLineageIndex = 1;

    private readonly EditingSession session;
    private readonly ComboBox familyBox = new ComboBox { MinWidth = 150, MaxWidth = 220, IsTextSearchEnabled = true };
    private readonly CheckBox withSpouses = new CheckBox { Content = "With spouses", IsChecked = true, IsEnabled = false };
    private readonly Button addCondition = new Button { Content = "+ Attribute" };
    private readonly Button clear = new Button { Content = "Clear", IsEnabled = false };
    private readonly CheckBox atShownDate = new CheckBox { Content = "Only values at the date shown", IsVisible = false };
    private readonly CharacterAliveChooser alive;
    private readonly StackPanel conditionLines = new StackPanel { Spacing = 4 };
    private readonly List<CharacterFilterLine> lines = new List<CharacterFilterLine>();
    private List<string> lineageIds = new List<string>();  // in the order of the "Family" list
    private List<string> familyNames = new List<string>();
    private bool filling;  // true while the controls are set by code, not by the user

    /// <summary>Creates the panel; it keeps everyone at first.</summary>
    /// <param name="session">The open map's editing session.</param>
    public CharacterFilterPanel(EditingSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        this.session = session;
        alive = new CharacterAliveChooser(session.Editor);
        alive.Changed += (sender, e) => Tell();
        ToolTip.SetTip(withSpouses, "Also keeps the husbands and wives of the family who have no parents, other marriages or other children on the map.");
        ToolTip.SetTip(atShownDate, "Ticked: the value a person has at the date of the \"Alive\" line, or else at the date shown in the main window. Not ticked: any value they have at some time.");
        familyBox.SelectionChanged += (sender, e) => Tell();
        withSpouses.IsCheckedChanged += (sender, e) => Tell();
        atShownDate.IsCheckedChanged += (sender, e) => Tell();
        addCondition.Click += (sender, e) => AddCondition();
        clear.Click += (sender, e) =>
        {
            Clear();
            Tell();
        };

        WrapPanel firstLine = new WrapPanel { Orientation = Orientation.Horizontal };
        firstLine.Children.Add(new TextBlock { Text = "Family", VerticalAlignment = VerticalAlignment.Center });
        firstLine.Children.Add(familyBox);
        firstLine.Children.Add(withSpouses);
        firstLine.Children.Add(addCondition);
        firstLine.Children.Add(clear);
        foreach (Control control in firstLine.Children)
        {
            control.Margin = new Thickness(0, 0, 8, 4);
        }

        StackPanel layout = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        layout.Children.Add(firstLine);
        layout.Children.Add(alive);
        layout.Children.Add(conditionLines);
        layout.Children.Add(atShownDate);
        Content = layout;
        FillLists();
    }

    /// <summary>Raised when the user changed the filter.</summary>
    public event EventHandler? Changed;

    /// <summary>The number at which the listed people must be alive, or null when the filter does not ask for it.</summary>
    public double? AliveAt
    {
        get { return alive.Number; }
    }

    /// <summary>The number at which attribute values are read, or null when no condition asks for a date.</summary>
    public double? ValuesAt
    {
        get { return lines.Count > 0 ? Filter.At : null; }
    }

    /// <summary>Starts with only the people alive at a number (the user can change it). Call it before the list is first shown.</summary>
    /// <param name="number">The number, for example 1066.</param>
    public void StartWithAliveAt(double number)
    {
        alive.AskFor(number);
        ShowWhatApplies();
    }

    /// <summary>The filter as the controls say.</summary>
    public CharacterFilter Filter
    {
        get
        {
            int family = familyBox.SelectedIndex;
            double? shown = CharactersWindow.ShownNumber(session.Editor);
            return new CharacterFilter
            {
                NoLineage = family == NoLineageIndex,
                LineageId = family > NoLineageIndex ? lineageIds[family - NoLineageIndex - 1] : null,
                WithSpouses = withSpouses.IsChecked == true,
                AliveAt = alive.Number,
                Conditions = lines.ConvertAll(line => line.Condition),
                At = atShownDate.IsChecked == true ? alive.Number ?? shown : null,
            };
        }
    }

    /// <summary>The people the filter keeps on the map as it is now, after bringing the lists up to date.</summary>
    /// <returns>Their IDs, or null when everyone is kept.</returns>
    public HashSet<string>? KeptIds()
    {
        FillLists();
        CharacterFilter filter = Filter;
        return filter.KeepsEveryone ? null : filter.Matching(session.Editor.Characters);
    }

    /// <summary>Keeps everyone again. Does not raise <see cref="Changed"/>: the caller shows the list again.</summary>
    public void Clear()
    {
        lines.Clear();
        conditionLines.Children.Clear();
        filling = true;
        familyBox.SelectedIndex = EveryoneIndex;
        atShownDate.IsChecked = false;
        alive.Clear();
        filling = false;
        ShowWhatApplies();
    }

    // Tells the list that the user changed the filter.
    private void Tell()
    {
        if (!filling)
        {
            ShowWhatApplies();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // Puts the map's lineages and attributes in the lists (see the file header).
    private void FillLists()
    {
        CharacterBook book = session.Editor.Characters;
        List<string> names = new List<string> { "Everyone", "No lineage" };
        List<string> ids = new List<string>();
        foreach (CharacterRow row in LineageListing.RowsOf(book))
        {
            names.Add(row.Name + " (" + row.AliveText + ")");  // "House Valois (12 members)"
            ids.Add(row.Id);
        }

        if (!SameTexts(names, familyNames) || !SameTexts(ids, lineageIds))
        {
            string? chosen = Filter.LineageId;
            int kept = familyBox.SelectedIndex == NoLineageIndex ? NoLineageIndex : EveryoneIndex;
            familyNames = names;
            lineageIds = ids;
            filling = true;
            familyBox.ItemsSource = names;
            int place = chosen == null ? -1 : ids.IndexOf(chosen);
            familyBox.SelectedIndex = place >= 0 ? place + NoLineageIndex + 1 : kept;
            filling = false;
        }

        List<AttributeDefinition> offered = OfferedAttributes();
        filling = true;
        alive.Follow();
        foreach (CharacterFilterLine line in new List<CharacterFilterLine>(lines))
        {
            if (!line.Follow(offered))
            {
                RemoveLine(line);
            }
        }

        filling = false;
        ShowWhatApplies();
    }

    // True when both lists hold the same texts in the same order (then a
    // drop-down list need not be filled again).
    internal static bool SameTexts(List<string> a, List<string> b)
    {
        bool same = a.Count == b.Count;
        for (int i = 0; same && i < a.Count; i++)
        {
            same = a[i] == b[i];
        }

        return same;
    }

    // Greys out or hides what has no effect now.
    private void ShowWhatApplies()
    {
        withSpouses.IsEnabled = familyBox.SelectedIndex > NoLineageIndex;
        clear.IsEnabled = familyBox.SelectedIndex > EveryoneIndex || alive.IsUsed || lines.Count > 0;
        addCondition.IsEnabled = OfferedAttributes().Count > 0;
        atShownDate.IsVisible = lines.Count > 0 && (alive.Number ?? CharactersWindow.ShownNumber(session.Editor)) != null;
        atShownDate.Content = alive.Number == null ? "Only values at the date shown" : "Only values at " + CharacterDate.NumberText(alive.Number.Value);
    }

    private List<AttributeDefinition> OfferedAttributes()
    {
        List<AttributeDefinition> offered = new List<AttributeDefinition>();
        foreach (AttributeDefinition attribute in session.Editor.Characters.CharacterAttributes)
        {
            if (attribute.Kind != AttributeKind.FromNewerApp && (!attribute.Hidden || session.ShowHidden))
            {
                offered.Add(attribute);
            }
        }

        return offered;
    }

    private void AddCondition()
    {
        CharacterFilterLine line = new CharacterFilterLine(OfferedAttributes());
        line.Changed += (sender, e) => Tell();
        line.Removed += (sender, e) =>
        {
            RemoveLine(line);
            Tell();
        };
        lines.Add(line);
        conditionLines.Children.Add(line);
        Tell();
    }

    private void RemoveLine(CharacterFilterLine line)
    {
        lines.Remove(line);
        conditionLines.Children.Remove(line);
    }
}
