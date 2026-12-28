// NoThroneTests.cs
//
// WHAT: the event "Occupation, republic" of a throne (EventMakerNoThrone.cs): nobody rules
// while it lasts, the lawful line claims the throne without a gap, and its
// head rules when it ends. Without an end, the throne stays empty.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.ThroneTests;

public sealed class NoThroneTests
{
    // A ruler who loses the throne lives on for some years, even when they are already old (HeadLife.cs).
    private const int Oldest = 90;

    private static ThroneEvent Occupation(double year, double? end)
    {
        return ThroneEvent.Of(ThroneEventKind.NoThrone, year) with { EmptyUntil = end };
    }

    private static List<ThroneSpan> Reigns(ThroneHistory history)
    {
        return history.Spans.Where(span => span.Rules).ToList();
    }

    private static List<ThroneSpan> Claimed(ThroneHistory history)
    {
        return history.Spans.Where(span => !span.Rules).ToList();
    }

    // One claimant after the other, without a gap, all with the law on their side.
    private static void CheckClaims(List<ThroneSpan> claims, double from, double until)
    {
        Assert.Equal(from, claims[0].From);
        Assert.Equal(until, claims[^1].Until);
        Assert.All(claims, claim => Assert.True(claim.IsLawful));
        for (int i = 1; i < claims.Count; i++)
        {
            Assert.Equal(claims[i - 1].Until, claims[i].From);
        }
    }

    [Theory]
    [MemberData(nameof(ThroneMakerTests.Laws), MemberType = typeof(ThroneMakerTests))]
    public void The_lawful_line_claims_the_throne_and_comes_back(SuccessionRule rule, SuccessionSexes sexes)
    {
        SuccessionLaw law = new SuccessionLaw { Rule = rule, Sexes = sexes };
        for (int seed = 1; seed <= 6; seed++)
        {
            ThroneEvent occupation = Occupation(1100, 1180) with { RulerLives = seed % 2 == 0 };
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, law, occupation, ThroneEvent.Of(ThroneEventKind.SuddenDeath, 1230)));
            ThroneMakerTests.CheckPeople(history, Oldest);
            Assert.All(history.Outcomes, outcome => Assert.True(outcome.Worked, outcome.Words));
            List<ThroneSpan> reigns = Reigns(history);
            Assert.DoesNotContain(reigns, reign => reign.From < 1180 && reign.Until > 1100);
            ThroneSpan last = reigns.Last(reign => reign.Until <= 1100);
            ThroneSpan back = reigns.First(reign => reign.From >= 1180);
            Assert.Equal((1100d, 1180d, 1300d), (last.Until, back.From, reigns[^1].Until));
            Assert.Equal(seed % 2 != 0, history.Preview.Find(last.PersonId)!.Death.Number == 1100);

            List<ThroneSpan> claims = Claimed(history);
            if (!law.FollowsBlood && !law.FollowsDynasty)
            {
                Assert.Empty(claims);  // this law keeps the throne in no family
                continue;
            }

