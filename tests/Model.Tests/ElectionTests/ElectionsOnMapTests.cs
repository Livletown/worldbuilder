// ElectionsOnMapTests.cs (tests of subset 1.20 ElectionsOnMap)
//
// WHAT: a country made from a state of the example world, and results put on the
// map: nothing the user made is lost, nothing is doubled, one undo takes all back.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.ElectionsOnMap;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the joints between the simulator and the map.</summary>
public sealed class ElectionsOnMapTests
{
    private static readonly NameList Names = NameList.Empty("Test")
        .With(NameKind.MaleFirstName, new[] { "Hugh", "Robert" }).With(NameKind.FemaleFirstName, new[] { "Anna", "Maud" }).With(NameKind.LineageName, new[] { "Vell", "Orm" });

    /// <summary>The provinces of the state become the shares of its people, and its council gets an election.</summary>
    [Fact]
    public void A_country_is_made_from_a_state()
    {
        MapEditor editor = World();
        Society society = Valmere(editor);
        Assert.Empty(SocietyCheck.Problems(society));
        Assert.Equal("st-valmere", society.StateId);

        // The population of the state is the sum of its provinces.
        List<string> provinces = StateOnMap.ProvincesOf(editor.Attributes, "st-valmere");
        double people = provinces.Sum(id => editor.Attributes.ValueOf("at-population", id)?.Number ?? 0);
        Assert.Equal(Math.Round(people), society.People);

        // The first trait: its shares are those of its provinces.
        Trait culture = society.Traits[0];
        Assert.Equal("at-culture", culture.AttributeId);
        string first = culture.Values[0].Id;
        double ofFirst = provinces.Where(id => StateOnMap.ValueIdIn(editor.Attributes, culture, id) == first).Sum(id => editor.Attributes.ValueOf("at-population", id)?.Number ?? 0);
        Assert.Equal(ofFirst * 100 / people, culture.Starts.Of(NumberTable.Key("", first)), 1);
        Assert.Contains(society.Elections, election => election.OfficeId == "fn-council" && election.Governs);
    }

    /// <summary>The second trait has the shares found inside each value of the first one.</summary>
    [Fact]
    public void Shares_of_a_second_trait_depend_on_the_first()
    {
        MapEditor editor = World();
        Society society = Valmere(editor);
        Trait culture = society.Traits[0];
        Trait terrain = society.Traits[1];
        Assert.Equal(culture.Id, terrain.StartsVaryWith);
        foreach (TraitValue value in culture.Values)
        {
            Assert.Equal(100, terrain.Values.Sum(one => terrain.Starts.Of(NumberTable.Key(value.Id, one.Id))), 0);
        }
    }

    /// <summary>Everything ticked, in one undo step; the holders the user made keep their seats.</summary>
    [Fact]
    public void Results_go_on_the_map_in_one_step()
    {
        MapEditor editor = World();
        Society society = Valmere(editor);
        Assert.True(editor.Execute(new PutSocietyCommand("Add country", society)).WasDone);
        CharacterBook before = editor.Characters;
        int events = editor.TimelineBook.Events.Count;
        int dates = editor.Timed.Timeline.Dates.Count;
        ElectionHistory history = ElectionRun.Of(LinkedOffices.WithTheirSeats(society, before), TestContext.Current.CancellationToken);
        Put(editor, history);

        Assert.Null(SeatCheck.Problem(editor.Characters, "fn-council"));
        Assert.All(before.Holdings, holding => Assert.NotNull(editor.Characters.FindHolding(holding.Id)));
        Assert.Contains(editor.Characters.CharacterAttributes, attribute => attribute.Id == "at-" + society.Id + "-party");
        Assert.Equal(events + history.Elections[0].Outcomes.Count, editor.TimelineBook.Events.Count);
        Assert.NotNull(editor.Characters.StateValueAt("st-valmere", "at-ruling-party", society.End));
        string last = editor.Timed.Timeline.FindByOrder(history.Elections[0].Outcomes[^1].Year)!.Id;
        string votes = "at-" + society.Id + "-votes";
        Assert.All(StateOnMap.ProvincesOf(editor.Timed.StateAt(last), "st-valmere"), id => Assert.NotNull(editor.Timed.StateAt(last).ValueOf(votes, id)));

        editor.Undo();
        Assert.Same(before, editor.Characters);
        Assert.Equal(events, editor.TimelineBook.Events.Count);
        Assert.Equal(dates, editor.Timed.Timeline.Dates.Count);
        Assert.Null(editor.Attributes.Find(votes));
        editor.Redo();
        Assert.NotNull(editor.Attributes.Find(votes));
    }

