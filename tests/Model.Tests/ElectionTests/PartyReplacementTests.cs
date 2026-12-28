// PartyReplacementTests.cs
//
// WHAT: parties that end and are followed by others, and a history with hundreds
// of parties: what comes later must not change what came before, and the
// simulation must stay fast.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of parties over time (see the file header).</summary>
public sealed class PartyReplacementTests
{
    private static Society Country()
    {
        // Small groups: the IDs are new each time, and with them the luck of who goes to vote. Many groups make it negligible.
        return ReadySocieties.Make(0, "Freeland", 1900, 2000, 11) with { GroupSize = 100 };
    }

    private static List<string> Scores(ElectionHistory history, double before)
    {
        return history.Elections.SelectMany(track => track.Outcomes).Where(one => one.Year < before)
            .Select(one => one.ElectionId + one.Year + ":" + string.Join(",", one.Scores.Select(score => score.PartyId + score.Votes + "/" + score.Seats))).ToList();
    }

    /// <summary>One party takes a new name: the old one ends, the new one has its place, its colour and its supporters.</summary>
    [Fact]
    public void A_party_that_follows_one_other_is_like_it()
    {
        Society society = Country() with { Swings = 0, Surprises = 0 };
        Party old = society.Parties[1];
        Society after = new PartyReplacement(new[] { old.Id }, new[] { "New Path" }, 1950).In(society);
        Party heir = after.Parties[2];
        Assert.Equal(("New Path", old.Colour, 1950, null), (heir.Name, heir.Colour, heir.From, heir.Until));
        Assert.Equal(new[] { old.Id }, heir.Replaces);
        Assert.Equal(1950, after.FindParty(old.Id)!.Until);
        foreach (KeyValuePair<string, double> leaning in society.Leanings.All.Where(one => one.Key.StartsWith(old.Id, StringComparison.Ordinal)))
        {
            Assert.Equal(leaning.Value, after.Leanings.Of(leaning.Key.Replace(old.Id, heir.Id, StringComparison.Ordinal)), 6);
        }

        // The supporters stay: around 1950 the heir has about the share the old one had.
        ElectionTrack track = ElectionRun.Of(after, TestContext.Current.CancellationToken).Elections[0];
        double before = track.Opinion[49][1];
        Assert.True(before > 0.02);
        Assert.InRange(track.Opinion[50][2], before - 0.05, before + 0.05);
        Assert.Equal(0, track.Opinion[50][1]);
        Assert.Equal(0, track.Opinion[49][2]);
    }

    /// <summary>Two parties born from one are together about as strong as it was; two that merge give one as strong as both.</summary>
    [Fact]
    public void Splitting_and_merging_keep_the_supporters()
    {
        Society society = Country() with { Swings = 0, Surprises = 0 };  // the luck of a party comes from its ID, new each time
        Party old = society.Parties[0];
        Society split = new PartyReplacement(new[] { old.Id }, new[] { "Left", "Far Left" }, 1950).In(society);
        ElectionTrack track = ElectionRun.Of(split, TestContext.Current.CancellationToken).Elections[0];
        Assert.InRange(track.Opinion[50][1] + track.Opinion[50][2], track.Opinion[49][0] - 0.06, track.Opinion[49][0] + 0.06);
        Assert.NotEqual(split.Parties[1].Colour, split.Parties[2].Colour);

        Society merged = new PartyReplacement(new[] { society.Parties[0].Id, society.Parties[1].Id }, new[] { "United Left" }, 1950).In(society);
        track = ElectionRun.Of(merged, TestContext.Current.CancellationToken).Elections[0];
        Assert.InRange(track.Opinion[50][2], track.Opinion[49][0] + track.Opinion[49][1] - 0.08, track.Opinion[49][0] + track.Opinion[49][1] + 0.08);
    }

