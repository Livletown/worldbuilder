// HistoricalModelsOnMapTests.cs (tests of subset 1.25)
//
// WHAT: a historical model given to a state of the map takes what is there (its
// substates, offices, religions, ages) and changes nothing that the user made.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.HistoricalElections;
using Worldbuilder.Model.MapElections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the models on a map (see the file header).</summary>
public sealed class HistoricalModelsOnMapTests
{
    /// <summary>The IDs of all the models.</summary>
    public static TheoryData<string> Ids
    {
        get { return HistoricalModelsTests.Ids; }
    }

    /// <summary>Every model fits a country that exists: what it had is still there, to the letter.</summary>
    /// <param name="id">The model.</param>
    [Theory]
    [MemberData(nameof(Ids))]
    public void A_model_only_adds_to_a_country(string id)
    {
        HistoricalModel model = HistoricalModels.Find(id)!;
        AttributeBook book = FederationMap.Attributes();
        Society before = FederationMap.Country();
        before = SocietyEditing.WithElection(before, new OfficeElection("el-mine", "My council") { Governs = true });
        ModelChoice choice = HistoricalChoice.First(model, before, book, CharacterBook.Empty, false, false);
        Society after = ModelUse.Apply(before, choice, book, null);

        Assert.Equal(before.Parties, after.Parties);
        Assert.Equal(before.Traits, after.Traits.Take(before.Traits.Count));
        Assert.Same(before.FindElection("el-mine"), after.Elections[0]);
        Assert.Equal(1 + model.Offices.Count, after.Elections.Count);
        Assert.Single(after.Elections, election => election.Governs);
        Assert.All(before.Leanings.All, one => Assert.Equal(one.Value, after.Leanings.Of(one.Key)));
        Assert.Equal((before.Turnout, before.Swings, before.People, before.GroupSize), (after.Turnout, after.Swings, after.People, after.GroupSize));

        ElectionHistory history = ElectionRun.Of(after, TestContext.Current.CancellationToken);
        Assert.All(history.Elections, track => Assert.All(track.Outcomes, outcome => Assert.True(outcome.CouldVote > 0 && outcome.Seats > 0)));
    }

    /// <summary>The Senate of the United States gives two seats to each substate of the map, and the president an elector map of them.</summary>
    [Fact]
    public void Substates_of_the_map_take_the_place_of_the_states()
    {
        AttributeBook book = FederationMap.Attributes();
        Society country = FederationMap.Country();
        Society made = ModelUse.Apply(country, HistoricalChoice.First(HistoricalModels.Find("usa-today")!, country, book, CharacterBook.Empty, false, false), book, null);
        Trait substates = Substates.TraitIn(book, made)!;
        Assert.DoesNotContain(made.Traits, trait => trait.Name == "State");
        ElectionLaw senate = made.Elections.Single(one => one.Name == "Senate").Laws[0];
        Assert.Equal((8, substates.Id, 3), (senate.Seats, senate.SeatsByTrait, senate.Parts));
        ElectionLaw president = made.Elections.Single(one => one.Name == "President").Laws[0];
        Assert.Equal((535, 2, substates.Id), (president.ElectorCount, president.SeatsForEach, president.SeatsByTrait));

        // A country that has no trait of substates yet gets it from the map.
        Society bare = SocietyEditing.WithoutTrait(country, substates.Id);
        ModelChoice choice = HistoricalChoice.First(HistoricalModels.Find("usa-today")!, bare, book, CharacterBook.Empty, false, false);
        Assert.Equal(FitKind.FromMap, choice.Fits[TraitRole.Region].Kind);
        Assert.NotNull(Substates.TraitIn(book, ModelUse.Apply(bare, choice, book, null)));
    }

    /// <summary>"From 30 on" in a country of children, adults and elders; "only nobles" in one that has no nobles.</summary>
    [Fact]
    public void The_conditions_to_vote_use_the_ages_of_the_country()
    {
        Society country = FederationMap.Country();
        AttributeBook book = FederationMap.Attributes();
        Trait ages = country.Traits.Single(trait => trait.Change == TraitChange.Ages);
        Society made = ModelUse.Apply(country, HistoricalChoice.First(HistoricalModels.Find("athens")!, country, book, CharacterBook.Empty, false, false), book, null);
        string words = VoterRuleWords.Of(made.Elections[0].Laws[0].WhoVotes, made.Traits);
        Assert.Equal("Generation is not Children, and Status is Citizens, and Sex is Men", words);
        Assert.Same(ages, made.FindTrait(ages.Id));
        Assert.Equal(new[] { "Sex", "Status" }, made.Traits.Skip(country.Traits.Count).Select(trait => trait.Name).Order());
    }