    /// <summary>Between two elections, the seats of the office are all taken, by the right number for each party.</summary>
    [Fact]
    public void Each_party_has_its_seats()
    {
        MapEditor editor = World();
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-senate", "st-estval", "Senate") { Seats = 30 }));
        Society society = ReadySocieties.Make(0, "Estval", 1100, 1160, 5) with { StateId = "st-estval" };
        society = society with { Elections = new[] { society.Elections[0] with { OfficeId = "fn-senate" } } };
        ElectionHistory history = ElectionRun.Of(LinkedOffices.WithTheirSeats(society, editor.Characters), TestContext.Current.CancellationToken);
        Put(editor, history);
        string party = "at-" + society.Id + "-party";
        foreach (ElectionOutcome outcome in history.Elections[0].Outcomes)
        {
            List<Character> sitting = editor.Characters.HoldersAt("fn-senate", outcome.Year);
            Assert.Equal(30, sitting.Count);
            foreach (PartyScore score in outcome.Scores)
            {
                Assert.Equal(score.Seats, sitting.Count(member => member.ValueAt(party, outcome.Year)?.ChoiceId == score.PartyId));
            }
        }

        // Some stay from one election to the next, and everybody has a name and a possible age.
        List<Character> made = editor.Characters.Characters.Where(one => one.Id.StartsWith("ch-" + society.Id + "-", StringComparison.Ordinal)).ToList();
        Assert.True(made.Count < history.Elections[0].Outcomes.Count * 30);
        Assert.All(made, one => Assert.Contains(' ', one.Name));
        Assert.Equal(ParliamentLook.ByValueOf(party), editor.Characters.FindFunction("fn-senate")!.Parliament.ColourBy);
    }

    /// <summary>Done twice, nothing is doubled; an elected person with a family stays.</summary>
    [Fact]
    public void Doing_it_again_replaces_what_was_there()
    {
        MapEditor editor = World();
        Society society = Valmere(editor);
        ElectionHistory history = ElectionRun.Of(LinkedOffices.WithTheirSeats(society, editor.Characters), TestContext.Current.CancellationToken);
        Put(editor, history);
        int people = editor.Characters.Characters.Count;
        int holdings = editor.Characters.Holdings.Count;
        int events = editor.TimelineBook.Events.Count;
        int attributes = editor.Attributes.Attributes.Count;
        Put(editor, history);
        Assert.Equal(people, editor.Characters.Characters.Count);
        Assert.Equal(holdings, editor.Characters.Holdings.Count);
        Assert.Equal(events, editor.TimelineBook.Events.Count);
        Assert.Equal(attributes, editor.Attributes.Attributes.Count);

        Character member = editor.Characters.Characters.Last();
        editor.Execute(new AddCharacterCommand(new Character("ch-child", "Child") { FatherId = member.Sex == Sex.Male ? member.Id : null, MotherId = member.Sex == Sex.Male ? null : member.Id }));
        Put(editor, history);
        Assert.NotNull(editor.Characters.Find(member.Id));
        Assert.Equal(people + 2, editor.Characters.Characters.Count);
        Assert.Equal(holdings, editor.Characters.Holdings.Count);
    }

    /// <summary>Only the election of one year: only its people and its event.</summary>
    [Fact]
    public void Only_one_election_can_be_put()
    {
        MapEditor editor = World();
        Society society = Valmere(editor);
        ElectionHistory history = ElectionRun.Of(LinkedOffices.WithTheirSeats(society, editor.Characters), TestContext.Current.CancellationToken);
        int events = editor.TimelineBook.Events.Count;
        ResultsChoice choice = new ResultsChoice { OnlyYear = history.Elections[0].Outcomes[1].Year };
        Assert.True(editor.Execute(new PutResultsCommand(history, choice, Names)).WasDone);
        Assert.Equal(events + 1, editor.TimelineBook.Events.Count);
        Assert.True(PutResultsCommand.AboutHowManyPeople(history, choice) <= 40);
    }

    /// <summary>The votes of the values of a trait add up to all the votes.</summary>
    [Fact]
    public void Who_voted_what_adds_up()
    {
        ElectionHistory history = ElectionRun.Of(ReadySocieties.Make(0, "Freeland", 1900, 1930, 3), TestContext.Current.CancellationToken);
        foreach (ElectionOutcome outcome in history.Elections[0].Outcomes)
        {
            Assert.Equal(history.Society.Traits.Count, outcome.ByTrait.Count);
            Assert.All(outcome.ByTrait, trait => Assert.Equal(outcome.Voted, trait.Votes.Sum(value => value.Sum()), 3));
        }
    }

    private static MapEditor World()
    {
        return ExampleWorld.Build();
    }

    private static Society Valmere(MapEditor editor)
    {
        List<string> provinces = StateOnMap.ProvincesOf(editor.Attributes, "st-valmere");
        List<TraitSource> sources = StateOnMap.Sources(editor.Attributes, provinces);
        TraitSource[] chosen = { sources.Find(one => one.AttributeId == "at-culture")!, sources.Find(one => one.AttributeId == "at-terrain")! };
        return CountryFromMap.Make(editor.Attributes, editor.Characters, new CountryChoice("st-valmere", "Valmere", chosen, "at-population", 1066, 1166, 4));
    }

    private static void Put(MapEditor editor, ElectionHistory history)
    {
        CommandResult result = editor.Execute(new PutResultsCommand(history, new ResultsChoice { Provinces = true }, Names));
        Assert.True(result.WasDone, result.RefusalReason);
    }
}
