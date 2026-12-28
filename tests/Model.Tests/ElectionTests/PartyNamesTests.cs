// PartyNamesTests.cs
//
// WHAT: the long and the short name of a party, and where each is used.

using System.Collections.Generic;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>The names of parties (see the file header).</summary>
public sealed class PartyNamesTests
{
    /// <summary>The short name stands where room is scarce; without one, the long name does.</summary>
    [Fact]
    public void The_short_name_is_used_when_there_is_one()
    {
        Party union = new Party("pa-1", "Union of the Valish People") { ShortName = "UVP" };
        Assert.Equal(("UVP", "Union of the Valish People (UVP)"), (union.NameInShort, union.BothNames));
        Party farmers = new Party("pa-2", "Farmers");
        Assert.Equal(("Farmers", "Farmers"), (farmers.NameInShort, farmers.BothNames));
        Assert.Equal("Farmers", (farmers with { ShortName = "Farmers" }).BothNames);

    }

    /// <summary>On the map, a party has its short name, and only those of the elections put there are known.</summary>
    [Fact]
    public void The_map_knows_the_parties_that_ran()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1900, 1930, 3);
        List<Party> parties = new List<Party>(society.Parties);
        parties[0] = parties[0] with { ShortName = "ONE", Until = 1910 };
        ElectionHistory history = ElectionRun.Of(society with { Parties = parties }, TestContext.Current.CancellationToken);
        Assert.Contains("ONE", PutResultsCommand.PartyChoices(history, new ResultsChoice()).ConvertAll(choice => choice.Name));
        ResultsChoice last = new ResultsChoice { OnlyYear = history.Elections[0].Outcomes[^1].Year };
        Assert.Equal(parties.Count - 1, PutResultsCommand.PartyChoices(history, last).Count);
        Assert.DoesNotContain("ONE", PutResultsCommand.PartyChoices(history, last).ConvertAll(choice => choice.Name));
    }

    /// <summary>The idea given for a short name.</summary>
    /// <param name="name">The long name.</param>
    /// <param name="idea">The idea.</param>
    [Theory]
    [InlineData("Union of the Valish People", "UVP")]
    [InlineData("Social-Democrats", "SD")]
    [InlineData("Liberals", "")]
    [InlineData("", "")]
    public void Initials_are_an_idea(string name, string idea)
    {
        Assert.Equal(idea, Party.InitialsOf(name));
    }
}
