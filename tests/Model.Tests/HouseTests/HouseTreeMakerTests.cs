// HouseTreeMakerTests.cs
//
// WHAT: the people of a tree of houses (subset 1.22): houses founded and dying out in
// their years, branches, houses born of a wedding, weddings between houses, and
// how full each one is. Checked for many seeds, since the people are drawn at random.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.HouseTests;

public sealed class HouseTreeMakerTests
{
    private static HouseTreeRequest Ask(CharacterBook book, HouseTreePlan plan, long seed)
    {
        LineSettings settings = new LineSettings(LineageSettings.Medieval, NameLibrary.Empty, null, new SuccessionLaw(), PeopleAround.Spouses);
        return new HouseTreeRequest(book, plan, settings, seed);
    }

    private static HouseTree Make(HouseTreeRequest request)
    {
        return HouseTreeMaker.Make(request, TestContext.Current.CancellationToken);
    }

    private static HouseTreePlan Plan(HouseFullness fullness)
    {
        HousePlan[] houses =
        {
            new HousePlan("c") { Name = "Cray", From = 1100, FirstParent = "a", SecondParent = "b", Fullness = fullness },
            new HousePlan("a") { Name = "Ash", From = 1000, Fullness = fullness },
            new HousePlan("b") { Name = "Birch", From = 1020, Until = 1180, Fullness = fullness },
            new HousePlan("d") { Name = "Dorn", From = 1080, FirstParent = "a", Fullness = fullness },
        };
        return new HouseTreePlan(houses, new[] { new WeddingPlan("d", "b", 1140), new WeddingPlan("c", "d", 1190) }, 1250);
    }

    [Theory]
    [InlineData(HouseFullness.HeadsOnly, 40, 140)]
    [InlineData(HouseFullness.HeadsAndChildren, 90, 300)]
    [InlineData(HouseFullness.Everyone, 150, 2100)]
    public void The_tree_is_made_as_it_was_defined(HouseFullness fullness, int fewest, int most)
    {
        int problems = 0;
        for (int seed = 1; seed <= (fullness == HouseFullness.Everyone ? 6 : 15); seed++)
        {
            HouseTree tree = Make(Ask(CharacterBook.Empty, Plan(fullness), seed));
            Assert.InRange(tree.Additions.People.Count, fewest, most);
            problems += tree.Houses.Count(house => house.Problem.Length > 0) + tree.Weddings.Count(wedding => wedding.Problem.Length > 0);
            Dictionary<string, Lineage> houses = tree.Preview.Lineages.ToDictionary(lineage => lineage.Name);
            Assert.Equal(new[] { houses["Ash"].Id, houses["Birch"].Id }, houses["Cray"].ParentIds());
            Assert.Equal(new[] { houses["Ash"].Id }, houses["Dorn"].ParentIds());
            Assert.Equal(1100, houses["Cray"].Founded.Number);
            Assert.All(tree.Preview.MembersOf(houses["Birch"].Id), member => Assert.True(member.Death.Number <= 1180, member.YearsText));
            Assert.Contains(tree.Preview.MembersOf(houses["Ash"].Id), member => LifeSpan.IsAliveAt(member, 1249));
            Assert.Equal("", string.Concat(tree.Weddings.Select(wedding => wedding.Problem)));
            Assert.Equal(new double?[] { 1140, 1190 }, tree.Weddings.Select(wedding => wedding.Marriage?.Married.Number));

            // The couple who begin Cray married in the year of its founding, one from each older house.
            Character first = tree.Preview.Find(tree.Houses[0].HeadIds[0])!;
            Assert.Equal(1100, tree.Preview.MarriagesOf(first.FatherId!)[0].Married.Number);
            HashSet<string?> parents = new HashSet<string?> { tree.Preview.Find(first.FatherId)!.LineageId, tree.Preview.Find(first.MotherId)!.LineageId };
            Assert.Equal(new HashSet<string?> { houses["Ash"].Id, houses["Birch"].Id }, parents);
            CheckPeople(tree);
        }

        Assert.True(problems <= 3, problems + " problems in 90 rows.");
    }

