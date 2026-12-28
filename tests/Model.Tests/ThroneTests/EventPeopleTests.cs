// EventPeopleTests.cs
//
// WHAT: an event always gets the people it needs: a brother who claims the throne
// when a daughter inherits, a brother who inherits from a king of seven years.
//
// WHY: the user enters events and never has to think of the people. The first history here is
// a real one that failed for every seed until 0.104.0 ("Nobody was left to claim the throne").

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.ThroneTests;

public sealed class EventPeopleTests
{
    // From 1257 to 2000: the events of the project owner's history.
    private static ThroneRequest OwnersHistory(long seed, SuccessionLaw law)
    {
        ThroneRequest request = ThroneMakerTests.Ask(seed, law,
            ThroneEvent.Of(ThroneEventKind.SuddenDeath, 1354),
            ThroneEvent.Of(ThroneEventKind.Coup, 1477) with { Taker = ThroneTaker.Relative, RulerLives = true, Fate = LawfulFate.Accepts },
            ThroneEvent.Of(ThroneEventKind.Interregnum, 1497) with { EmptyUntil = 1500, Taker = ThroneTaker.LawfulHeir },
            ThroneEvent.Of(ThroneEventKind.DaughterInherits, 1572) with { Id = "ev-1", Fate = LawfulFate.Returns, FateYear = 1651, RulersFate = LawfulFate.GoesOn });
        return request with { Plan = request.Plan with { From = 1257, Until = 2000 } };
    }

    [Theory]
    [InlineData(SuccessionRule.EldestChild, SuccessionSexes.MenFirst)]
    [InlineData(SuccessionRule.EldestChild, SuccessionSexes.MenOnly)]
    [InlineData(SuccessionRule.EldestChild, SuccessionSexes.Alike)]
    [InlineData(SuccessionRule.YoungestChild, SuccessionSexes.MenFirst)]
    [InlineData(SuccessionRule.ClosestRelative, SuccessionSexes.MenFirst)]
    [InlineData(SuccessionRule.BrothersFirst, SuccessionSexes.MenFirst)]
    [InlineData(SuccessionRule.EldestOfDynasty, SuccessionSexes.MenOnly)]
    [InlineData(SuccessionRule.EldestChild, SuccessionSexes.WomenFirst)]
    public void A_daughter_always_has_a_rival_whose_family_returns(SuccessionRule rule, SuccessionSexes sexes)
    {
        for (int seed = 1; seed <= 12; seed++)
        {
            SuccessionLaw law = new SuccessionLaw { Rule = rule, Sexes = sexes };
            ThroneHistory history = ThroneMakerTests.Make(OwnersHistory(seed, law));
            Assert.All(history.Outcomes, outcome => Assert.True(outcome.Worked, "Seed " + seed + ": " + outcome.Words));

            List<ThroneSpan> rivals = history.Spans.Where(span => span.LineId == "ev-1").OrderBy(span => span.From).ToList();
            Assert.Equal(1572, rivals[0].From);
            Assert.Equal(1651, rivals[^1].Until);
            Assert.Equal(rivals[^1].PersonId, history.Spans.First(span => span.Rules && span.From == 1651).PersonId);

            // From then on the daughter's family claims the throne in its turn, to the last year.
            Assert.Equal(2000, history.Spans.Where(span => span.LineId == "ev-1/rulers").Max(span => span.Until));
            ThroneMakerTests.CheckPeople(history, 90);
        }
    }