            CheckClaims(claims, 1100, 1180);
            Assert.Equal(claims[^1].PersonId, back.PersonId);
            Assert.Equal(seed % 2 == 0, claims[0].PersonId == last.PersonId);
            Assert.Equal(claims.Count, history.Additions.Claims.Count);
        }
    }

    [Theory]
    [InlineData(LawfulFate.GoesOn, null, 1300d)]
    [InlineData(LawfulFate.GivesUp, 1250d, 1250d)]
    [InlineData(LawfulFate.DiesOut, 1260d, 1260d)]
    [InlineData(LawfulFate.Accepts, null, null)]
    public void Without_an_end_nobody_rules_any_more(LawfulFate fate, double? fateYear, double? claimedUntil)
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneEvent occupation = Occupation(1200, null) with { Fate = fate, FateYear = fateYear };
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, null, ThroneEvent.Of(ThroneEventKind.ChildRuler, 1100), occupation));
            ThroneMakerTests.CheckPeople(history, Oldest);
            Assert.Equal(1200, Reigns(history)[^1].Until);
            Assert.Contains("there is no ruler any more", history.Outcomes[^1].Words);
            List<ThroneSpan> claims = Claimed(history);
            if (claimedUntil == null)
            {
                Assert.Empty(claims);
                continue;
            }

            CheckClaims(claims, 1200, claimedUntil.Value);
            Claim last = history.Additions.Claims[^1];
            Assert.Equal(fate == LawfulFate.GivesUp ? fateYear : null, last.End);
            Assert.Equal(fate == LawfulFate.DiesOut, history.Preview.Find(last.CharacterId)!.Death.Number <= claimedUntil);
        }
    }

    [Fact]
    public void Two_occupations_and_an_earlier_coup_live_together()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, null,
                ThroneEvent.Of(ThroneEventKind.Coup, 1050) with { Fate = LawfulFate.Returns, FateYear = 1200 }, Occupation(1100, 1130), Occupation(1250, 1280)));
            ThroneMakerTests.CheckPeople(history, Oldest);
            Assert.Equal(3, history.Outcomes.Count);
            Assert.Equal(new[] { 1130d, 1200d, 1280d }, Reigns(history).Select(reign => reign.From).Where(year => year is 1130 or 1200 or 1280));
        }
    }

    [Fact]
    public void What_cannot_be_is_said()
    {
        static string? Said(ThroneEvent one, params ThroneEvent[] others)
        {
            return ThroneCheck.Problem(ThroneMakerTests.Ask(1, null, others.Append(one).ToArray()), one);
        }

        Assert.Null(Said(Occupation(1100, 1150)));
        Assert.Null(Said(Occupation(1100, null)));
        foreach (double end in new[] { 1100, 1300, double.NaN })
        {
            Assert.StartsWith("The heir must return after 1100 and before 1300.", Said(Occupation(1100, end)));
        }

        ThroneEvent death = ThroneEvent.Of(ThroneEventKind.SuddenDeath, 1120);
        Assert.Equal("Nobody rules from 1100 to 1150.", Said(death, Occupation(1100, 1150)));
        Assert.Equal("There is no ruler after 1100: Occupation has no end.", Said(death, Occupation(1100, null)));
        ThroneEvent coup = ThroneEvent.Of(ThroneEventKind.Coup, 1050) with { Fate = LawfulFate.Returns, FateYear = 1120 };
        Assert.Equal("The throne is empty in 1120: the return needs another year.", Said(coup, Occupation(1100, null)));
        Assert.StartsWith("The lawful line gives up in a year after 1100", Said(Occupation(1100, null) with { Fate = LawfulFate.GivesUp }));
        Assert.StartsWith("The interregnum must end", Said(ThroneEvent.Of(ThroneEventKind.Interregnum, 1100) with { EmptyUntil = double.NaN }));
    }

    [Theory]
    [InlineData(NoThroneReason.Occupation, "", "Occupation", "The state is occupied: ")]
    [InlineData(NoThroneReason.Republic, "", "Republic", "The state becomes a republic: ")]
    [InlineData(NoThroneReason.Other, "Council of elders", "Council of elders", "Council of elders: ")]
    [InlineData(NoThroneReason.Other, " ", "No ruler", "No ruler: ")]
    public void The_reason_changes_the_words_only(NoThroneReason reason, string typed, string band, string story)
    {
        ThroneEvent one = Occupation(1100, 1180) with { Reason = reason, ReasonName = typed };
        Assert.Equal(band, EventWords.InsteadOfThrone(one));
        ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(3, null, one));
        Assert.StartsWith(story, Assert.Single(history.Outcomes).Words);
        Assert.Equal(Claimed(ThroneMakerTests.Make(ThroneMakerTests.Ask(3, null, Occupation(1100, 1180)))).Select(claim => claim.Until), Claimed(history).Select(claim => claim.Until));
    }

    [Fact]
    public void Suggested_occupations_end_and_can_happen()
    {
        int found = 0;
        for (int seed = 1; seed <= 60; seed++)
        {
            ThroneRequest request = ThroneMakerTests.Ask(seed, null);
            foreach (ThroneEvent one in EventSuggester.Suggest(request, 4, new SeededRandom(seed)).Where(one => one.Kind == ThroneEventKind.NoThrone))
            {
                found++;
                Assert.InRange(one.EmptyUntil!.Value, one.Year + 1, 1299);
            }
        }

        Assert.InRange(found, 5, 60);
    }
}