    /// <summary>The office of the state with the same name is taken, with the seats it has; one of another kind is not proposed.</summary>
    [Fact]
    public void Offices_of_the_state_are_taken_first()
    {
        Society country = FederationMap.Country();
        AttributeBook book = FederationMap.Attributes();
        CharacterBook offices = CharacterBook.Empty.WithFunction(new StateFunction("fn-king", FederationMap.StateId, "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-moot", FederationMap.StateId, "Moot") { Seats = 40 }).WithFunction(new StateFunction("fn-senate", FederationMap.StateId, "Senate") { Seats = 20 });
        ModelChoice choice = HistoricalChoice.First(HistoricalModels.Find("usa-today")!, country, book, offices, false, false);
        Assert.Equal(new[] { null, "fn-senate", "fn-moot" }, choice.Offices.Select(one => one.Target.OfficeId));
        Society made = ModelUse.Apply(country, choice, book, null);
        OfficeElection senate = made.Elections.Single(one => one.OfficeId == "fn-senate");
        Assert.Equal((20, VotingSystem.RegionsFirst), (senate.Laws[0].Seats, senate.Laws[0].System));

        List<OfficeTarget> forPresident = ModelOffices.Targets(choice.Model.Offices[0], country, offices);
        Assert.Equal(new[] { "King", "President" }, forPresident.Select(one => one.Name));
        ElectionHistory history = ElectionRun.Of(LinkedOffices.WithTheirSeats(made, offices), TestContext.Current.CancellationToken);
        Assert.All(history.TrackOf(senate.Id)!.Outcomes, outcome => Assert.Equal(20, outcome.Seats));
    }

    /// <summary>On an election that exists, a model is a reform: the laws before it stay.</summary>
    [Fact]
    public void A_model_can_reform_an_election()
    {
        Society country = SocietyEditing.WithElection(FederationMap.Country(), new OfficeElection("el-mine", "My council"));
        AttributeBook book = FederationMap.Attributes();
        HistoricalModel germany = HistoricalModels.Find("germany-today")!;
        ModelChoice choice = HistoricalChoice.First(germany, country, book, CharacterBook.Empty, true, false);
        OfficeTarget mine = ModelOffices.Targets(germany.Offices[0], country, CharacterBook.Empty).Single(one => one.ElectionId == "el-mine");
        choice = choice with { Offices = new[] { (germany.Offices[0], mine) }, From = 1949 };
        Society made = ModelUse.Apply(country, choice, book, null);
        OfficeElection election = Assert.Single(made.Elections);
        Assert.Equal(2, election.Laws.Count);
        Assert.Same(country.Elections[0].Laws[0], election.Laws[0]);
        Assert.Equal((1949, 5, 630), (election.Laws[1].From, election.Laws[1].Threshold, election.Laws[1].Seats));

        // The parties of the model join that year, beside those of the country.
        Assert.Equal(country.Parties, made.Parties.Take(country.Parties.Count));
        Assert.All(made.Parties.Skip(country.Parties.Count), party => Assert.Equal(1949, party.From));
        Assert.Equal(made.Parties.Count, made.Parties.Select(party => party.Name).Distinct().Count());

        // The same year again replaces that reform; the first year replaces them all.
        Assert.Equal(2, ModelUse.Apply(made, choice, book, null).Elections[0].Laws.Count);
        Assert.Single(ModelUse.Apply(made, choice with { From = made.Start }, book, null).Elections[0].Laws);
    }

    /// <summary>A new country in a state: its peoples come from the map, its ages and its parties from the model.</summary>
    /// <param name="id">The model.</param>
    [Theory]
    [MemberData(nameof(Ids))]
    public void A_model_makes_a_country_in_a_state(string id)
    {
        HistoricalModel model = HistoricalModels.Find(id)!;
        AttributeBook book = FederationMap.Attributes();
        CharacterBook characters = FederationMap.Characters;
        List<TraitSource> sources = StateOnMap.Sources(book, StateOnMap.ProvincesOf(book, FederationMap.StateId));
        TraitSource[] chosen = { Substates.Sources(book, FederationMap.StateId)[0], sources.Find(one => one.AttributeId == "at-culture")! };
        CountryChoice from = new CountryChoice(FederationMap.StateId, "Federation", chosen, "at-population", 1100, 1200, 7);
        Society made = ModelUse.NewCountryInState(model, book, characters, from, true);
        made = ModelUse.Apply(made, HistoricalChoice.First(model, made, book, characters, true, true), book, "at-population");
        Assert.Equal(model.Parties.Select(party => party.Name), made.Parties.Select(party => party.Name));
        Assert.True(made.Traits.Count(trait => trait.Change == TraitChange.Ages) <= 1);
        Assert.Empty(SocietyCheck.Problems(made));
        ElectionHistory history = ElectionRun.Of(LinkedOffices.WithTheirSeats(made, characters), TestContext.Current.CancellationToken);
        Assert.All(history.Elections, track => Assert.All(track.Outcomes, outcome => Assert.True(outcome.CouldVote > 0)));
    }

    /// <summary>The tree: every office is in one group of each kind, and the search looks at every word.</summary>
    [Fact]
    public void The_tree_sorts_every_office_once()
    {
        int offices = HistoricalModels.All.Sum(model => model.Offices.Count);
        foreach (ModelOrder order in Enum.GetValues<ModelOrder>())
        {
            Assert.Equal(offices, ModelTree.By(order, "").Sum(group => group.Entries.Sum(entry => entry.Offices.Count)));
        }

        List<ModelGroup> byLot = ModelTree.By(ModelOrder.Counting, "").FindAll(group => group.Name == "Drawn by lot");
        Assert.Equal(new[] { "athens", "uttaramerur", "florence" }, Assert.Single(byLot).Entries.Select(entry => entry.Model.Id));
        Assert.Equal("athens", Assert.Single(Assert.Single(ModelTree.By(ModelOrder.Era, "tribe GENERALS")).Entries).Model.Id);
        Assert.Empty(ModelTree.By(ModelOrder.Era, "zzz"));
        Assert.Equal(HistoricalModels.All.Count, HistoricalModels.All.Select(model => model.Id).Distinct().Count());
    }
}
