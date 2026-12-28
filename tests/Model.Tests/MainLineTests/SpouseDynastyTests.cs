// SpouseDynastyTests.cs
//
// WHAT: husbands and wives who belong to a dynasty (the project owner's wish): around the rulers
// of a throne, in houses, around chosen people, among descendants and in new families.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.Relatives;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.MainLineTests;

public sealed class SpouseDynastyTests
{
    private const string King = "fn-king";

    private static SpouseChoices Always(SpouseSource source)
    {
        return new SpouseChoices { Percent = 100, Source = source, MarryPeopleOfTheMap = false };
    }

    private static ThroneHistory Throne(CharacterBook book, SpouseChoices spouses, long seed)
    {
        CharacterBook map = book.WithFunction(new StateFunction(King, "st-a", "King"));
        ThronePlan plan = new ThronePlan(King, 1000, 1180) { Events = new[] { ThroneEvent.Of(ThroneEventKind.DaughterInherits, 1090) } };
        return ThroneMaker.Make(new ThroneRequest(map, plan, HistoryRules.Settings(spouses), seed), TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(SpouseSource.AnyDynasty)]
    [InlineData(SpouseSource.MapDynasties)]
    [InlineData(SpouseSource.NewDynasties)]
    public void Rulers_marry_people_of_other_dynasties(SpouseSource source)
    {
        CharacterBook map = HistoryRules.OldHouses(1);
        HashSet<string> old = map.Lineages.Select(lineage => lineage.Id).ToHashSet();
        for (int seed = 1; seed <= 8; seed++)
        {
            ThroneHistory history = Throne(map, Always(source), seed);
            HistoryRules.CheckMarriages(history.Preview, history.Additions);
            Assert.True(HistoryRules.BothWithDynasty(history.Preview, history.Additions) >= history.Additions.Marriages.Count * 0.9);
            int joinOld = history.Additions.People.Count(person => old.Contains(person.LineageId ?? ""));
            Assert.Equal(source != SpouseSource.NewDynasties, joinOld > 0);
        }
    }

    [Fact]
    public void Only_the_chosen_dynasty_gives_spouses()
    {
        CharacterBook map = HistoryRules.OldHouses(1);
        string oak = map.Lineages.Single(lineage => lineage.Name == "Oak").Id;
        ThroneHistory history = Throne(map, Always(SpouseSource.Chosen) with { DynastyIds = new[] { oak } }, 3);
        List<string?> married = history.Additions.Marriages.SelectMany(marriage => new[] { marriage.FirstId, marriage.SecondId })
            .Select(id => history.Preview.Find(id)!.LineageId).Distinct().ToList();
        Assert.Contains(oak, married);
        Assert.DoesNotContain(map.Lineages.Single(lineage => lineage.Name == "Mill").Id, married);
    }

    // Two dynasties of the map have one name: a wedding between them would look like a mistake.
    [Fact]
    public void Nobody_marries_into_another_dynasty_of_the_same_name()
    {
        CharacterBook map = HistoryRules.OldHouses(1);
        string oak = map.Lineages.Single(lineage => lineage.Name == "Oak").Id;
        CharacterBook twins = map;
        foreach (Lineage other in map.Lineages.Where(lineage => lineage.Id != oak))
        {
            twins = twins.WithLineageChanged(other with { Name = "Twin", Label = "" });
        }

        string[] same = twins.Lineages.Where(lineage => lineage.Name == "Twin").Select(lineage => lineage.Id).ToArray();
        for (int seed = 1; seed <= 8; seed++)
        {
            ThroneHistory history = Throne(twins, Always(SpouseSource.MapDynasties), seed);
            Assert.DoesNotContain(history.Additions.Marriages, marriage =>
                same.Contains(history.Preview.Find(marriage.FirstId)!.LineageId) && same.Contains(history.Preview.Find(marriage.SecondId)!.LineageId));
        }
    }

    [Fact]
    public void Without_dynasty_nobody_who_marries_in_has_one()
    {
        ThroneHistory history = Throne(HistoryRules.OldHouses(1), SpouseChoices.WithoutDynasty, 3);
        Assert.NotEmpty(history.Additions.Marriages);
        Assert.Equal(0, HistoryRules.BothWithDynasty(history.Preview, history.Additions));
    }

    [Fact]
    public void Unmarried_people_of_the_map_are_married_first_and_keep_everything_else()
    {
        CharacterBook map = HistoryRules.OldHouses(1);
        int marriedOfMap = 0;
        for (int seed = 1; seed <= 8; seed++)
        {
            ThroneHistory history = Throne(map, Always(SpouseSource.MapDynasties) with { MarryPeopleOfTheMap = true }, seed);
            HistoryRules.CheckMarriages(history.Preview, history.Additions);
            marriedOfMap += history.Additions.Marriages.Count(marriage => map.Find(marriage.FirstId) != null || map.Find(marriage.SecondId) != null);
            Assert.All(map.Characters, before =>
            {
                Character after = history.Preview.Find(before.Id)!;
                Assert.Equal((before.YearsText, before.LineageId, before.FatherId), (after.YearsText, after.LineageId, after.FatherId));
            });
        }

        Assert.True(marriedOfMap >= 8, marriedOfMap + " people of the map were married.");
    }

    [Fact]
    public void The_children_of_a_ruling_queen_follow_the_rule_unless_asked_otherwise()
    {
        Assert.True(ChildrenOfQueens(false, (book, child) => child.FatherId == null || child.LineageId == book.Find(child.FatherId)!.LineageId) > 0);
        Assert.True(ChildrenOfQueens(true, (book, child) => child.LineageId == book.Find(child.MotherId)!.LineageId) > 0);
    }

    // Checks the children of the queen of 1090 for many seeds; gives how many there were.
    private static int ChildrenOfQueens(bool stay, Func<CharacterBook, Character, bool> isRight)
    {
        int children = 0;
        for (int seed = 1; seed <= 15; seed++)
        {
            ThroneHistory history = Throne(CharacterBook.Empty, Always(SpouseSource.NewDynasties) with { ChildrenStayWithHeads = stay }, seed);
            Character queen = history.Preview.Find(history.Spans.Single(span => span.Rules && span.From == 1090).PersonId)!;
            if (history.Outcomes[0].Worked)
            {
                List<Character> hers = history.Preview.ChildrenOf(queen.Id, false).ToList();
                children += hers.Count;
                Assert.All(hers, child => Assert.True(isRight(history.Preview, child)));
            }
        }

        return children;
    }

    [Fact]
    public void A_queen_whose_dynasty_follows_the_higher_rank_gives_it_to_the_children_of_her_reign()
    {
        Lineage own = new Lineage("ln-q", "Isle", new MapColour(170, 70, 60)) { Rule = LineageRule.HigherRanked };
        Character queen = new Character("ch-q", "Maud") { Sex = Sex.Female, Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1060, ""), LineageId = own.Id };
        CharacterBook map = CharacterBook.Empty.WithLineage(own).WithAdded(queen);
        int children = 0;
        for (int seed = 1; seed <= 10; seed++)
        {
            ThronePlan plan = new ThronePlan("fn-k", 1017, 1100) { NewOffice = new StateFunction("fn-k", "st-a", "King"), First = FirstRuler.PersonOfMap, FirstPersonId = queen.Id };
            ThroneHistory history = ThroneMaker.Make(new ThroneRequest(map, plan, HistoryRules.Settings(Always(SpouseSource.NewDynasties)), seed), TestContext.Current.CancellationToken);
            List<Character> hers = history.Preview.ChildrenOf(queen.Id, false);
            children += hers.Count;
            Assert.All(hers, child => Assert.Equal(own.Id, child.LineageId));
        }

        Assert.True(children > 0);
    }