    private static void CheckPeople(HouseTree tree)
    {
        foreach (Character person in tree.Additions.People)
        {
            Character? mother = tree.Preview.Find(person.MotherId);
            Character? father = tree.Preview.Find(person.FatherId);
            Assert.True(person.Birth.Number <= 1250 && person.Death.Number >= person.Birth.Number);
            Assert.True(mother == null || (person.Birth.Number - mother.Birth.Number <= 45 && person.Birth.Number <= mother.Death.Number));
            Assert.True(father == null || person.Birth.Number <= father.Death.Number + 1);
        }

        foreach (Marriage marriage in tree.Additions.Marriages)
        {
            foreach (string id in new[] { marriage.FirstId, marriage.SecondId })
            {
                Character spouse = tree.Preview.Find(id)!;
                Assert.InRange(marriage.Married.Number!.Value - spouse.Birth.Number!.Value, 15.9, 76);
                Assert.True(marriage.Married.Number <= spouse.Death.Number);
            }
        }
    }

    [Fact]
    public void A_house_of_the_map_gives_a_branch_and_a_bride_and_does_not_change()
    {
        Character[] people =
        {
            new Character("ch-odo", "Odo") { Sex = Sex.Male, Birth = new CharacterDate(990, ""), Death = new CharacterDate(1050, ""), LineageId = "ln-m" },
            new Character("ch-ida", "Ida") { Sex = Sex.Female, Birth = new CharacterDate(1020, ""), Death = new CharacterDate(1070, ""), LineageId = "ln-m", FatherId = "ch-odo" },
        };
        CharacterBook book = new CharacterBook(people, new List<Marriage>(), new[] { new Lineage("ln-m", "Marl", new MapColour(1, 2, 3)) });
        HousePlan[] houses =
        {
            new HousePlan("m") { DynastyId = "ln-m" },
            new HousePlan("n") { Name = "New", From = 1000 },
            new HousePlan("b") { Name = "Branch", From = 1045, FirstParent = "m" },
        };
        HouseTreePlan plan = new HouseTreePlan(houses, new[] { new WeddingPlan("n", "m", 1040) }, 1200);
        for (int seed = 1; seed <= 10; seed++)
        {
            HouseTree tree = Make(Ask(book, plan, seed));
            Assert.All(tree.Houses, house => Assert.Equal("", house.Problem));
            Assert.Equal("ch-odo", tree.Preview.Find(tree.Houses[2].HeadIds[0])!.FatherId);
            Assert.True(tree.Weddings[0].Marriage!.Joins("ch-ida") || tree.Weddings[0].Problem.Length == 0);
            Assert.Equal("ln-m", tree.Preview.Find("ch-ida")!.LineageId);
            Assert.NotNull(new AddGeneratedPeopleCommand(tree.Additions, "Generate houses").Apply(book).Book);
        }
    }

    [Fact]
    public void Impossible_rows_are_explained_and_the_others_are_made()
    {
        HousePlan[] houses =
        {
            new HousePlan("a") { Name = "Ash", From = 1000, Until = 1100 },
            new HousePlan("b") { Name = "Late", From = 1150, FirstParent = "a" },
            new HousePlan("c") { Name = "Never", From = 1300 },
        };
        HouseTreePlan plan = new HouseTreePlan(houses, new[] { new WeddingPlan("a", "c", 1050), new WeddingPlan("a", "a", 1050) }, 1200);
        HouseTree tree = Make(Ask(CharacterBook.Empty, plan, 1));
        Assert.Equal("", tree.Houses[0].Problem);
        Assert.Contains("Ash does not exist in 1150", tree.Houses[1].Problem, StringComparison.Ordinal);
        Assert.Contains("before the last year", tree.Houses[2].Problem, StringComparison.Ordinal);
        Assert.Contains("Never does not exist", tree.Weddings[0].Problem, StringComparison.Ordinal);
        Assert.Contains("two different", tree.Weddings[1].Problem, StringComparison.Ordinal);
        Assert.Single(tree.Additions.Lineages);
    }
}
