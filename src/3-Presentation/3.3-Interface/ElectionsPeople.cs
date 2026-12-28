// ElectionsPeople.cs (subset 3.3 Interface)
//
// WHAT: the page "People" of the Elections window: how many people, over which
// years, and the traits they are told apart by (religion, age, region...). Each
// trait is one line with a bar of its shares; a click unfolds its settings
// (ElectionsPeopleTrait.cs), one trait at a time.
//
// WHY ONE AT A TIME: a trait has up to four tables. The page stays short enough
// to see every trait, whichever one is being changed. For the same reason a folded
// trait is a thin line, not a card: fifteen of them are seen at once.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The people of a country (see the file header).</summary>
internal sealed partial class ElectionsPeople : ElectionsTraitPage
{
    private const double MostPeople = 1e11;
    private string? openTrait;  // the trait unfolded

    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsPeople(ElectionDesk desk)
        : base(desk)
    {
    }

    /// <summary>Raised with a trait when the user wants to see how people change it.</summary>
    public event EventHandler<string>? ChangesRequested;

    /// <summary>Unfolds a trait, or folds it when it is unfolded.</summary>
    /// <param name="traitId">The trait.</param>
    internal void Toggle(string traitId)
    {
        openTrait = openTrait == traitId ? null : traitId;
        givenStart = "";
        MakeAgain();
    }

    /// <inheritdoc/>
    protected override Control Make(Society society)
    {
        StackPanel page = new StackPanel { Spacing = 4 };
        page.Children.Add(Heading("The country", "The people are not followed one by one: they are counted in groups, and people of one group do everything together. "
            + "Smaller groups give a finer history; groups that are too large make everything jump. With very many traits, at most " + NumberField.Write(SocietyCheck.MostKinds) + " groups are followed, like the people asked in a very large poll: what fewer than one person in a thousand has may then disappear by chance.\n\nA cycle is the time between two looks at the people: "
            + "at each cycle, some of them change, the opinion moves, and polls are published."));
        page.Children.Add(Line(
            new NumberField("People", society.People, 1, MostPeople, value => Desk.Change("Change number of people", now => now with { People = value }), true, 120), Word("people, in groups of"),
            new NumberField("GroupSize", society.GroupSize, 1, MostPeople, value => Desk.Change("Change size of groups", now => now with { GroupSize = value }), true, 84), Word(GroupsInWords(society))));
        page.Children.Add(Line(
            Word("From"), new NumberField("Start", society.Start, -1e6, 1e6, value => Desk.Change("Change first year", now => now with { Start = value })),
            Word("to"), new NumberField("End", society.End, -1e6, 1e6, value => Desk.Change("Change last year", now => now with { End = value })),
            Word("in cycles of"), new NumberField("CycleYears", society.CycleYears, 0.01, 1000, value => Desk.Change("Change length of cycles", now => now with { CycleYears = value }), false, 50), Word(society.CycleYears == 1 ? "year," : "years,"),
            Word("growth"), new NumberField("Growth", society.Growth, -50, 50, value => Desk.Change("Change growth", now => now with { Growth = value }), false, 50), Word("% a year")));

        DockPanel title = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        Button add = new Button { Name = "AddTrait", Content = Desk.Society?.StateId == null ? "+ Add a trait" : UiIcon.WordsWithArrow("+ Add a trait") };
        add.Click += (sender, e) => ShowTraitMenu(add);
        DockPanel.SetDock(add, Dock.Right);
        title.Children.Add(add);
        title.Children.Add(Heading("What makes people different", "Religion, age, work, region, culture, wealth, language, caste, species: anything you want. "
            + "People who share these traits vote in similar ways (page Parties), and may or may not have the right to vote (page Elections).\n\nThere can be as many as you want. Click on one to unfold it."));
        page.Children.Add(title);
        StackPanel traits = new StackPanel();
        List<double[]> shares = ElectionRun.SharesAtStart(society);
        for (int i = 0; i < society.Traits.Count; i++)
        {
            traits.Children.Add(TraitCard(society, society.Traits[i], shares[i]));
        }

        page.Children.Add(traits);
        return page;
    }

