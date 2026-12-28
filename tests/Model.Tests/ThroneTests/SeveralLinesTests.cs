// SeveralLinesTests.cs
//
// WHAT: several lines that claim a throne at the same time (ClaimMaker.cs,
// ClaimantLines.cs): each family that loses it goes on beside the others, whatever took the throne
// from it, and a later event can bring any of them back.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.ThroneTests;

public sealed class SeveralLinesTests
{
    private const int Oldest = 90;  // as in NoThroneTests.cs

    // Two coups; both families that lost the throne claim it for good.
    private static readonly ThroneEvent First = ThroneEvent.Of(ThroneEventKind.Coup, 1050) with { Id = "ev-1", Fate = LawfulFate.GoesOn };
    private static readonly ThroneEvent Second = ThroneEvent.Of(ThroneEventKind.Coup, 1110) with { Id = "ev-2", Fate = LawfulFate.GoesOn };

    private static ThroneEvent Brings(ThroneEventKind kind, double year, string lineId)
    {
        return ThroneEvent.Of(kind, year) with { Id = "ev-back", Taker = ThroneTaker.ClaimantLine, TakerLineId = lineId, Fate = LawfulFate.GoesOn };
    }

    private static List<ThroneSpan> Line(ThroneHistory history, string lineId)
    {
        return history.Spans.Where(span => span.LineId == lineId).ToList();
    }

    // One head after the other, without a gap.
    private static void CheckLine(List<ThroneSpan> line, double from, double until)
    {
        Assert.NotEmpty(line);
        Assert.Equal((from, until), (line[0].From, line[^1].Until));
        for (int i = 1; i < line.Count; i++)
        {
            Assert.Equal(line[i - 1].Until, line[i].From);
        }
    }

    // Nobody is in two places: two lines, or a line and the throne, in the same years.
    private static void CheckNobodyTwice(ThroneHistory history)
    {
        foreach (IGrouping<string, ThroneSpan> one in history.Spans.GroupBy(span => span.PersonId))
        {
            List<ThroneSpan> spans = one.OrderBy(span => span.From).ToList();
            for (int i = 1; i < spans.Count; i++)
            {
                Assert.True(spans[i - 1].Until <= spans[i].From, history.Preview.WholeNameOf(history.Preview.Find(one.Key)!) + " is in two places.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(ThroneMakerTests.Laws), MemberType = typeof(ThroneMakerTests))]
    public void The_families_of_two_coups_claim_it_side_by_side_to_the_end(SuccessionRule rule, SuccessionSexes sexes)
    {
        SuccessionLaw law = new SuccessionLaw { Rule = rule, Sexes = sexes };
        if (!law.StaysInFamily)
        {
            return;
        }

        for (int seed = 1; seed <= 10; seed++)
        {
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, law, First with { RulerLives = seed % 2 == 0 }, Second));
            ThroneMakerTests.CheckPeople(history, Oldest);
            CheckNobodyTwice(history);
            Assert.All(history.Outcomes, outcome => Assert.True(outcome.Worked, outcome.Words));
            List<ThroneSpan> first = Line(history, "ev-1");
            List<ThroneSpan> second = Line(history, "ev-2");
            CheckLine(first, 1050, 1300);
            CheckLine(second, 1110, 1300);

            // The law is on the side of the first one only.
            Assert.All(first, span => Assert.True(span.IsLawful));
            Assert.All(second, span => Assert.False(span.IsLawful));
            Assert.Equal(first.Count + second.Count, history.Additions.Claims.Count);
            Assert.Equal(2, history.Additions.Claims.Count(claim => claim.End == null && history.Preview.Find(claim.CharacterId)!.Death.Number > 1300));
        }
    }

    [Theory]
    [InlineData(ThroneEventKind.Coup)]
    [InlineData(ThroneEventKind.DisputedSuccession)]
    [InlineData(ThroneEventKind.Election)]
    [InlineData(ThroneEventKind.DynastyEnds)]
    [InlineData(ThroneEventKind.Interregnum)]
    [InlineData(ThroneEventKind.NoThrone)]
    public void Any_event_can_bring_a_line_back_while_the_others_go_on(ThroneEventKind kind)
    {
        for (int seed = 1; seed <= 24; seed++)
        {
            string back = seed % 2 == 0 ? "ev-1" : "ev-2";
            string other = seed % 2 == 0 ? "ev-2" : "ev-1";
            ThroneEvent brings = Brings(kind, 1180, back);
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, null, First, Second, brings));
            ThroneMakerTests.CheckPeople(history, Oldest);
            CheckNobodyTwice(history);
            Assert.All(history.Outcomes, outcome => Assert.True(outcome.Worked, outcome.Words));
            List<ThroneSpan> line = Line(history, back);
            CheckLine(line, back == "ev-1" ? 1050 : 1110, brings.TakenFrom);
            Assert.Equal(line[^1].PersonId, history.Spans.First(span => span.Rules && span.From == brings.TakenFrom).PersonId);
            CheckLine(Line(history, other), other == "ev-1" ? 1050 : 1110, 1300);
            List<ThroneSpan> ousted = Line(history, "ev-back");
            if (kind == ThroneEventKind.DynastyEnds)
            {
                Assert.Empty(ousted);  // nobody of them is left
                continue;
            }

            CheckLine(ousted, 1180, 1300);
            Assert.All(ousted, span => Assert.False(span.IsLawful));
        }
    }

