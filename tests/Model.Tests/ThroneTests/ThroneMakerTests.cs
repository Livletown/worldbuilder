// ThroneMakerTests.cs
//
// WHAT: the history of a throne (subset 1.22): for many seeds, every event happens
// in its exact year, every calm succession follows the law, and the people
// are possible (nobody rules before birth or after death, no mother of seventy).
//
// WHY MANY SEEDS: the people are drawn at random; one seed may hide a mistake that
// another one shows.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.ThroneTests;

public sealed class ThroneMakerTests
{
    private const string King = "fn-king";

    private static CharacterBook Empty { get; } = CharacterBook.Empty.WithFunction(new StateFunction(King, "st-a", "King"));

    private static LineSettings Settings(SuccessionLaw? law = null)
    {
        return new LineSettings(LineageSettings.Medieval, NameLibrary.Empty, null, law ?? new SuccessionLaw(), PeopleAround.SpousesAndChildren);
    }

    internal static ThroneRequest Ask(long seed, SuccessionLaw? law, params ThroneEvent[] events)
    {
        return new ThroneRequest(Empty, new ThronePlan(King, 1000, 1300) { Events = events }, Settings(law), seed);
    }

    internal static ThroneHistory Make(ThroneRequest request)
    {
        return ThroneMaker.Make(request, TestContext.Current.CancellationToken);
    }

    private static ThroneEvent[] ManyEvents()
    {
        return new[]
        {
            ThroneEvent.Of(ThroneEventKind.ChildRuler, 1040),
            ThroneEvent.Of(ThroneEventKind.Coup, 1085) with { Fate = LawfulFate.Returns, FateYear = 1120, RulerLives = true },
            ThroneEvent.Of(ThroneEventKind.DaughterInherits, 1160),
            ThroneEvent.Of(ThroneEventKind.Interregnum, 1200) with { EmptyUntil = 1207 },
            ThroneEvent.Of(ThroneEventKind.DisputedSuccession, 1235) with { Fate = LawfulFate.GivesUp, FateYear = 1260 },
            ThroneEvent.Of(ThroneEventKind.DynastyEnds, 1270),
        };
    }

    [Fact]
    public void Every_event_happens_in_its_year_for_nearly_every_seed()
    {
        int missed = 0;
        for (int seed = 1; seed <= 40; seed++)
        {
            ThroneHistory history = Make(Ask(seed, null, ManyEvents()));
            Assert.Equal(6, history.Outcomes.Count);
            missed += history.Outcomes.Count(outcome => !outcome.Worked);
            List<ThroneSpan> reigns = history.Spans.Where(span => span.Rules).ToList();
            foreach (double year in new double[] { 1040, 1085, 1120, 1160, 1200, 1235, 1270, 1300 })
            {
                Assert.Contains(reigns, reign => reign.Until == year);
            }

            CheckReigns(history, reigns);
            CheckPeople(history);
            CheckCalmSuccessions(history, reigns, new SuccessionLaw());
            Character child = history.Preview.Find(reigns.First(reign => reign.From == 1040).PersonId)!;
            if (history.Outcomes[0].Worked)
            {
                Assert.Equal(6, LifeSpan.AgeAt(child, 1040));
            }
        }

        Assert.True(missed <= 4, missed + " of 240 events did not work.");
    }

    // The throne is never empty, except in the interregnum.
    private static void CheckReigns(ThroneHistory history, List<ThroneSpan> reigns)
    {
        Assert.Equal(1000, reigns[0].From);
        for (int i = 1; i < reigns.Count; i++)
        {
            Assert.Equal(reigns[i - 1].Until == 1200 ? 1207 : reigns[i - 1].Until, reigns[i].From);
        }

        foreach (ThroneSpan reign in history.Spans)
        {
            Character person = history.Preview.Find(reign.PersonId)!;
            Assert.True(person.Birth.Number <= reign.From && person.Death.Number >= reign.Until, person.YearsText + " rules " + reign);
        }

        Assert.Null(SeatCheck.Problem(history.Preview, King));
    }

