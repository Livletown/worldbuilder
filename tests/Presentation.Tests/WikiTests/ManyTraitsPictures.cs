// ManyTraitsPictures.cs (for docs/wiki)
//
// WHAT: pictures of the Elections window with a country that has many traits, to
// see that the window still holds. WHY: the ready-made countries have four; a
// country made from a rich map has ten or more (the project owner's remark).

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>Pictures with many traits (see the file header).</summary>
public sealed class ManyTraitsPictures
{
    /// <summary>Each page, with fourteen traits, eight parties and a long rule.</summary>
    [AvaloniaFact]
    public void Pictures_with_many_traits()
    {
        MainWindow window = WikiPictures.OpenWorld();
        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", Country()));
        ElectionsWindow elections = ElectionsWikiPictures.Open(window);
        for (int page = 0; page < 5; page++)
        {
            elections.Pages.SelectedIndex = page;
            ElectionsWikiPictures.Wait(elections);
            WikiPictures.Save(elections, page == 2 ? "elections-many" : "many-" + page);
        }

        elections.People.Toggle("tr-Culture");
        elections.Pages.SelectedIndex = 0;
        ElectionsWikiPictures.Wait(elections);
        WikiPictures.Save(elections, "many-trait");

        // The list of values of a question, and a party's settings; the light theme.
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        try
        {
            elections.Pages.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            Button party = elections.GetVisualDescendants().OfType<Button>().First(button => button.Name == "Party:pa-more0");
            party.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            WikiPictures.Save(elections, "many-party");
            elections.Pages.SelectedIndex = 3;
            Dispatcher.UIThread.RunJobs();
            WikiPictures.Save(elections, "many-light");
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = UiThemes.CartographerVariant;
        }

        window.Close();
    }

    /// <summary>The ready-made democracy with ten more traits and four more parties.</summary>
    /// <returns>The country.</returns>
    internal static Society Country()
    {
        (string Name, string[] Values)[] more =
        {
            ("Culture", new[] { "Valish", "Orrin", "Highlanders", "Estvali", "Marsh folk", "Isle folk", "Others" }),
            ("Language", new[] { "Valish", "Old Orrin", "Highland", "Trade tongue" }),
            ("Wealth", new[] { "Rich", "Comfortable", "Modest", "Poor", "Destitute" }),
            ("Education", new[] { "None", "School", "University" }),
            ("Caste", new[] { "Priests", "Warriors", "Merchants", "Servants", "Outcasts" }),
            ("Terrain", new[] { "Plains", "Hills", "Mountains", "Coast", "Marsh", "Forest" }),
            ("Province rank", new[] { "Capital", "City", "Town", "Village" }),
            ("Species", new[] { "Humans", "Elves", "Dwarves" }),
            ("Sex", new[] { "Men", "Women" }),
            ("Owns land", new[] { "Yes", "No" }),
        };
        Society society = ReadySocieties.Make(0, "Valmere", 1900, 2000, 7);
        List<Trait> traits = new List<Trait>(society.Traits);
        foreach ((string name, string[] values) in more)
        {
            List<TraitValue> list = values.Select((value, i) => new TraitValue("tv-" + name + i, value) { Colour = ElectionColours.At(i) }).ToList();
            NumberTable starts = NumberTable.Empty;
            foreach (TraitValue value in list)
            {
                starts = starts.With("|" + value.Id, 100.0 / list.Count);
            }

            traits.Add(new Trait("tr-" + name, name) { Values = list, Starts = starts });
        }

        List<Party> parties = new List<Party>(society.Parties);
        string[] names = { "Union of the Valish People", "Pirates", "Old Faith", "Farmers" };
        parties.AddRange(names.Select((name, i) => new Party("pa-more" + i, name) { ShortName = i == 0 ? "UVP" : "", Colour = ElectionColours.At(4 + i) }));
        VoterRule[] rule =
        {
            society.Elections[0].Laws[0].WhoVotes.Blocks[0],
            new RuleGroup(RuleGroupKind.Any, new VoterRule[]
            {
                new RuleIs("tr-Owns land", new[] { "tv-Owns land0" }), new RuleIs("tr-Education", new[] { "tv-Education1", "tv-Education2" }),
                new RuleGroup(RuleGroupKind.All, new VoterRule[] { new RuleIs("tr-Caste", new[] { "tv-Caste0", "tv-Caste1" }), new RuleIs("tr-Species", new[] { "tv-Species0" }) }),
            }),
            new RuleGroup(RuleGroupKind.None, new VoterRule[] { new RuleIs("tr-Culture", new[] { "tv-Culture4" }) }),
        };
        OfficeElection first = society.Elections[0];
        ElectionLaw law = first.Laws[0] with { WhoVotes = new RuleGroup(RuleGroupKind.All, rule) };
        society = society with { Traits = traits, Parties = parties };
        return SocietyEditing.WithElection(society, first with { Laws = new[] { law } });
    }
}