    [Theory]
    [InlineData(false, "ln-h")]
    [InlineData(true, "ln-q")]
    public void The_heir_made_for_a_queen_of_the_map_follows_the_rule_unless_asked_otherwise(bool stay, string expected)
    {
        MapColour colour = new MapColour(170, 70, 60);
        Character queen = new Character("ch-q", "Maud") { Sex = Sex.Female, Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1050, ""), LineageId = "ln-q" };
        Character husband = new Character("ch-h", "Hugh") { Sex = Sex.Male, Birth = new CharacterDate(998, ""), Death = new CharacterDate(1052, ""), LineageId = "ln-h" };
        CharacterBook map = CharacterBook.Empty.WithLineage(new Lineage("ln-q", "Isle", colour)).WithLineage(new Lineage("ln-h", "Carrow", colour))
            .WithFunction(new StateFunction("fn-k", "st-a", "King")).WithAdded(queen).WithAdded(husband)
            .WithMarriage(new Marriage("ma-1", "ch-h", "ch-q") { Married = new CharacterDate(1020, "") })
            .WithHolding(new Holding("ho-1", "ch-q", "fn-k") { Start = 1020 });
        ThronePlan plan = new ThronePlan("fn-k", 1050, 1100) { First = FirstRuler.HeirOfTheLast };
        for (int seed = 1; seed <= 10; seed++)
        {
            LineSettings settings = HistoryRules.Settings(Always(SpouseSource.NewDynasties) with { ChildrenStayWithHeads = stay });
            ThroneHistory history = ThroneMaker.Make(new ThroneRequest(map, plan, settings, seed), TestContext.Current.CancellationToken);
            Character heir = history.Preview.Find(history.Spans.First(span => span.Rules).PersonId)!;
            Assert.Equal(("ch-q", expected), (heir.MotherId, heir.LineageId));
        }
    }

    [Fact]
    public void Houses_and_relatives_marry_into_dynasties_too()
    {
        CharacterBook map = HistoryRules.OldHouses(1);
        LineSettings settings = HistoryRules.Settings(Always(SpouseSource.AnyDynasty));
        HouseTreePlan plan = new HouseTreePlan(new[] { new HousePlan("a") { Name = "Ash", From = 1000 } }, new List<WeddingPlan>(), 1180);
        HouseTree tree = HouseTreeMaker.Make(new HouseTreeRequest(map, plan, settings, 2), TestContext.Current.CancellationToken);
        HistoryRules.CheckMarriages(tree.Preview, tree.Additions);
        Assert.True(HistoryRules.BothWithDynasty(tree.Preview, tree.Additions) > 0);

        string bachelor = map.Characters.First(person => person.Sex == Sex.Male && person.Death.Number - person.Birth.Number > 50 && map.MarriagesOf(person.Id).Count == 0).Id;
        KinResult kin = KinMaker.Make(new KinRequest(map, new[] { bachelor }, KinKinds.Spouse | KinKinds.Children, KinSide.Both, settings, 2), TestContext.Current.CancellationToken);
        HistoryRules.CheckMarriages(kin.Preview, kin.Additions);
        Assert.Equal(1, HistoryRules.BothWithDynasty(kin.Preview, kin.Additions));
    }

    [Fact]
    public void New_families_receive_spouses_of_new_dynasties()
    {
        FamilySetRequest request = new FamilySetRequest(CharacterBook.Empty, LineageSettings.Medieval, 5, NameLibrary.Empty)
        {
            Families = 2,
            Start = 1000,
            Spouses = Always(SpouseSource.AnyDynasty),
        };
        FamilySet set = FamilySetGenerator.Generate(request);
        Assert.NotEmpty(set.SpouseLineages);
        Assert.All(set.SpouseLineages, lineage => Assert.NotEmpty(set.Preview.MembersOf(lineage.Id)));
        Assert.All(set.People, person => Assert.True(person.AllParentIds().Count > 0 || set.Families.All(family => family.Lineage!.Id != person.LineageId || family.FounderId == person.Id)));
        Assert.Contains(set.Joined.Concat(set.People), person => set.SpouseLineages.Any(lineage => lineage.Id == person.LineageId));
    }
}