    private static string GroupsInWords(Society society)
    {
        double groups = society.GroupSize <= 0 ? 0 : Math.Floor(society.People / society.GroupSize);
        bool areFollowed = SocietyCheck.Kinds(society) > SocietyCheck.MostKinds && groups > SocietyCheck.MostKinds;
        return "= " + NumberField.Write(groups) + " groups" + (areFollowed ? " (" + NumberField.Write(SocietyCheck.MostKinds) + " followed)" : "");
    }

    // For a country with a state, what its provinces can still give is offered first.
    private void ShowTraitMenu(Button button)
    {
        List<TraitSource> sources = Desk.Society is Society society ? MapTraits.Free(Desk.Editor.Attributes, society) : new List<TraitSource>();
        if (sources.Count == 0)
        {
            AddTrait();
            return;
        }

        MenuFlyout menu = new MenuFlyout();
        menu.Items.Add(new MenuItem { Header = "From the map", IsEnabled = false });
        foreach (TraitSource source in sources)
        {
            MenuItem entry = new MenuItem { Header = source.Name };
            entry.Click += (sender, e) => AddFromMap(source);
            menu.Items.Add(entry);
        }

        menu.Items.Add(new Separator());
        MenuItem blank = new MenuItem { Header = "New trait" };
        blank.Click += (sender, e) => AddTrait();
        menu.Items.Add(blank);
        menu.ShowAt(button);
    }

    /// <summary>Adds a trait read from the provinces of the state.</summary>
    /// <param name="source">What it is made from.</param>
    internal void AddFromMap(TraitSource source)
    {
        AttributeBook book = Desk.Editor.Attributes;
        Desk.Change("Add trait from the map", now =>
        {
            Society with = MapTraits.Added(book, now, source, UsualCountry.PeopleId(book));
            openTrait = with.Traits[^1].Id;
            givenStart = "";
            return with;
        });
    }

    private void AddTrait()
    {
        if (Desk.Society is Society society)
        {
            Trait trait = ReadySocieties.NewTrait(FreeName("New trait", new List<Trait>(society.Traits).ConvertAll(one => one.Name)));
            openTrait = trait.Id;
            givenStart = "";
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
    private Control TraitCard(Society society, Trait trait, double[] shares)
    {
        bool open = trait.Id == openTrait;
        StackPanel content = new StackPanel { Spacing = 4 };
        content.Children.Add(TraitLine(trait, shares, open));
        if (open)
        {
            content.Children.Add(TraitSettings(society, trait));
        }

        // Unfolded, a card; folded, a line over the next trait.
        Border frame = new Border { BorderThickness = open ? new Thickness(1) : new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(open ? 6 : 0), Padding = open ? new Thickness(4) : new Thickness(5, 0, 5, 0), Margin = new Thickness(0, open ? 4 : 0), Child = content };
        if (open)
        {
            frame.Classes.Add("card");
        }
        else
        {
            UiColours.Paint(frame, Border.BorderBrushProperty, UiColours.LineBrush);
        }

        return frame;
    }

    private Control TraitLine(Trait trait, double[] shares, bool open)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("18,120,*,82") };
        TextBlock name = new TextBlock { Text = trait.Name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        TextBlock change = new TextBlock { Text = ChangeInWords(trait.Change), FontSize = 12, Opacity = 0.8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        ShareBar bar = new ShareBar(trait.Values, shares);
        Control[] parts = { FoldArrow(open), name, bar, change };
        for (int i = 0; i < parts.Length; i++)
        {
            Grid.SetColumn(parts[i], i);
            line.Children.Add(parts[i]);
        }

        Button button = new Button
        {
            Name = "Trait:" + trait.Id, Content = line, Classes = { "icon" }, Padding = new Thickness(4, 3), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        button.Click += (sender, e) => Toggle(trait.Id);
        return button;
    }

    internal static string ChangeInWords(TraitChange change)
    {
        return change switch
        {
            TraitChange.Never => "never changes",
            TraitChange.ByChance => "by chance",
            _ => "grows older",
        };
    }
}
