// HistoryRulesTests.cs
//
// WHAT: mistakes found while the generators were reviewed, each kept as a test:
// ruling and claiming at once, houses that outlive their last year, a second spouse
// beside a living one, and years that are not numbers.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.Relatives;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.MainLineTests;

public sealed class HistoryRulesTests
{
    private const string King = "fn-king";

    private static readonly SpouseChoices AlwaysDynasty = new SpouseChoices { Percent = 100 };

    private static CharacterBook Throneless { get; } = CharacterBook.Empty.WithFunction(new StateFunction(King, "st-a", "King") { IsHeadOfState = true });

    private static ThroneHistory Make(ThronePlan plan, LineSettings settings, long seed)
    {
        return ThroneMaker.Make(new ThroneRequest(Throneless, plan, settings, seed), TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Nobody_rules_and_claims_at_the_same_time()
    {
        ThroneEvent[] events =
        {
            ThroneEvent.Of(ThroneEventKind.Coup, 1050) with { RulerLives = true, Fate = LawfulFate.Returns, FateYear = 1100 },
            ThroneEvent.Of(ThroneEventKind.DisputedSuccession, 1080) with { Fate = LawfulFate.Returns, FateYear = 1130 },
            ThroneEvent.Of(ThroneEventKind.Coup, 1115) with { Fate = LawfulFate.DiesOut },
            ThroneEvent.Of(ThroneEventKind.Election, 1160) with { Fate = LawfulFate.Returns, FateYear = 1190 },
        };
        for (int seed = 1; seed <= 40; seed++)
        {
            ThroneHistory history = Make(new ThronePlan(King, 1000, 1250) { Events = events }, HistoryRules.Settings(AlwaysDynasty), seed);
            HistoryRules.CheckMarriages(history.Preview, history.Additions);
            foreach (ThroneSpan claim in history.Spans.Where(span => !span.Rules))
            {
                Assert.DoesNotContain(history.Spans, span => !ReferenceEquals(span, claim) && span.PersonId == claim.PersonId
                    && span.From < claim.Until && claim.From < span.Until);
            }
        }
    }

    [Fact]
    public void The_same_seed_gives_the_same_history_with_drawn_successions()
    {
        LineSettings elected = HistoryRules.Settings(AlwaysDynasty) with { Law = new SuccessionLaw { Rule = SuccessionRule.Stranger } };
        ThronePlan plan = new ThronePlan(King, 1000, 1200);
        Assert.Equal(Years(Make(plan, elected, 7)), Years(Make(plan, elected, 7)));
    }

    private static List<string> Years(ThroneHistory history)
    {
        return history.Additions.People.Select(person => person.Sex + " " + person.YearsText).ToList();
    }

    [Fact]
    public void Nobody_lives_in_a_house_after_its_last_year()
    {
        HousePlan[] houses =
        {
            new HousePlan("a") { Name = "Ash", From = 1000, Fullness = HouseFullness.HeadsAndChildren },
            new HousePlan("b") { Name = "Birch", From = 1030, Until = 1120, Fullness = HouseFullness.HeadsAndChildren },
            new HousePlan("c") { Name = "Cray", From = 1070, Until = 1150, FirstParent = "a", SecondParent = "b", Fullness = HouseFullness.HeadsAndChildren },
            new HousePlan("d") { Name = "Dorn", From = 1060, Fullness = HouseFullness.HeadsAndChildren },
        };
        HouseTreePlan plan = new HouseTreePlan(houses, new[] { new WeddingPlan("d", "b", 1100) }, 1220);
        for (int seed = 1; seed <= 30; seed++)
        {
            HouseTree tree = HouseTreeMaker.Make(new HouseTreeRequest(CharacterBook.Empty, plan, HistoryRules.Settings(AlwaysDynasty), seed), TestContext.Current.CancellationToken);
            HistoryRules.CheckMarriages(tree.Preview, tree.Additions);
            foreach (HousePlan house in houses.Where(house => house.Until != null))
            {
                Lineage? made = tree.Preview.Lineages.FirstOrDefault(lineage => lineage.Name == house.Name);
                Assert.All(made == null ? new List<Character>() : tree.Preview.MembersOf(made.Id), member =>
                    Assert.True(member.Death.Number <= house.Until, "Seed " + seed + ": " + member.YearsText + " in " + house.Name));
            }
        }
    }

    [Fact]
    public void Years_that_are_not_numbers_are_refused()
    {
        LineSettings settings = HistoryRules.Settings(SpouseChoices.Usual);
        HousePlan unreadable = new HousePlan("a") { Name = "Ash", From = double.NaN };
        HouseTreePlan plan = new HouseTreePlan(new[] { unreadable }, new List<WeddingPlan>(), 1200);
        Assert.NotNull(HouseCheck.Problem(new HouseTreeRequest(CharacterBook.Empty, plan, settings, 1), unreadable));

        ThroneEvent coup = ThroneEvent.Of(ThroneEventKind.Coup, 1050) with { Fate = LawfulFate.Returns, FateYear = double.NaN };
        ThroneRequest request = new ThroneRequest(Throneless, new ThronePlan(King, 1000, 1200) { Events = new[] { coup } }, settings, 1);
        Assert.NotNull(ThroneCheck.Problem(request, coup));
    }

    [Fact]
    public void Someone_whose_spouse_lives_gets_no_second_one()
    {
        CharacterBook map = HistoryRules.OldHouses(2);
        List<string> married = map.Characters.Where(person => map.MarriagesOf(person.Id).Count > 0).Take(12).Select(person => person.Id).ToList();
        for (int seed = 1; seed <= 10; seed++)
        {
            KinRequest request = new KinRequest(map, married, KinKinds.Spouse | KinKinds.Children | KinKinds.Siblings, KinSide.Both, HistoryRules.Settings(AlwaysDynasty), seed);
            KinResult kin = KinMaker.Make(request, TestContext.Current.CancellationToken);
            HistoryRules.CheckMarriages(kin.Preview, kin.Additions);
        }
    }

    [Fact]
    public void The_events_name_the_rulers_with_their_numbers()
    {
        NameList one = NameList.Empty("One name").With(NameKind.MaleFirstName, new[] { "Harold" }).With(NameKind.FemaleFirstName, new[] { "Edith" });
        LineSettings settings = HistoryRules.Settings(SpouseChoices.WithoutDynasty) with { Names = NameLibrary.Empty.WithList(one), PickedList = one };
        ThroneEvent[] events = { ThroneEvent.Of(ThroneEventKind.Coup, 1100) with { Fate = LawfulFate.Accepts } };
        ThroneHistory history = Make(new ThronePlan(King, 1000, 1200) { Events = events }, settings, 1);
        List<string> rulers = history.Spans.Where(span => span.Rules).Select(span => history.Preview.WholeNameOf(history.Preview.Find(span.PersonId)!, King)).ToList();
        Assert.Contains(rulers, name => name.StartsWith("Harold II", System.StringComparison.Ordinal));
        string ousted = rulers[history.Spans.Where(span => span.Rules).ToList().FindIndex(span => span.Until == 1100)];
        Assert.StartsWith(ousted + " is overthrown", history.Outcomes[0].Words);
        Assert.DoesNotContain("ch-", history.Outcomes[0].Words);
    }
}
