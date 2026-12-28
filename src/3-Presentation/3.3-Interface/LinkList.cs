// LinkList.cs (subset 3.3 Interface)
//
// WHAT: the list of the ways to link two people, in "Generate people > Two people": one button for
// each way, under the name of its kind; the one chosen shows the box of its year, when
// the user may choose it. Two filters above: the kind, and "Nobody new".
//
// ONE ROW: what happens, then what they become and how many people are made:
//   Ada (sister of Robert) marries Hugh
//   Hugh is the husband of Ada, the sister of Robert · nobody new
//
// WHO MAKES THE LINK AGAIN after a click or a typed year: the window, which hears every change of the
// boxes on its left side (ToolWindows.WatchEdits).

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.FamilyLinks;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the two filters of the list let through.</summary>
/// <param name="Kind">Only this kind; null for all of them.</param>
/// <param name="NobodyNew">True for the ways that need no new person.</param>
internal sealed record LinkFilter(FamilyLinkKind? Kind, bool NobodyNew)
{
    /// <summary>Whether a way is shown.</summary>
    /// <param name="proposal">The way.</param>
    /// <returns>True or false.</returns>
    public bool Shows(LinkProposal proposal)
    {
        return (Kind == null || proposal.Kind == Kind) && (!NobodyNew || proposal.NewPeople == 0);
    }
}

/// <summary>Shows the ways to link two people (see the file header).</summary>
internal sealed class LinkList : StackPanel
{
    private static readonly (FamilyLinkKind Kind, string Words)[] Kinds =
    {
        (FamilyLinkKind.Marriage, "Marriage"),
        (FamilyLinkKind.CommonAncestor, "Common ancestor"),
        (FamilyLinkKind.Descent, "One descends from the other"),
        (FamilyLinkKind.ChildTogether, "A child together"),
        (FamilyLinkKind.Adoption, "Adoption"),
    };

