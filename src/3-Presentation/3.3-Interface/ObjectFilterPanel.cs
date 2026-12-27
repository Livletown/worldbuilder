// ObjectFilterPanel.cs (subset 3.3 Interface)
//
// WHAT: the filter under the search box of every list of objects:
//   Dynasty [Everyone v] [x] With spouses   Tag [(all) v]   [+ Attribute]  [Clear]
//   Alive [at any time v]                      any date (DateFilterLine.cs)
//   Age [youngest] to [oldest]                 at that date (AgeFilterLine.cs)
//   Marriage [any v] Children [any v] Office [any v]   (FamilyFilterLine.cs)
//   [Religion v] [Catholic v] [×]              one line per condition
//   [x] Only values at the date shown          while there is a condition;
//       with "Alive at 1066" chosen: "Only values at 1066", so that
//       "alive and Catholic in 1066" can be asked
// What does not make sense for a kind of object is left out: only
// characters have a dynasty, an age and a family (FilterSubjects.cs says what each kind has).
// An object must meet every condition.
//
// THE LISTS FOLLOW THE MAP: Follow is called after every change
// (ObjectBrowser.Reload); it puts the current lineages, tags and
// attributes in the lists, and drops what no longer exists (a removed
// lineage, a condition on a removed attribute).
//
// HIDDEN ATTRIBUTES are left out unless View > Show hidden is ticked, as in
// the windows' "Set a value" rows; a condition on an attribute that becomes
// hidden goes too.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The filter by dynasty, tag, date, age and attributes (see the file header).</summary>
public sealed class ObjectFilterPanel : UserControl, IListFilter
{
    // The first two lines of the "Tag" list; the tags follow.
    private const int AllIndex = 0;
    private const int NoneIndex = 1;

    private readonly EditingSession? session;
    private readonly IFilterSubject subject;
    private readonly DynastyFilterButton dynasties = new DynastyFilterButton();
    private readonly AgeFilterLine ages = new AgeFilterLine();
    private readonly FamilyFilterLine family = new FamilyFilterLine();
    private readonly CheckBox withSpouses = new CheckBox { Content = "With spouses", IsChecked = true, IsEnabled = false };
    private readonly ComboBox tagBox = new ComboBox { MinWidth = 110, MaxWidth = 200, IsTextSearchEnabled = true };
    private readonly StackPanel tagPart;
    private readonly Button addCondition = new Button { Content = "+ Attribute" };
    private readonly Button clear = new Button { Content = "Clear", IsEnabled = false };
    private readonly CheckBox atShownDate = new CheckBox { Content = "Only values at the date shown", IsVisible = false };
    private readonly DateFilterLine? date;
    private readonly StackPanel conditionLines = new StackPanel { Spacing = 4 };
    private readonly List<AttributeFilterLine> lines = new List<AttributeFilterLine>();
    private List<string> tagNames = new List<string>();
    private HashSet<string>? keptIds;  // the objects that stay, worked out by Follow; null for all
    private bool filling;  // true while the controls are set by code, not by the user