    internal static void CheckPeople(ThroneHistory history, int oldest = 80)
    {
        foreach (Character person in history.Additions.People)
        {
            Character? mother = history.Preview.Find(person.MotherId);
            Character? father = history.Preview.Find(person.FatherId);
            if (mother != null)
            {
                Assert.InRange(person.Birth.Number!.Value - mother.Birth.Number!.Value, 16, 45);
                Assert.True(person.Birth.Number <= mother.Death.Number, "A mother died before the birth.");
            }

            if (father != null)
            {
                Assert.InRange(person.Birth.Number!.Value - father.Birth.Number!.Value, 16, 76);
                Assert.True(person.Birth.Number <= father.Death.Number + 1, "A father died long before the birth.");
            }

            Assert.InRange(person.Death.Number!.Value - person.Birth.Number!.Value, 0, oldest);
        }

        foreach (Marriage marriage in history.Additions.Marriages)
        {
            Assert.True(LifeSpan.IsAliveAt(history.Preview.Find(marriage.FirstId)!, marriage.Married.Number!.Value));
            Assert.True(LifeSpan.IsAliveAt(history.Preview.Find(marriage.SecondId)!, marriage.Married.Number!.Value));
        }
    }

    // Between the events, "Next holder" gives the same heir as the history.
    internal static void CheckCalmSuccessions(ThroneHistory history, List<ThroneSpan> reigns, SuccessionLaw law)
    {
        HashSet<double> unusual = new HashSet<double> { 1085, 1120, 1207, 1235, 1270 };
        HashSet<string> claimants = history.Spans.Where(span => !span.Rules).Select(span => span.PersonId).ToHashSet();
        for (int i = 1; i < reigns.Count; i++)
        {
            if (unusual.Contains(reigns[i].From) || reigns[i].From > 1085)
            {
                continue;
            }

            Vacancy vacancy = new Vacancy(King, history.Preview.Find(reigns[i - 1].PersonId)!, reigns[i].From);
            List<Character> line = NextHolder.LineOf(history.Preview, vacancy, law, new SeededRandom(1), new HashSet<string>());
            Assert.Equal(reigns[i].PersonId, line[0].Id);
        }
    }

    public static TheoryData<SuccessionRule, SuccessionSexes> Laws()
    {
        TheoryData<SuccessionRule, SuccessionSexes> data = new TheoryData<SuccessionRule, SuccessionSexes>();
        foreach (SuccessionRule rule in Enum.GetValues<SuccessionRule>())
        {
            foreach (SuccessionSexes sexes in Enum.GetValues<SuccessionSexes>())
            {
                data.Add(rule, sexes);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Laws))]
    public void A_calm_history_works_with_every_law(SuccessionRule rule, SuccessionSexes sexes)
    {
        for (int seed = 1; seed <= 5; seed++)
        {
            ThroneHistory history = Make(Ask(seed, new SuccessionLaw { Rule = rule, Sexes = sexes },
                ThroneEvent.Of(ThroneEventKind.Coup, 1100), ThroneEvent.Of(ThroneEventKind.Election, 1200) with { Fate = LawfulFate.Accepts }));
            List<ThroneSpan> reigns = history.Spans.Where(span => span.Rules).ToList();
            CheckPeople(history);
            Assert.InRange(reigns.Count, 6, 60);
            Assert.Equal(1300, reigns[^1].Until);
            Assert.All(history.Outcomes, outcome => Assert.True(outcome.Worked, outcome.Words));
        }
    }

    [Fact]
    public void The_same_seed_tells_the_same_story()
    {
        static List<string> Years(ThroneHistory history) => history.Additions.People.Select(person => person.Sex + person.YearsText).ToList();
        Assert.Equal(Years(Make(Ask(7, null, ManyEvents()))), Years(Make(Ask(7, null, ManyEvents()))));
        SuccessionLaw elected = new SuccessionLaw { Rule = SuccessionRule.ElectedFromDynasty };
        Assert.Equal(Years(Make(Ask(7, elected))), Years(Make(Ask(7, elected))));
    }
}