    private readonly ComboBox kindBox = new ComboBox { Width = 250, ItemsSource = new[] { "Every kind" }.Concat(Kinds.Select(kind => kind.Words)).ToArray(), SelectedIndex = 0 };
    private readonly CheckBox nobodyNewBox = new CheckBox { Content = "Nobody new" };
    private readonly StackPanel filters = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
    private readonly StackPanel rows = new StackPanel { Spacing = 4 };
    private readonly TextBox yearBox = new TextBox { Width = 90, PlaceholderText = "any" };
    private readonly TextBlock yearsText = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel yearLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(12, 2, 0, 6) };
    private IReadOnlyList<LinkProposal> proposals = new List<LinkProposal>();
    private string note = "";
    private LinkIdea? chosen;

    /// <summary>Creates the list, empty.</summary>
    public LinkList()
    {
        Spacing = 8;
        filters.Children.Add(kindBox);
        ToolTip.SetTip(nobodyNewBox, "Only the ways that need no new person.");
        filters.Children.Add(nobodyNewBox);
        yearLine.Children.Add(new TextBlock { Text = "In the year", VerticalAlignment = VerticalAlignment.Center });
        yearLine.Children.Add(yearBox);
        yearLine.Children.Add(yearsText);
        kindBox.SelectionChanged += (sender, e) => OnFiltered();
        nobodyNewBox.IsCheckedChanged += (sender, e) => OnFiltered();
        Children.Add(filters);
        Children.Add(rows);
    }

    /// <summary>The way chosen, or null when there is none.</summary>
    public LinkIdea? Chosen
    {
        get { return chosen; }
    }

    /// <summary>The box of the year (for tests).</summary>
    internal TextBox YearBox
    {
        get { return yearBox; }
    }

    /// <summary>The filters (for tests).</summary>
    internal (ComboBox Kind, CheckBox NobodyNew) Filters
    {
        get { return (kindBox, nobodyNewBox); }
    }

    /// <summary>The ways shown, after the filters.</summary>
    internal List<LinkProposal> Shown
    {
        get { return proposals.Where(Filter.Shows).ToList(); }
    }

    /// <summary>What the filters let through now.</summary>
    public LinkFilter Filter
    {
        get { return new LinkFilter(kindBox.SelectedIndex <= 0 ? null : Kinds[kindBox.SelectedIndex - 1].Kind, nobodyNewBox.IsChecked == true); }
    }

    /// <summary>Fills the list; the buttons are made again only when it changed, so that a year being typed keeps its box.</summary>
    /// <param name="found">The ways.</param>
    /// <param name="idea">The one that is chosen.</param>
    /// <param name="remark">A sentence under the list, or "".</param>
    public void Fill(IReadOnlyList<LinkProposal> found, LinkIdea? idea, string remark = "")
    {
        if (ReferenceEquals(proposals, found) && chosen == idea)
        {
            return;
        }

        if (chosen != idea)
        {
            yearBox.Text = "";
        }

        (proposals, chosen, note) = (found, idea, remark);
        MakeRows();
    }

    /// <summary>Chooses a way, as a click does.</summary>
    /// <param name="idea">One of those shown, or null for none.</param>
    public void Choose(LinkIdea? idea)
    {
        if (idea != chosen)
        {
            yearBox.Text = "";  // the year of another wedding
            chosen = idea;
            RadioButton? button = ButtonOf(idea);
            if (button != null)
            {
                button.IsChecked = true;  // already so after a click; not when the program chooses
            }

            PlaceYear();
        }
    }

    /// <summary>Corrects the number of new people of a way: another seed can need more or fewer than the list says.</summary>
    /// <param name="idea">The way.</param>
    /// <param name="newPeople">How many people were made for it.</param>
    public void ShowNewPeople(LinkIdea idea, int newPeople)
    {
        LinkProposal? proposal = proposals.FirstOrDefault(one => one.Idea == idea);
        if (proposal != null && ButtonOf(idea)?.Content is StackPanel words)
        {
            ((TextBlock)words.Children[1]).Text = SecondLine(proposal, newPeople);
        }
    }

    /// <summary>Reads the year.</summary>
    /// <param name="listIsRight">False when the list must be looked for again: its first and last years do not count then.</param>
    /// <param name="problem">What is wrong with it, or null.</param>
    /// <returns>The year; null for any.</returns>
    public double? ReadYear(bool listIsRight, out string? problem)
    {
        problem = null;
        PossibleYears? years = YearsOfChosen();
        string typed = (yearBox.Text ?? "").Trim();
        if (years == null || typed.Length == 0)
        {
            return null;
        }

        if (!CharacterDate.TryReadNumber(typed, out double? year) || (listIsRight && (year < years.First || year > years.Last)))
        {
            problem = "Choose a year " + InWords(years) + ", or leave the box empty.";
            return null;
        }

        return year;
    }

    private PossibleYears? YearsOfChosen()
    {
        return proposals.FirstOrDefault(one => one.Idea == chosen)?.Years;
    }

    private static string InWords(PossibleYears years)
    {
        return "from " + CharacterDate.NumberText(years.First) + " to " + CharacterDate.NumberText(years.Last);
    }

    // The way chosen may be hidden now: the first one shown is chosen instead, or none when all are hidden.
    private void OnFiltered()
    {
        List<LinkProposal> shown = Shown;
        if (!shown.Exists(one => one.Idea == chosen))
        {
            Choose(shown.FirstOrDefault()?.Idea);
        }

        MakeRows();
    }

    private void MakeRows()
    {
        (yearLine.Parent as Panel)?.Children.Remove(yearLine);
        rows.Children.Clear();
        filters.IsVisible = proposals.Count > 0;
        List<LinkProposal> shown = Shown;
        foreach ((FamilyLinkKind kind, string words) in Kinds)
        {
            List<LinkProposal> ofKind = shown.FindAll(one => one.Kind == kind);
            if (ofKind.Count > 0)
            {
                rows.Children.Add(new TextBlock { Text = words, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 0) });
                ofKind.ForEach(one => rows.Children.Add(MakeRow(one)));
            }
        }

        if (shown.Count == 0 && proposals.Count > 0)
        {
            rows.Children.Add(new TextBlock { Text = "No way of this kind: change the filters above.", TextWrapping = TextWrapping.Wrap });
        }

        if (note.Length > 0)
        {
            rows.Children.Add(new TextBlock { Text = note, Opacity = 0.8, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        }

        PlaceYear();
    }

    private StackPanel MakeRow(LinkProposal proposal)
    {
        StackPanel words = new StackPanel { Margin = new Thickness(6, 2) };
        words.Children.Add(new TextBlock { Text = proposal.Title, TextWrapping = TextWrapping.Wrap });
        words.Children.Add(new TextBlock { Text = SecondLine(proposal, proposal.NewPeople), Opacity = 0.8, TextWrapping = TextWrapping.Wrap, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize) });
        RadioButton button = new RadioButton { Content = words, GroupName = "WayToLink", IsChecked = proposal.Idea == chosen, HorizontalAlignment = HorizontalAlignment.Stretch, Tag = proposal.Idea };
        button.Classes.Add("tool");
        button.IsCheckedChanged += (sender, e) =>
        {
            if (button.IsChecked == true)
            {
                Choose(proposal.Idea);
            }
        };
        StackPanel row = new StackPanel();  // the line of the year comes under the button chosen
        row.Children.Add(button);
        return row;
    }

    private static string SecondLine(LinkProposal proposal, int newPeople)
    {
        return proposal.After + " · " + (newPeople == 0 ? "nobody new" : newPeople == 1 ? "1 new person" : newPeople + " new people");
    }

    // The button of a way, or null when the filters hide it.
    private RadioButton? ButtonOf(LinkIdea? idea)
    {
        return rows.Children.OfType<StackPanel>().Select(row => row.Children[0]).OfType<RadioButton>().FirstOrDefault(button => button.Tag is LinkIdea its && its == idea);
    }

    private void PlaceYear()
    {
        (yearLine.Parent as Panel)?.Children.Remove(yearLine);
        PossibleYears? years = YearsOfChosen();
        if (years != null && ButtonOf(chosen)?.Parent is StackPanel row)
        {
            yearsText.Text = InWords(years);
            row.Children.Add(yearLine);
        }
    }
}
