// HistoricalModelsTests.cs (tests of subset 1.25)
//
// WHAT: every historical model holds together and runs as a country of its own; how
// they fit a state of the map is in another file (HistoricalModelsOnMapTests.cs).

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.HistoricalElections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the historical models (see the file header).</summary>
public sealed class HistoricalModelsTests
{
    /// <summary>The IDs of all the models.</summary>
    public static TheoryData<string> Ids
    {
        get { return new TheoryData<string>(HistoricalModels.All.Select(model => model.Id)); }
    }

    /// <summary>What a model says holds together: every name used in a law or a liking is a value of it.</summary>
    /// <param name="id">The model.</param>
    [Theory]
    [MemberData(nameof(Ids))]
    public void A_model_only_names_what_it_has(string id)
    {
        HistoricalModel model = HistoricalModels.Find(id)!;
        List<string> values = model.Traits.SelectMany(trait => trait.Values).Select(value => value.Name).ToList();
        Assert.Equal(values.Count, values.Distinct().Count());
        Assert.All(model.Parties.SelectMany(party => party.Likings), liking => Assert.True(liking.Value.Length == 0 || values.Contains(liking.Value), liking.Value));
        Assert.True(model.Parties.Count >= 2 && model.Parties.Select(party => party.Colour).Distinct().Count() == model.Parties.Count, "two parties have the same colour");
        foreach (ModelOffice office in model.Offices)
        {
            Assert.True(office.Seats > 0 || office.SeatsEach > 0);
            Assert.True(office.SeatsBy == null || model.FindTrait(office.SeatsBy.Value) != null);
            Assert.All(office.Voters.Concat(office.Sitters ?? Array.Empty<ModelCondition>()), condition => Assert.All(condition.Values, value => Assert.Contains(value, model.FindTrait(condition.Role)!.Values.Select(one => one.Name))));
            Assert.All(office.SeatsOf, one => Assert.Contains(one.Value, model.FindTrait(office.SeatsBy!.Value)!.Values.Select(value => value.Name)));
        }

        Assert.StartsWith("https://en.wikipedia.org/wiki/", model.ReadMore, StringComparison.Ordinal);
        Assert.NotEmpty(model.Summary);
        Assert.NotEmpty(model.Simplified);
    }

    /// <summary>As a country of its own, each model fills all its seats, for a hundred years.</summary>
    /// <param name="id">The model.</param>
    [Theory]
    [MemberData(nameof(Ids))]
    public void A_model_runs_by_itself(string id)
    {
        HistoricalModel model = HistoricalModels.Find(id)!;
        Society society = ModelUse.NewCountry(model, model.Name, 7);
        society = ModelUse.Apply(society, HistoricalChoice.First(model, society, AttributeBook.Empty, CharacterBook.Empty, true, true), AttributeBook.Empty, null);
        Assert.Empty(SocietyCheck.Problems(society));
        ElectionHistory history = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        Assert.Equal(model.Offices.Count, history.Elections.Count);
        for (int i = 0; i < model.Offices.Count; i++)
        {
            ModelOffice office = model.Offices[i];
            int seats = office.Seats > 0 ? office.Seats : office.SeatsEach * model.FindTrait(office.SeatsBy!.Value)!.Values.Count;
            Assert.NotEmpty(history.Elections[i].Outcomes);
            Assert.All(history.Elections[i].Outcomes, outcome => Assert.Equal(seats, outcome.Seats));

            // Nobody too young is elected, and there is always somebody to elect.
            Trait? ages = SittingRule.AgesOf(society);
            Assert.All(history.Elections[i].Outcomes, outcome => Assert.False(outcome.NobodyCouldSit));
            if (ages != null)
            {
                int place = society.Traits.ToList().IndexOf(ages);
                int youngest = Math.Max(office.VotingAge, office.SittingAge);
                Assert.All(history.Elections[i].Outcomes.SelectMany(outcome => outcome.Elected), group =>
                    Assert.True(SittingRule.YearsOf(ages, ages.Values[group.Values[place]].Id).From >= youngest - 1, office.Name));
            }
        }
    }

    /// <summary>Ages found in the laws of the time (sources: docs/steps/version-0.102.1.md).</summary>
    /// <param name="id">The model.</param>
    /// <param name="office">The office.</param>
    /// <param name="toVote">The age to vote.</param>
    /// <param name="toSit">The age to be elected.</param>
    [Theory]
    [InlineData("rome", "Consul", 17, 42)]
    [InlineData("venice", "Senate", 25, 30)]
    [InlineData("sweden", "Riksdag", 24, 24)]
    [InlineData("france-1884", "Senate", 21, 40)]
    [InlineData("spain-1933", "Congress of Deputies", 23, 23)]
    public void The_ages_are_those_of_the_sources(string id, string office, int toVote, int toSit)
    {
        ModelOffice found = HistoricalModels.Find(id)!.Offices.Single(one => one.Name == office);
        Assert.Equal(toVote, found.VotingAge);
        Assert.Equal(toSit, Math.Max(found.VotingAge, found.SittingAge));
    }
}