    /// <summary>A group that leaves founds a party, and the first one goes on; a party can also join one that exists.</summary>
    [Fact]
    public void A_group_can_leave_and_a_party_can_join_another()
    {
        Society society = Country();
        string first = society.Parties[0].Id;
        string second = society.Parties[2].Id;
        Society left = new PartyReplacement(new[] { first }, new[] { "Dissidents" }, 1930) { OldGoOn = true }.In(society);
        Assert.Null(left.FindParty(first)!.Until);
        Assert.Equal(first, Assert.Single(left.Parties[1].Replaces));

        Society joined = new PartyReplacement(new[] { first }, Array.Empty<string>(), 1930) { IntoId = second }.In(society);
        Assert.Equal(society.Parties.Count, joined.Parties.Count);
        Assert.Equal(1930, joined.FindParty(first)!.Until);
        Assert.Equal(first, Assert.Single(joined.FindParty(second)!.Replaces));
        Assert.Contains("cannot join", new PartyReplacement(new[] { first }, Array.Empty<string>(), 1930) { IntoId = second, OldGoOn = true }.Problem(society));
        Assert.Empty(SocietyEditing.WithoutParty(joined, first).FindParty(second)!.Replaces);
    }

    /// <summary>Those who join a party that exists bring their voters from that year on, and not before; a later new name keeps them.</summary>
    [Fact]
    public void A_party_that_joins_another_brings_its_voters()
    {
        Society society = Country() with { Swings = 0, Surprises = 0, WearOfPower = 0 };
        string first = society.Parties[0].Id;
        string second = society.Parties[2].Id;
        double[] Of(Society country, int year)
        {
            ElectionHistory history = ElectionRun.Of(country, TestContext.Current.CancellationToken);
            return country.Parties.Select((party, place) => history.Elections[0].Opinion[year - 1900][place]).ToArray();
        }

        double[] alone = Of(society, 1950);
        Society joined = new PartyReplacement(new[] { first }, Array.Empty<string>(), 1950) { IntoId = second }.In(society);
        Assert.InRange(Of(joined, 1950)[2], alone[0] + alone[2] - 0.02, alone[0] + alone[2] + 0.02);
        Assert.Equal(Of(society, 1949)[2], Of(joined, 1949)[2]);

        Society renamed = new PartyReplacement(new[] { second }, new[] { "Union" }, 1960).In(joined);
        double[] later = Of(renamed, 1960);
        double union = later[renamed.Parties.ToList().FindIndex(party => party.Name == "Union")];
        Assert.InRange(union, Of(joined, 1960)[2] - 0.05, Of(joined, 1960)[2] + 0.05);

        Society shared = new PartyReplacement(new[] { first }, new[] { "Heirs" }, 1950) { IntoId = second }.In(society);
        double[] parts = Of(shared, 1950);
        Assert.InRange(parts[1], (alone[0] / 2) - 0.04, (alone[0] / 2) + 0.04);
        Assert.InRange(parts[3], alone[2] + (alone[0] / 2) - 0.04, alone[2] + (alone[0] / 2) + 0.04);
    }

    /// <summary>Two new names between two cycles: the last party still has the wear of power of the first one.</summary>
    [Fact]
    public void Two_new_names_in_one_cycle_are_one()
    {
        Society society = Country() with { CycleYears = 4, Swings = 0, Surprises = 0, WearOfPower = 8 };
        Society once = new PartyReplacement(new[] { society.Parties[0].Id }, new[] { "A" }, 1949).In(society);
        Society twice = new PartyReplacement(new[] { once.Parties[1].Id }, new[] { "B" }, 1951).In(once);
        double expected = ElectionRun.Of(once, TestContext.Current.CancellationToken).Elections[0].Opinion[13][1];
        Assert.Equal(expected, ElectionRun.Of(twice, TestContext.Current.CancellationToken).Elections[0].Opinion[13][2], 6);
    }

    /// <summary>What cannot be is refused with a reason.</summary>
    [Fact]
    public void An_impossible_replacement_says_why()
    {
        Society society = Country();
        string first = society.Parties[0].Id;
        Society ended = SocietyEditing.WithParty(society, society.Parties[0] with { From = 1910, Until = 1920 });
        Assert.Contains("does not exist", new PartyReplacement(new[] { first }, new[] { "A" }, 1950).Problem(ended));
        Assert.Contains("only founded", new PartyReplacement(new[] { first }, new[] { "A" }, 1910).Problem(ended));
        Assert.Null(new PartyReplacement(new[] { first }, new[] { "A" }, 1920).Problem(ended));  // it had already ended that year: now it has an heir
        Assert.Contains("at least one", new PartyReplacement(Array.Empty<string>(), new[] { "A" }, 1950).Problem(society));
        Assert.Contains("follows", new PartyReplacement(new[] { first }, Array.Empty<string>(), 1950).Problem(society));
        Assert.Contains("itself", new PartyReplacement(new[] { first }, Array.Empty<string>(), 1950) { IntoId = first }.Problem(society));
    }