    [Fact]
    public void Five_lines_can_claim_it_at_once()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneEvent[] events = new[]
            {
                First,
                Second,
                ThroneEvent.Of(ThroneEventKind.DisputedSuccession, 1150) with { Id = "ev-3", Fate = LawfulFate.GoesOn },
                ThroneEvent.Of(ThroneEventKind.Election, 1190) with { Id = "ev-4", Taker = ThroneTaker.NewDynasty, Fate = LawfulFate.GoesOn },
                ThroneEvent.Of(ThroneEventKind.NoThrone, 1230) with { Id = "ev-5", EmptyUntil = null },
            };
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, null, events));
            ThroneMakerTests.CheckPeople(history, Oldest);
            CheckNobodyTwice(history);
            foreach (ThroneEvent one in events)
            {
                CheckLine(Line(history, one.Id), one.Year, 1300);
            }

            Assert.All(history.Outcomes, outcome => Assert.True(outcome.Worked, outcome.Words));
        }
    }

    [Theory]
    [InlineData(LawfulFate.GoesOn)]
    [InlineData(LawfulFate.DiesOut)]
    [InlineData(LawfulFate.Accepts)]
    public void The_family_that_rules_when_a_line_returns_may_claim_it_in_its_turn(LawfulFate fate)
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, null, First with { Fate = LawfulFate.Returns, FateYear = 1140, RulersFate = fate }));
            ThroneMakerTests.CheckPeople(history, Oldest);
            CheckNobodyTwice(history);
            List<ThroneSpan> later = history.Spans.Where(span => !span.Rules && span.From >= 1140).ToList();
            string words = Assert.Single(history.Outcomes).Words;
            if (fate == LawfulFate.Accepts)
            {
                Assert.Empty(later);
                continue;
            }

            Assert.Contains("From 1140 on, ", words);
            CheckLine(later, 1140, fate == LawfulFate.GoesOn ? 1300 : later[^1].Until);
            Assert.All(later, span => Assert.False(span.IsLawful));
        }
    }

    [Fact]
    public void The_family_that_had_to_leave_can_be_brought_back()
    {
        ThroneEvent returns = First with { Fate = LawfulFate.Returns, FateYear = 1140, RulersFate = LawfulFate.GoesOn };
        ThroneEvent back = Brings(ThroneEventKind.Coup, 1200, "ev-1/rulers");
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneRequest request = ThroneMakerTests.Ask(seed, null, returns, back);
            Assert.Equal("ev-1/rulers", Assert.Single(ClaimantLines.For(request, back)).Id);
            ThroneHistory history = ThroneMakerTests.Make(request);
            CheckNobodyTwice(history);
            CheckLine(Line(history, "ev-1/rulers"), 1140, 1200);
            Assert.Equal(Line(history, "ev-1/rulers")[^1].PersonId, history.Spans.First(span => span.Rules && span.From == 1200).PersonId);
            CheckLine(Line(history, "ev-back"), 1200, 1300);
        }
    }

    // An occupation whose line does not exist brings the last family back; a later event cannot bring that family back again.
    [Fact]
    public void A_line_that_is_missing_never_leaves_two_rulers()
    {
        int missing = 0;
        for (int seed = 1; seed <= 60; seed++)
        {
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, null,
                ThroneEvent.Of(ThroneEventKind.DaughterInherits, 1090) with { Id = "ev-1", Fate = LawfulFate.GoesOn },
                Brings(ThroneEventKind.NoThrone, 1130, "ev-1") with { Id = "ev-2", EmptyUntil = 1150 },
                Brings(ThroneEventKind.Coup, 1220, "ev-2")));
            CheckNobodyTwice(history);
            CheckLine(history.Spans.Where(span => span.Rules && span.From < 1130).ToList(), 1000, 1130);
            CheckLine(history.Spans.Where(span => span.Rules && span.From >= 1130).ToList(), 1150, 1300);
            missing += history.Spans.Any(span => span.LineId == "ev-1") ? 0 : 1;
        }

        Assert.True(missing > 0);
    }

    // A son overthrows his father: the throne stays with the son's own family, and never goes to the father's other children.
    [Fact]
    public void The_family_of_the_overthrown_king_does_not_inherit_from_the_usurper()
    {
        foreach (SuccessionRule rule in new[] { SuccessionRule.EldestChild, SuccessionRule.BrothersFirst, SuccessionRule.EldestOfDynasty, SuccessionRule.ElectedFromDynasty })
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                ThroneEvent coup = First with { Taker = ThroneTaker.Relative, RulerLives = true };
                ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, new SuccessionLaw { Rule = rule }, coup));
                string king = Line(history, "ev-1")[0].PersonId;
                string usurper = history.Spans.First(span => span.Rules && span.From == 1050).PersonId;
                foreach (ThroneSpan later in history.Spans.Where(span => span.Rules && span.From > 1050))
                {
                    HashSet<string> before = Kinship.AncestorsOf(history.Preview, later.PersonId, int.MaxValue).Keys.ToHashSet();
                    Assert.True(!before.Contains(king) || before.Contains(usurper), rule + ", seed " + seed);
                }
            }
        }
    }

    [Fact]
    public void The_line_that_lost_it_first_returns_at_first()
    {
        ThroneEvent occupation = ThroneEvent.Of(ThroneEventKind.NoThrone, 1180) with { Id = "ev-3" };
        ThroneRequest request = ThroneMakerTests.Ask(1, null, Second, First);
        Assert.Equal(new[] { "ev-1", "ev-2" }, ClaimantLines.For(request, occupation).Select(one => one.Id));
        ThroneEvent usual = ClaimantLines.WithUsualReturn(request, occupation);
        Assert.Equal((ThroneTaker.ClaimantLine, "ev-1"), (usual.Taker, usual.TakerLineId));

        // Without another line, the family that ruled last.
        Assert.Equal(occupation, ClaimantLines.WithUsualReturn(ThroneMakerTests.Ask(1, null, First with { Fate = LawfulFate.Accepts }), occupation));
        Assert.Equal(occupation with { EmptyUntil = null }, ClaimantLines.WithUsualReturn(request, occupation with { EmptyUntil = null }));
    }

    [Fact]
    public void What_a_line_cannot_do_is_said()
    {
        static string? Said(ThroneEvent one, params ThroneEvent[] others)
        {
            return ThroneCheck.Problem(ThroneMakerTests.Ask(1, null, others.Append(one).ToArray()), one);
        }

        ThroneEvent back = Brings(ThroneEventKind.Coup, 1180, "ev-1");
        Assert.Null(Said(back, First));
        Assert.Null(Said(back, First with { Fate = LawfulFate.DiesOut }));
        Assert.Equal("Choose which line takes the throne.", Said(back, Second));
        Assert.Equal("Choose which line takes the throne.", Said(back with { TakerLineId = null }, First));
        Assert.Equal("This line claims the throne only from 1200 on.", Said(back, First with { Year = 1200 }));
        Assert.StartsWith("Nobody claims the throne after the event of 1050", Said(back, First with { Fate = LawfulFate.Accepts }));
        Assert.StartsWith("This line returns by itself already", Said(back, First with { Fate = LawfulFate.Returns, FateYear = 1100 }));
        Assert.StartsWith("This line gives up in 1180", Said(back, First with { Fate = LawfulFate.GivesUp, FateYear = 1180 }));
        Assert.Null(Said(back, First with { Fate = LawfulFate.GivesUp, FateYear = 1181 }));
        Assert.Equal("This line takes the throne in 1150 already.", Said(back, First, back with { Id = "ev-x", Year = 1150 }));
        Assert.StartsWith("The event of 1050, which this line comes from", Said(back, First, ThroneEvent.Of(ThroneEventKind.SuddenDeath, 1050)));

        // The family that had to leave when a line returned.
        ThroneEvent rulers = back with { TakerLineId = "ev-1/rulers" };
        ThroneEvent returns = First with { Fate = LawfulFate.Returns, FateYear = 1100, RulersFate = LawfulFate.GoesOn };
        Assert.Null(Said(rulers, returns));
        Assert.StartsWith("Nobody claims the throne after the event of 1050", Said(rulers, returns with { RulersFate = LawfulFate.Accepts }));
        Assert.StartsWith("Nobody claims the throne after the event of 1050", Said(rulers, returns with { Fate = LawfulFate.DiesOut }));
        Assert.StartsWith("The event of 1050 needs the year of the return", Said(rulers, returns with { FateYear = null }));
        Assert.StartsWith("This line claims the throne only from 1200 on.", Said(rulers, returns with { FateYear = 1200 }));

        // A refused event takes the line from nobody, and its years without a ruler do not count.
        ThroneEvent twice = back with { Id = "ev-x", Year = 1150 };
        Assert.Null(Said(back, First, twice, ThroneEvent.Of(ThroneEventKind.SuddenDeath, 1150)));
        ThroneEvent never = Brings(ThroneEventKind.NoThrone, 1110, "ev-1") with { EmptyUntil = 1160 };
        Assert.Null(Said(ThroneEvent.Of(ThroneEventKind.SuddenDeath, 1140), First, ThroneEvent.Of(ThroneEventKind.SuddenDeath, 1050), never));

        // Two events that name each other: said, not asked for ever.
        ThroneEvent other = Brings(ThroneEventKind.Coup, 1100, "ev-back") with { Id = "ev-1" };
        Assert.StartsWith("This line claims the throne only from 1180 on.", Said(other, back));
        Assert.NotNull(Said(back, other));

        // Without an end, the answer does not count.
        Assert.Null(Said(Brings(ThroneEventKind.NoThrone, 1180, "nothing") with { EmptyUntil = null }));
    }

    [Fact]
    public void A_line_that_nobody_continues_is_said_and_the_history_goes_on()
    {
        // The law always brings a stranger: no family stands behind the king who was killed.
        SuccessionLaw law = new SuccessionLaw { Rule = SuccessionRule.Stranger };
        ThroneEvent back = Brings(ThroneEventKind.NoThrone, 1180, "ev-1");
        for (int seed = 1; seed <= 10; seed++)
        {
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, law, First, back));
            Assert.Equal(1300, history.Spans.Where(span => span.Rules).Max(span => span.Until));
            Assert.Equal(back.TakenFrom, history.Spans.Where(span => span.Rules && span.From >= 1180).Min(span => span.From));
        }
    }

    [Fact]
    public void Suggested_events_bring_lines_back_and_can_all_happen()
    {
        int brought = 0;
        for (int seed = 1; seed <= 200; seed++)
        {
            ThroneRequest request = ThroneMakerTests.Ask(seed, null);
            List<ThroneEvent> events = EventSuggester.Suggest(request, 6, new SeededRandom(seed));
            ThroneRequest with = request with { Plan = request.Plan with { Events = events } };
            Assert.All(events, one => Assert.Null(ThroneCheck.Problem(with, one)));
            brought += events.Count(one => one.GoesToClaimants);
        }

        Assert.InRange(brought, 5, 200);
    }
}
