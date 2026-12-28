// ThroneVoteWindowTests.cs
//
// WHAT: the boxes of a vote in the event "Election" of "Generate people > A throne"
// (ThroneVotePart.cs): one line for each party, the shares once the vote is held.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class ThroneVoteWindowTests
{
    private const string King = "fn-king";

    // A crown, and a country whose second election is the one for this crown.
    private static Society Prepare(MapEditor editor, bool tied)
    {
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null) }))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction(King, "st-a", "King of Arles") { IsHeadOfState = true })).WasDone);
        Society made = ReadySocieties.Make(0, "Norland", 0, 200, 7);
        return tied ? made with { Elections = new List<OfficeElection> { made.Elections[0], made.Elections[1] with { OfficeId = King } } } : made;
    }

    private static GeneratePeopleWindow Open(MainWindow window)
    {
        _ = GeneratePeopleWindow.ShowThroneAsync(window, window.Session!, King, message => { });
        GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
        CharactersWindowTests.FindBox(generator, "Seed").Text = "5";
        return generator;
    }

    [AvaloniaFact]
    public void An_election_tied_to_the_throne_is_used_at_once_and_the_shares_are_shown()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            Society country = Prepare(editor, tied: true);
            Assert.True(editor.Execute(new PutSocietyCommand("Add a country", country)).WasDone);
            GeneratePeopleWindow generator = Open(window);
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            throne.AddEvent(ThroneEventKind.Election);
            GeneratorSteps.Wait(generator);

            ThroneEventRow row = Assert.Single(throne.EventRows);
            Assert.Equal(ThroneTaker.ElectionWinner, row.Event.Taker);
            Assert.Equal(country.Elections[1].Id, row.Event.Vote!.ElectionId);
            Assert.Equal(country.Parties.Select(party => party.Id), row.VoteBoxes.Camps.Select(camp => camp.PartyId));
            Assert.All(row.VoteBoxes.Camps, camp => Assert.EndsWith(" %", camp.Share));
            Assert.StartsWith("Victory for", row.OutcomeWords);

            // Someone of the map asked for but not chosen: said, and the numbers go away.
            row.VoteBoxes.Camps[0].Choice.Choose(ThroneTaker.DynastyOfMap, null);
            GeneratorSteps.Wait(generator);
            Assert.Equal("Choose who stands for " + country.Parties[0].Name + ".", row.OutcomeWords);
            Assert.All(row.VoteBoxes.Camps, camp => Assert.Equal("", camp.Share));

            // Closed and opened again: the same boxes.
            ThroneEvent before = row.Event;
            generator.Close();
            throne = (ThroneMakerPart)Open(window).Maker;
            Assert.Equal(before, Assert.Single(throne.EventRows).Event);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Parties_come_and_go_with_the_year_and_choices_survive_a_country_that_goes_and_comes_back()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            Society country = Prepare(editor, tied: true);
            country = country with { Parties = country.Parties.Select((party, place) => place == 0 ? party with { From = 150 } : party).ToList() };
            Assert.True(editor.Execute(new PutSocietyCommand("Add a country", country)).WasDone);
            GeneratePeopleWindow generator = Open(window);
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            throne.AddEvent(ThroneEventKind.Election);  // in 100
            ThroneEventRow row = Assert.Single(throne.EventRows);
            Assert.Equal(new[] { ThroneTaker.LawfulHeir, ThroneTaker.Relative }, row.VoteBoxes.Camps.Take(2).Select(camp => camp.Choice.Taker));

            // The first party is founded: the others make room, nobody stands twice for the same person.
            CharactersWindowTests.FindBox(row, "Year").Text = "160";
            GeneratorSteps.Wait(generator);
            Assert.Equal(new[] { ThroneTaker.LawfulHeir, ThroneTaker.Relative, ThroneTaker.NewDynasty }, row.VoteBoxes.Camps.Take(3).Select(camp => camp.Choice.Taker));

            // Someone chosen for it stays chosen in a year without it, and while the country is away.
            row.VoteBoxes.Camps[0].Choice.Choose(ThroneTaker.NewDynasty, null);
            CharactersWindowTests.FindBox(row, "Year").Text = "100";
            Assert.True(editor.Execute(new RemoveSocietyCommand(country.Id)).WasDone);
            GeneratorSteps.Wait(generator);
            Assert.StartsWith("The election simulator has no country yet", row.OutcomeWords);
            editor.Undo();
            CharactersWindowTests.FindBox(row, "Year").Text = "160";
            GeneratorSteps.Wait(generator);
            Assert.Equal(country.Parties[0].Id, row.VoteBoxes.Camps[0].PartyId);
            Assert.Equal(ThroneTaker.NewDynasty, row.VoteBoxes.Camps[0].Choice.Taker);
            Assert.StartsWith("Victory for", row.OutcomeWords);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Without_a_country_the_row_says_where_to_make_one_and_follows_it()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            Society country = Prepare(editor, tied: false);
            GeneratePeopleWindow generator = Open(window);
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            throne.AddEvent(ThroneEventKind.Election);
            ThroneEventRow row = Assert.Single(throne.EventRows);
            Assert.Equal(ThroneTaker.Relative, row.Event.Taker);  // no election of its own: as before
            row.Taker.Choose(ThroneTaker.ElectionWinner, null);
            GeneratorSteps.Wait(generator);
            Assert.StartsWith("The election simulator has no country yet", row.OutcomeWords);

            // Made in the other window: the vote is held without a click here.
            Assert.True(editor.Execute(new PutSocietyCommand("Add a country", country)).WasDone);
            GeneratorSteps.Wait(generator);
            row = Assert.Single(throne.EventRows);
            Assert.StartsWith("Victory for", row.OutcomeWords);
            Assert.Equal(country.Parties.Count, row.VoteBoxes.Camps.Count);
        }
        finally
        {
            window.Close();
        }
    }
}