    /// <summary>Creates the panel; it keeps everything at first.</summary>
    /// <param name="session">The open map's editing session; null for a kind without families, dates and attributes.</param>
    /// <param name="subject">The kind of object.</param>
    public ObjectFilterPanel(EditingSession? session, IFilterSubject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        this.session = session;
        this.subject = subject;
        if (session != null && subject.DateLabel.Length > 0)
        {
            date = new DateFilterLine(session.Editor, subject.DateLabel, subject.DateTip);
            date.Changed += (sender, e) => Tell();
        }

        ToolTip.SetTip(withSpouses, "Also keeps the husbands and wives of the dynasties ticked who have no parents, other marriages or other children on the map.");
        ToolTip.SetTip(atShownDate, "Ticked: the value held at the date chosen above, or else at the date shown in the main window. Not ticked: any value held at some time.");
        dynasties.Changed += (sender, e) => Tell();
        ages.Changed += (sender, e) => Tell();
        family.Changed += (sender, e) => Tell();
        withSpouses.IsCheckedChanged += (sender, e) => Tell();
        tagBox.SelectionChanged += (sender, e) => Tell();
        atShownDate.IsCheckedChanged += (sender, e) => Tell();
        addCondition.Click += (sender, e) => AddCondition();
        clear.Click += (sender, e) =>
        {
            Clear();
            Changed?.Invoke(this, EventArgs.Empty);
        };
        tagPart = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        tagPart.Children.Add(new TextBlock { Text = "Tag", VerticalAlignment = VerticalAlignment.Center });
        tagPart.Children.Add(tagBox);
        Content = MakeLayout();
        FillLists();
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <summary>The number asked for in the date line, or null for no limit.</summary>
    public double? Date
    {
        get { return date?.Number; }
    }

    /// <summary>The number at which ages are counted when the date line asks for none; null: the date shown in the main window.</summary>
    public double? UsualAgesAt { get; init; }

    /// <summary>The number at which ages are counted, told in the rows and filtered; null when no date is known.</summary>
    public double? AgesAt
    {
        get { return Date ?? UsualAgesAt ?? (session == null ? null : CharactersWindow.ShownNumber(session.Editor)); }
    }

    /// <inheritdoc />
    public bool IsUsed
    {
        get { return tagBox.SelectedIndex > AllIndex || !Choices.KeepsAll; }
    }

    /// <inheritdoc />
    public string CountNote
    {
        get
        {
            double? told = Choices.LimitsAge ? AgesAt : Date;
            return told == null || subject.CountNote.Length == 0 ? "" : ", " + subject.CountNote + CharacterDate.NumberText(told.Value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<double?> Dates
    {
        get { return new[] { Date, lines.Count > 0 ? Choices.ValuesAt : null, Choices.LimitsAge ? AgesAt : null }; }
    }

    /// <summary>The choices as the controls say (without the tag).</summary>
    public FilterChoices Choices
    {
        get
        {
            double? shown = session == null ? null : CharactersWindow.ShownNumber(session.Editor);
            return new FilterChoices
            {
                NoLineage = dynasties.NoDynasty,
                LineageIds = dynasties.LineageIds,
                WithSpouses = withSpouses.IsChecked == true,
                Date = Date,
                YoungestAge = ages.Youngest,
                OldestAge = ages.Oldest,
                AgesAt = AgesAt,
                Married = family.Married,
                WithChildren = family.WithChildren,
                WithOffice = family.WithOffice,
                Conditions = lines.ConvertAll(line => line.Condition),
                ValuesAt = atShownDate.IsChecked == true ? Date ?? shown : null,
            };
        }
    }

    /// <summary>Starts with only the objects that fit a number (the user can change it). Call it before the list is first shown.</summary>
    /// <param name="number">The number, for example 1066.</param>
    public void StartWithDate(double number)
    {
        date?.AskFor(number);
        ShowWhatApplies();
    }

    /// <inheritdoc />
    public void Follow()
    {
        FillLists();
        FilterChoices choices = Choices;
        keptIds = choices.KeepsAll ? null : subject.Kept(choices);
    }

    /// <inheritdoc />
    public bool Keeps(ObjectRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        int tag = tagBox.SelectedIndex;
        bool fitsTag = tag <= AllIndex || (tag == NoneIndex ? row.Tags.Count == 0 : TagList.Has(row.Tags, tagNames[tag]));
        return fitsTag && (keptIds == null || keptIds.Contains(row.Id));
    }

    /// <inheritdoc />
    public void Clear()
    {
        lines.Clear();
        conditionLines.Children.Clear();
        filling = true;
        dynasties.Clear();
        ages.Clear();
        family.Clear();
        tagBox.SelectedIndex = AllIndex;
        atShownDate.IsChecked = false;
        date?.Clear();
        filling = false;
        ShowWhatApplies();
    }

    private StackPanel MakeLayout()
    {
        WrapPanel firstLine = new WrapPanel { Orientation = Orientation.Horizontal };
        if (subject.ArePeople)
        {
            firstLine.Children.Add(new TextBlock { Text = "Dynasty", VerticalAlignment = VerticalAlignment.Center });
            firstLine.Children.Add(dynasties);
            firstLine.Children.Add(withSpouses);
        }

        firstLine.Children.Add(tagPart);
        if (subject.Attributes != null)
        {
            firstLine.Children.Add(addCondition);
        }

        bool oneLine = date != null && !subject.ArePeople && subject.Attributes == null;  // only a date: one short line
        if (oneLine)
        {
            firstLine.Children.Add(date!);
        }

        firstLine.Children.Add(clear);
        foreach (Control control in firstLine.Children)
        {
            control.Margin = new Thickness(0, 0, 8, 4);
        }

        StackPanel layout = new StackPanel { Margin = new Thickness(0, 2, 0, 2) };
        layout.Children.Add(firstLine);
        if (date != null && !oneLine)
        {
            layout.Children.Add(date);
        }

        if (subject.ArePeople)
        {
            layout.Children.Add(ages);
            layout.Children.Add(family);
        }

        layout.Children.Add(conditionLines);
        layout.Children.Add(atShownDate);
        return layout;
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

    // Puts the map's lineages, tags and attributes in the lists (see the file header).
    private void FillLists()
    {
        if (subject.ArePeople && session != null)
        {
            dynasties.Follow(session.Editor.Characters);
        }

        FillTags();
        List<AttributeDefinition> offered = OfferedAttributes();
        filling = true;
        date?.Follow();
        foreach (AttributeFilterLine line in new List<AttributeFilterLine>(lines))
        {
            if (!line.Follow(offered))
            {
                RemoveLine(line);
            }
        }

        filling = false;
        ShowWhatApplies();
    }

    private void FillTags()
    {
        List<string> tags = new List<string>(TagList.Clean(subject.Tags));
        tags.Sort(ObjectListing.CompareNames);
        List<string> names = new List<string> { "(all)", "(no tag)" };
        names.AddRange(tags);
        if (!SameTexts(names, tagNames))
        {
            string chosen = tagBox.SelectedIndex > AllIndex ? tagNames[tagBox.SelectedIndex] : names[AllIndex];
            tagNames = names;
            filling = true;
            tagBox.ItemsSource = names;
            tagBox.SelectedIndex = Math.Max(AllIndex, names.IndexOf(chosen));  // a tag no longer used becomes "(all)"
            filling = false;
        }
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
        withSpouses.IsEnabled = dynasties.LineageIds.Count > 0;
        ages.ShowProblem(AgesAt);
        tagPart.IsVisible = tagNames.Count > NoneIndex + 1;  // no tag in use: nothing to choose
        clear.IsVisible = tagPart.IsVisible || date != null || subject.Attributes != null;
        clear.IsEnabled = dynasties.IsUsed || ages.IsUsed || family.IsUsed || tagBox.SelectedIndex > AllIndex || date?.IsUsed == true || lines.Count > 0;
        addCondition.IsEnabled = OfferedAttributes().Count > 0;
        atShownDate.IsVisible = lines.Count > 0 && (Date ?? CharactersWindow.ShownNumber(session!.Editor)) != null;
        atShownDate.Content = Date == null ? "Only values at the date shown" : "Only values at " + CharacterDate.NumberText(Date.Value);
    }

    private List<AttributeDefinition> OfferedAttributes()
    {
        List<AttributeDefinition> offered = new List<AttributeDefinition>();
        foreach (AttributeDefinition attribute in subject.Attributes ?? Array.Empty<AttributeDefinition>())
        {
            if (attribute.Kind != AttributeKind.FromNewerApp && (!attribute.Hidden || session?.ShowHidden == true))
            {
                offered.Add(attribute);
            }
        }

        return offered;
    }

    private void AddCondition()
    {
        AttributeFilterLine line = new AttributeFilterLine(OfferedAttributes());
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

    private void RemoveLine(AttributeFilterLine line)
    {
        lines.Remove(line);
        conditionLines.Children.Remove(line);
    }
}
