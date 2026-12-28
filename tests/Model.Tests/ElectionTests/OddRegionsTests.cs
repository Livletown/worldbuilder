// OddRegionsTests.cs (tests of subsets 1.19, 1.20 and 1.25)
//
// WHAT: cases at the edge that a review found: numbers of seats that are all 0, a trait
// without values, a level of substates that tells nobody apart, people without a province,
// traits whose names a model does not know.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.HistoricalElections;
using Worldbuilder.Model.MapElections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of odd regions (see the file header).</summary>
public sealed class OddRegionsTests
{
    /// <summary>Numbers that are all 0 fall back on the people; a trait without values stops nothing.</summary>
    [Fact]
    public void An_assembly_is_never_empty()
    {
        Society country = FederationMap.Country();
        ElectionLaw law = new ElectionLaw { Seats = 20, SeatsByTrait = country.Traits[0].Id, Sharing = SeatSharing.Chosen };
        Assert.All(Run(country, law).Outcomes, outcome => Assert.Equal(20, outcome.Seats));

        Trait empty = new Trait("tr-empty", "Empty");
        Society odd = country with { Traits = new List<Trait>(country.Traits) { empty } };
        if (SocietyCheck.Problems(odd).Count == 0)
        {
            Assert.NotEmpty(Run(odd, law with { SeatsByTrait = empty.Id }).Outcomes);
        }
    }

    /// <summary>An empire of one kingdom of four substates: the first level tells nobody apart, the second one does. Renamed, a trait is still known.</summary>
    [Fact]
    public void A_level_that_tells_nobody_apart_is_passed()
    {
        AttributeBook book = FederationMap.Attributes();
        AttributeDefinition states = Substates.AttributeOf(book, FederationMap.StateId)!;
        List<PoliticalState> all = states.States.Select(state => state.Id == FederationMap.StateId ? new PoliticalState(state.Id, state.Name, new MapColour(1, 2, 3), "st-empire", "lk-sub") : state).ToList();
        all.Add(new PoliticalState("st-empire", "Empire", new MapColour(1, 2, 3), null, null));
        book = book.WithChangedAttribute(states.WithStates(states.LinkKinds, all));
        List<TraitSource> sources = Substates.Sources(book, "st-empire");
        Assert.Equal(new[] { 2, 3 }, sources.Select(source => source.Depth));

        Society country = FederationMap.Country() with { StateId = "st-empire", Traits = new List<Trait>() };
        Society with = MapTraits.Added(book, country, sources[0], null);
        with = SocietyEditing.WithTrait(with, with.Traits[0] with { Name = "Duchies" });
        Assert.Equal(new[] { 3 }, MapTraits.Free(book, with).Where(source => source.UnderStateId != null).Select(source => source.Depth));
    }

    /// <summary>People whose religion has no province now live where the others live, not in equal shares everywhere.</summary>
    [Fact]
    public void People_without_a_province_are_spread_as_the_others()
    {
        AttributeBook book = FederationMap.Attributes();
        Society country = FederationMap.Country();
        Trait substates = country.Traits[0];
        Trait culture = country.Traits.Single(trait => trait.AttributeId == "at-culture");
        List<TraitValue> values = new List<TraitValue>(culture.Values) { new TraitValue("ch-lost", "Lost people") };
        Society bare = country with { Traits = new List<Trait> { culture with { Values = values, StartsVaryWith = null } } };
        Society with = MapTraits.Added(book, bare, Substates.Sources(book, FederationMap.StateId)[0], "at-population");
        Trait added = with.Traits[^1];
        double[] shares = added.Values.Select(value => added.Starts.Of(NumberTable.Key("ch-lost", value.Id))).ToArray();
        Assert.Equal(100, shares.Sum(), 0);
        Assert.True(shares.Max() - shares.Min() > 1, string.Join(" ", shares));
        Assert.Equal(substates.Values.Count, added.Values.Count);
    }

    /// <summary>A trait answers for the voters only when it has a name of the model; one trait of ages is enough; "Male" is "Men".</summary>
    [Fact]
    public void A_condition_never_disappears_in_silence()
    {
        AttributeBook book = FederationMap.Attributes();
        Society country = FederationMap.Country();
        Trait blood = new Trait("tr-blood", "Blood") { Values = new[] { new TraitValue("v-1", "Highborn"), new TraitValue("v-2", "Lowborn") } };
        Trait sex = new Trait("tr-sex", "Sex") { Values = new[] { new TraitValue("v-3", "Male"), new TraitValue("v-4", "Female") } };
        country = SocietyEditing.WithTrait(SocietyEditing.WithTrait(country, blood), sex);
        foreach (HistoricalModel model in HistoricalModels.All)
        {
            foreach (ModelNeed need in ModelFit.Needs(model, model.Offices, true))
            {
                List<TraitFit> answers = ModelFit.Answers(need, country, book, false);
                Assert.DoesNotContain(answers, answer => need.ForVoters && answer.TraitId == blood.Id);
                Assert.DoesNotContain(answers, answer => need.Trait.Role == TraitRole.Age && answer.Kind == FitKind.Added);
                Assert.True(need.Trait.Role != TraitRole.Sex || !need.ForVoters || answers[0].TraitId == sex.Id, model.Id);
            }
        }
    }

    private static ElectionTrack Run(Society country, ElectionLaw law)
    {
        OfficeElection election = new OfficeElection("el-test", "Assembly") { Laws = new[] { law } };
        return ElectionRun.Of(country with { Elections = new[] { election } }, TestContext.Current.CancellationToken).Elections[0];
    }
}