    // Under laws that keep the throne in no family, a line exists all the same when a later event brings it back.
    [Theory]
    [InlineData(SuccessionRule.Stranger)]
    [InlineData(SuccessionRule.ElectedFromEveryone)]
    public void A_line_that_a_later_event_brings_back_always_exists(SuccessionRule rule)
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, new SuccessionLaw { Rule = rule },
                ThroneEvent.Of(ThroneEventKind.Coup, 1050) with { Id = "ev-1", Taker = ThroneTaker.Relative, Fate = LawfulFate.GoesOn },
                ThroneEvent.Of(ThroneEventKind.NoThrone, 1120) with { Id = "ev-2", EmptyUntil = 1150, RulerLives = seed % 2 == 0, Taker = ThroneTaker.ClaimantLine, TakerLineId = "ev-1", Fate = LawfulFate.GoesOn },
                ThroneEvent.Of(ThroneEventKind.Coup, 1220) with { Id = "ev-3", Taker = ThroneTaker.ClaimantLine, TakerLineId = "ev-2" }));
            Assert.Equal(3, history.Outcomes.Count);
            Assert.All(history.Outcomes, outcome => Assert.True(outcome.Worked, "Seed " + seed + ": " + outcome.Words));
        }
    }

    // Where only men inherit, the brother who had to be made is the lawful heir, and the claim says so.
    [Fact]
    public void The_law_is_on_the_side_of_a_brother_where_only_men_inherit()
    {
        for (int seed = 1; seed <= 12; seed++)
        {
            ThroneHistory history = ThroneMakerTests.Make(OwnersHistory(seed, new SuccessionLaw { Sexes = SuccessionSexes.MenOnly }));
            ThroneSpan first = history.Spans.Where(span => span.LineId == "ev-1").OrderBy(span => span.From).First();
            Character rival = history.Preview.Find(first.PersonId)!;
            Assert.Equal(Sex.Male, rival.Sex);
            if (rival.FatherId != null)
            {
                Assert.True(first.IsLawful, "Seed " + seed);
            }
        }
    }

    // A king of seven cannot have a child of his own: his little brother or sister inherits.
    [Fact]
    public void Someone_inherits_from_a_ruler_who_is_a_child_too()
    {
        int missed = 0;
        for (int seed = 1; seed <= 40; seed++)
        {
            ThroneHistory history = ThroneMakerTests.Make(ThroneMakerTests.Ask(seed, null,
                ThroneEvent.Of(ThroneEventKind.ChildRuler, 1100) with { HeirAge = 7 },
                ThroneEvent.Of(ThroneEventKind.ChildRuler, 1104) with { HeirAge = 5 },
                ThroneEvent.Of(ThroneEventKind.ChildRuler, 1200) with { HeirAge = 7 },
                ThroneEvent.Of(ThroneEventKind.DaughterInherits, 1206)));
            missed += history.Outcomes.Count(outcome => !outcome.Worked);
            ThroneMakerTests.CheckPeople(history, 90);
        }

        Assert.True(missed <= 2, missed + " of 160 events failed");
    }

    // The ruler joins the dynasty that has the name typed, instead of a second one with the same name.
    [Fact]
    public void A_typed_name_that_exists_makes_no_second_dynasty()
    {
        Lineage known = new Lineage("ln-1", "Valmere", new MapColour(10, 20, 30)) { Label = "House" };
        foreach (string typed in new[] { "Valmere", "house valmere" })
        {
            ThroneRequest request = ThroneMakerTests.Ask(1, null);
            request = request with { Book = request.Book.WithLineage(known), Plan = request.Plan with { FirstDynastyName = typed } };
            ThroneHistory history = ThroneMakerTests.Make(request);
            Assert.Equal("ln-1", history.Preview.Find(history.Spans[0].PersonId)!.LineageId);
            Assert.Contains(history.Notes, note => note.Contains("House Valmere exists already", StringComparison.Ordinal));

            // Founded after the first ruler: another dynasty is meant.
            Lineage later = known with { Founded = new CharacterDate(1200, "") };
            history = ThroneMakerTests.Make(request with { Book = ThroneMakerTests.Ask(1, null).Book.WithLineage(later) });
            Assert.NotEqual("ln-1", history.Preview.Find(history.Spans[0].PersonId)!.LineageId);
        }
    }
    // The members of that dynasty are in line: the eldest of them inherits, as "Next holder" says.
    [Fact]
    public void The_members_of_the_dynasty_joined_are_in_line()
    {
        Lineage known = new Lineage("ln-1", "Valmere", new MapColour(10, 20, 30));
        SuccessionLaw law = new SuccessionLaw { Rule = SuccessionRule.EldestOfDynasty };
        for (int seed = 1; seed <= 10; seed++)
        {
            ThroneRequest request = ThroneMakerTests.Ask(seed, law);
            Character member = new Character("ch-old", "Oswin") { Sex = Sex.Male, LineageId = "ln-1", Birth = new CharacterDate(990, ""), Death = new CharacterDate(1060, "") };
            request = request with { Book = request.Book.WithLineage(known).WithAdded(member), Plan = request.Plan with { FirstDynastyName = "Valmere" } };
            ThroneHistory history = ThroneMakerTests.Make(request);
            ThroneMakerTests.CheckCalmSuccessions(history, history.Spans.Where(span => span.Rules).ToList(), law);
        }
    }

    // The dynasty that rules cannot be the new one that takes its place.
    [Fact]
    public void The_name_of_the_dynasty_that_ends_is_not_used_again()
    {
        ThroneRequest request = ThroneMakerTests.Ask(1, null, ThroneEvent.Of(ThroneEventKind.DynastyEnds, 1100) with { Taker = ThroneTaker.NewDynasty, NewDynastyName = "Valmere" });
        ThroneHistory history = ThroneMakerTests.Make(request with { Plan = request.Plan with { FirstDynastyName = "Valmere" } });
        string? first = history.Preview.Find(history.Spans[0].PersonId)!.LineageId;
        Assert.NotEqual(first, history.Preview.Find(history.Spans.First(span => span.From == 1100).PersonId)!.LineageId);
        Assert.Single(history.Preview.Lineages, lineage => lineage.Name == "Valmere");
    }
}
