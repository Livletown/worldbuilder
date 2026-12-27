// HistoryRules.cs
//
// WHAT: what must be true of any people that "Generate people" adds to a map, and
// the map with two old houses on which several tests try it.
//
// WHY SHARED: a throne, houses and relatives are made by different code, but a bigamist
// or a mother who is dead at the birth is a mistake in all three.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.MainLines;
using Xunit;

namespace Worldbuilder.Model.Tests.MainLineTests;

internal static class HistoryRules
{
    // The settings of the tests: medieval lives, no name lists.
    public static LineSettings Settings(SpouseChoices spouses, PeopleAround around = PeopleAround.SpousesAndChildren)
    {
        return new LineSettings(LineageSettings.Medieval, NameLibrary.Empty, null, new SuccessionLaw(), around) { Spouses = spouses };
    }

    // A map with the houses Mill and Oak, from 900 to 1200, whose children are often unmarried.
    public static CharacterBook OldHouses(long seed)
    {
        HousePlan[] houses =
        {
            new HousePlan("m") { Name = "Mill", From = 900, Fullness = HouseFullness.HeadsAndChildren },
            new HousePlan("o") { Name = "Oak", From = 900, Fullness = HouseFullness.HeadsAndChildren },
        };
        HouseTreePlan plan = new HouseTreePlan(houses, new List<WeddingPlan>(), 1200);
        HouseTree tree = HouseTreeMaker.Make(new HouseTreeRequest(CharacterBook.Empty, plan, Settings(SpouseChoices.WithoutDynasty), seed));
        return tree.Preview;
    }

    // Nobody marries within their dynasty, twice at once, or outside their own life.
    public static void CheckMarriages(CharacterBook preview, BookAdditions additions)
    {
        foreach (Marriage marriage in additions.Marriages)
        {
            Character first = preview.Find(marriage.FirstId)!;
            Character second = preview.Find(marriage.SecondId)!;
            double year = marriage.Married.Number!.Value;
            Assert.NotEqual(first.Sex, second.Sex);
            Assert.True(first.LineageId == null || first.LineageId != second.LineageId, first.Name + " marries within the dynasty.");
            foreach (Character person in new[] { first, second })
            {
                Assert.True(person.Birth.Number + 16 <= year && !(person.Death.Number < year), person.YearsText + " marries in " + year);
                Assert.DoesNotContain(preview.MarriagesOf(person.Id), other => other.Id != marriage.Id && Overlap(preview, marriage, other));
            }
        }
    }

    // How many of the added marriages join two people who both have a dynasty.
    public static int BothWithDynasty(CharacterBook preview, BookAdditions additions)
    {
        return additions.Marriages.Count(marriage => preview.Find(marriage.FirstId)!.LineageId != null && preview.Find(marriage.SecondId)!.LineageId != null);
    }

    private static bool Overlap(CharacterBook book, Marriage one, Marriage other)
    {
        return one.Married.Number < EndOf(book, other) && other.Married.Number < EndOf(book, one);
    }

    private static double EndOf(CharacterBook book, Marriage marriage)
    {
        double firstDies = book.Find(marriage.FirstId)!.Death.Number ?? double.MaxValue;
        double secondDies = book.Find(marriage.SecondId)!.Death.Number ?? double.MaxValue;
        return Math.Min(marriage.Divorced.Number ?? double.MaxValue, Math.Min(firstDies, secondDies));
    }
}
