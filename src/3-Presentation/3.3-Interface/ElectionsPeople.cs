// ElectionsPeople.cs (subset 3.3 Interface)
//
// WHAT: the page "People" of the Elections window: how many people, over which
// years, and the traits they are told apart by (religion, age, region...). Each
// trait is one line with a bar of its shares; a click unfolds its settings
// (ElectionsPeopleTrait.cs), one trait at a time.
//
// WHY ONE AT A TIME: a trait has up to four tables. The page stays short enough
// to see every trait, whichever one is being changed.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The people of a country (see the file header).</summary>
internal sealed partial class ElectionsPeople : ElectionsPage
{
    private const double MostPeople = 1e11;
    private string? openTrait;  // the trait unfolded

    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsPeople(ElectionDesk desk)
        : base(desk)
    {
    }

    /// <summary>Unfolds a trait, or folds it when it is unfolded.</summary>
    /// <param name="traitId">The trait.</param>
    internal void Toggle(string traitId)
    {
        openTrait = openTrait == traitId ? null : traitId;
        givenStart = "";
        givenMove = "";
        MakeAgain();
    }

    /// <inheritdoc/>
    protected override Control Make(Society society)
    {
        StackPanel page = new StackPanel { Spacing = 4 };
        page.Children.Add(Heading("The country", "The people are not followed one by one: they are counted in groups, and people of one group do everything together. "
            + "Smaller groups give a finer history; groups that are too large make everything jump.\n\nA cycle is the time between two looks at the people: "
            + "at each cycle, some of them change, the opinion moves, and polls are published."));
        page.Children.Add(Line(
            new NumberField("People", society.People, 1, MostPeople, value => Desk.Change("Change number of people", now => now with { People = value }), true, 120), Word("people, in groups of"),
            new NumberField("GroupSize", society.GroupSize, 1, MostPeople, value => Desk.Change("Change size of groups", now => now with { GroupSize = value }), true, 84), Word(GroupsInWords(society))));
        page.Children.Add(Line(
            Word("From"), new NumberField("Start", society.Start, -1e6, 1e6, value => Desk.Change("Change first year", now => now with { Start = value })),
            Word("to"), new NumberField("End", society.End, -1e6, 1e6, value => Desk.Change("Change last year", now => now with { End = value })),
            Word("in cycles of"), new NumberField("CycleYears", society.CycleYears, 0.01, 1000, value => Desk.Change("Change length of cycles", now => now with { CycleYears = value }), false, 50), Word(society.CycleYears == 1 ? "year" : "years")));
        page.Children.Add(Line(Word("The country grows by"), new NumberField("Growth", society.Growth, -50, 50, value => Desk.Change("Change growth", now => now with { Growth = value }), false, 50), Word("% a year")));

        page.Children.Add(Heading("What makes people different", "Religion, age, work, region, culture, wealth, language, caste, species: anything you want. "
            + "People who share these traits vote in similar ways (page Parties), and may or may not have the right to vote (page Elections)."));
        foreach (Trait trait in society.Traits)
        {
            page.Children.Add(TraitCard(society, trait));
        }

        page.Children.Add(Push("+ Add a trait", AddTrait));
        return page;
    }

    private static string GroupsInWords(Society society)
    {
        double groups = society.GroupSize <= 0 ? 0 : Math.Floor(society.People / society.GroupSize);
        return "= " + NumberField.Write(groups) + " groups";
    }

    private void AddTrait()
    {
        if (Desk.Society is Society society)
        {
            Trait trait = ReadySocieties.NewTrait(FreeName("New trait", new List<Trait>(society.Traits).ConvertAll(one => one.Name)));
            openTrait = trait.Id;
            givenStart = "";
            givenMove = "";
            Desk.Change("Add trait", now => SocietyEditing.WithTrait(now, trait));
        }
    }

    /// <summary>A name nobody has yet: "New trait", then "New trait 2"...</summary>
    /// <param name="name">The name wished.</param>
    /// <param name="taken">The names already used.</param>
    /// <returns>The free name.</returns>
    internal static string FreeName(string name, List<string> taken)
    {
        string free = name;
        for (int number = 2; taken.Contains(free); number++)
        {
            free = name + " " + number;
        }

        return free;
    }

    // One trait: its line, and its settings when it is unfolded.
    private Control TraitCard(Society society, Trait trait)
    {
        bool open = trait.Id == openTrait;
        StackPanel content = new StackPanel { Spacing = 4 };
        content.Children.Add(TraitLine(society, trait, open));
        if (open)
        {
            content.Children.Add(TraitSettings(society, trait));
        }

        return new Border { Classes = { "card" }, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(6), Margin = new Thickness(0, 2), Child = content };
    }

    private Control TraitLine(Society society, Trait trait, bool open)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("18,120,*,Auto") };
        TextBlock name = new TextBlock { Text = trait.Name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        TextBlock change = new TextBlock { Text = ChangeInWords(trait.Change), FontSize = 12, Opacity = 0.8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        ShareBar bar = new ShareBar(trait.Values, StartShares(society, trait));
        Control[] parts = { Word(open ? "▾" : "▸"), name, bar, change };
        for (int i = 0; i < parts.Length; i++)
        {
            Grid.SetColumn(parts[i], i);
            line.Children.Add(parts[i]);
        }

        Button button = new Button
        {
            Name = "Trait:" + trait.Id, Content = line, Classes = { "icon" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        button.Click += (sender, e) => Toggle(trait.Id);
        return button;
    }

    private static string ChangeInWords(TraitChange change)
    {
        return change switch
        {
            TraitChange.Never => "never changes",
            TraitChange.ByChance => "by chance",
            _ => "grows older",
        };
    }

    // The share of each value among everybody at the start.
    private static double[] StartShares(Society society, Trait trait)
    {
        double[] shares = new double[trait.Values.Count];
        for (int i = 0; i < shares.Length; i++)
        {
            RuleIs question = new RuleIs(trait.Id, new[] { trait.Values[i].Id });
            shares[i] = ElectionRun.ShareWhoCanVote(society, new RuleGroup(RuleGroupKind.All, new List<VoterRule> { question }));
        }

        return shares;
    }
}
