// SocietyEditingTests.cs
//
// WHAT: checks that removing a trait, a value or a party leaves nothing that
// still names it, and that laws stay in the order of their years.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the changes of a society (see the file header).</summary>
public sealed class SocietyEditingTests
{
    private static Society Estates()
    {
        return ReadySocieties.Make(2, "Valmere", 1300, 1500, 1);
    }

    // Every ID written in the tables, the laws and the events.
    private static string EverythingNamed(Society society)
    {
        List<string> named = new List<string>(society.Leanings.All.Keys);
        foreach (Trait trait in society.Traits)
        {
            named.AddRange(trait.Starts.All.Keys);
            named.AddRange(trait.Moves.All.Keys);
            named.Add(trait.StartsVaryWith ?? "");
            named.Add(trait.MovesVaryWith ?? "");
        }

        foreach (ElectionLaw law in society.Elections.SelectMany(election => election.Laws))
        {
            named.Add(law.SeatsByTrait ?? "");
            AddRule(law.WhoVotes, named);
        }

        named.AddRange(society.Events.Select(one => one.PartyId + one.OnlyValue));
        return string.Join(" ", named);
    }

    private static void AddRule(RuleGroup group, List<string> named)
    {
        foreach (VoterRule block in group.Blocks)
        {
            if (block is RuleIs question)
            {
                named.Add(question.TraitId);
                named.AddRange(question.ValueIds);
            }
            else
            {
                AddRule((RuleGroup)block, named);
            }
        }
    }

    /// <summary>The trait on which everything depends can be removed.</summary>
    [Fact]
    public void Removing_a_trait_removes_every_trace_of_it()
    {
        Society society = Estates();
        Trait estate = society.Traits[0];
        Assert.Contains(estate.Id, EverythingNamed(society));
        Society after = SocietyEditing.WithoutTrait(society, estate.Id);
        string named = EverythingNamed(after);
        Assert.DoesNotContain(estate.Id, named);
        Assert.All(estate.Values, value => Assert.DoesNotContain(value.Id, named));
        Assert.Equal(2, after.Traits.Count);
        Assert.Empty(SocietyCheck.Problems(after));
    }

    /// <summary>A removed party takes its leanings and its events with it.</summary>
    [Fact]
    public void Removing_a_party_removes_every_trace_of_it()
    {
        Society society = Estates();
        string party = society.Parties[0].Id;
        society = society with { Events = new[] { new OpinionEvent("ev-1", 1350, "Plague", party) } };
        Society after = SocietyEditing.WithoutParty(society, party);
        Assert.DoesNotContain(party, EverythingNamed(after));
        Assert.Empty(after.Events);
        Assert.Equal(2, after.Parties.Count);
    }

    /// <summary>When the shares begin to vary with a trait, each value starts from what was typed.</summary>
    [Fact]
    public void Varying_shares_start_from_those_of_everybody()
    {
        Trait place = new Trait("tr-1", "Place") { Values = new[] { new TraitValue("a", "A"), new TraitValue("b", "B") } };
        Trait faith = new Trait("tr-2", "Faith")
        {
            Values = new[] { new TraitValue("x", "X"), new TraitValue("y", "Y") },
            Starts = NumberTable.Empty.With("|x", 30).With("|y", 70), Moves = NumberTable.Empty.With("|x|y", 2),
        };
        Trait varying = SocietyEditing.MovesVaryingWith(SocietyEditing.StartsVaryingWith(faith, place), place);
        Assert.Equal(30, varying.Starts.Of("a|x"));
        Assert.Equal(70, varying.Starts.Of("b|y"));
        Assert.Equal(2, varying.Moves.Of("b|x|y"));
        Trait again = SocietyEditing.MovesVaryingWith(SocietyEditing.StartsVaryingWith(varying, null), null);
        Assert.Equal(faith.Starts.All, again.Starts.All);
        Assert.Equal(faith.Moves.All, again.Moves.All);
    }

    /// <summary>Reforms stay in the order of their years, and the first law always stays.</summary>
    [Fact]
    public void Laws_stay_in_order()
    {
        ElectionLaw first = new ElectionLaw();
        OfficeElection election = new OfficeElection("el-1", "Diet") { Laws = new[] { first } };
        election = SocietyEditing.WithLaw(election, null, first with { From = 1900 });
        election = SocietyEditing.WithLaw(election, null, first with { From = 1850 });
        Assert.Equal(new double?[] { null, 1850, 1900 }, election.Laws.Select(law => law.From));
        election = SocietyEditing.WithLaw(election, election.Laws[1], election.Laws[1] with { From = 1950 });
        Assert.Equal(new double?[] { null, 1900, 1950 }, election.Laws.Select(law => law.From));
        Assert.Equal(3, SocietyEditing.WithLaw(election, election.Laws[0], null).Laws.Count);
        Assert.Equal(2, SocietyEditing.WithLaw(election, election.Laws[1], null).Laws.Count);
        Assert.Same(election.Laws[1], election.LawAt(1900));
        Assert.Same(election.Laws[0], election.LawAt(1899));
    }

    /// <summary>One seat needs a single winner; many seats must not have one.</summary>
    [Fact]
    public void The_way_of_voting_follows_the_number_of_seats()
    {
        ElectionLaw parliament = new ElectionLaw { Seats = 300, System = VotingSystem.DistrictsTwoRounds };
        Assert.Equal(VotingSystem.OneWinnerTwoRounds, parliament.ForSeats(1).System);
        Assert.Equal(VotingSystem.DistrictsTwoRounds, parliament.ForSeats(1).ForSeats(40).System);
        Assert.Equal(VotingSystem.OneWinnerOneRound, new ElectionLaw().ForSeats(1).System);
        Assert.Same(parliament, parliament.ForSeats(300));
    }
}