    /// <summary>What happens to parties in 1950 changes nothing before 1950, wherever the new party stands in the list.</summary>
    [Fact]
    public void A_party_founded_later_does_not_change_the_past()
    {
        Society society = Country();
        List<string> before = Scores(ElectionRun.Of(society, TestContext.Current.CancellationToken), 1950);
        Assert.NotEmpty(before);
        Society after = new PartyReplacement(new[] { society.Parties[0].Id }, new[] { "A", "B" }, 1950).In(society);
        ElectionHistory history = ElectionRun.Of(after, TestContext.Current.CancellationToken);
        Assert.Equal(before, Scores(history, 1950));
        Assert.Contains(history.Elections[0].Outcomes, one => one.Year >= 1950 && one.Scores.Any(score => score.PartyId == after.Parties[1].Id && score.Seats > 0));
    }

    /// <summary>A copied country has parties of its own and the same history.</summary>
    [Fact]
    public void A_copy_lives_the_same_history()
    {
        Society society = Country();
        society = new PartyReplacement(new[] { society.Parties[0].Id }, new[] { "A" }, 1950).In(society);
        Society copy = SocietyEditing.Copy(society, "Copy");
        Assert.Empty(copy.Parties.Select(party => party.Id).Intersect(society.Parties.Select(party => party.Id)));
        Assert.Equal(copy.Parties[0].Id, Assert.Single(copy.Parties[1].Replaces));
        ElectionHistory first = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        ElectionHistory second = ElectionRun.Of(copy, TestContext.Current.CancellationToken);
        Assert.Equal(first.Elections[0].Outcomes.Select(one => string.Join(",", one.Scores.Select(score => score.Votes))), second.Elections[0].Outcomes.Select(one => string.Join(",", one.Scores.Select(score => score.Votes))));
    }

    /// <summary>Three hundred parties over five centuries, about eight at a time: it runs in seconds.</summary>
    [Fact]
    public void Hundreds_of_parties_stay_fast()
    {
        Society society = WithHundreds();
        Assert.True(society.Parties.Count >= 300);
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        ElectionHistory history = ElectionRun.Of(society, TestContext.Current.CancellationToken);
        Assert.InRange(watch.Elapsed.TotalSeconds, 0, 30);  // 2 seconds here; the limit only catches a simulation that works on every party
        Assert.All(history.Elections[0].Outcomes, one => Assert.InRange(one.Scores.Count, 1, 12));
        Assert.All(history.Elections[0].Outcomes, one => Assert.Equal(one.Law.Seats, one.Scores.Sum(score => score.Seats)));
    }

    /// <summary>A country whose parties are replaced again and again.</summary>
    /// <returns>The country.</returns>
    internal static Society WithHundreds()
    {
        Society society = ReadySocieties.Make(0, "Longland", 1500, 2000, 3);
        int number = 1;
        for (double year = 1503; year < 1998; year += 3)
        {
            List<Party> present = society.Parties.Where(party => party.ExistsAt(year) && party.Until == null && (party.From ?? 0) < year).ToList();
            Party old = present[number % present.Count];
            bool splits = present.Count < 8;
            string[] names = splits ? new[] { "Party " + ++number, "Party " + ++number } : new[] { "Party " + ++number };
            string[] ending = splits ? new[] { old.Id } : new[] { old.Id, present[(number + 3) % present.Count].Id }.Distinct().ToArray();
            society = new PartyReplacement(ending, names, year).In(society);
        }

        for (int i = 0; society.Parties.Count < 300; i++)
        {
            society = SocietyEditing.WithParty(society, new Party(SocietyBook.NewId("pa"), "Short-lived " + i) { From = 1500 + (i * 3), Until = 1504 + (i * 3) });
        }

        return society;
    }
}
