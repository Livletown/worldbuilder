// ThroneYearsTests.cs
//
// WHAT: the years proposed for a throne (ThroneYears.cs): an office never held, a gap between two
// holders, after the last one, before someone still in office.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.ThroneTests;

public sealed class ThroneYearsTests
{
    private static CharacterBook BookWith(params (double Start, double? End)[] reigns)
    {
        List<Character> people = new List<Character>();
        List<Holding> holdings = new List<Holding>();
        foreach ((double start, double? end) in reigns)
        {
            string id = "ch-" + people.Count;
            people.Add(new Character(id, id));
            holdings.Add(new Holding("hd-" + id, id, "fn") { Start = start, End = end });
        }

        CharacterBook book = CharacterBook.Empty.WithFunction(new StateFunction("fn", "st", "King")).WithMany(people, new List<Marriage>());
        holdings.ForEach(holding => book = book.WithHolding(holding));
        return book;
    }

    [Fact]
    public void The_first_free_years_are_proposed()
    {
        Assert.Equal((866, 1066), ThroneYears.Propose(BookWith(), "fn", 1066));
        Assert.Equal((0, 200), ThroneYears.Propose(BookWith(), "fn", null));
        Assert.Equal((1050, 1100), ThroneYears.Propose(BookWith((1000, 1050), (1100, 1130)), "fn", 1066));  // the gap
        Assert.Equal((1050, 1300), ThroneYears.Propose(BookWith((1000, 1050)), "fn", 1300));  // after the last one, up to the date shown
        Assert.Equal((1050, 1250), ThroneYears.Propose(BookWith((1000, 1050)), "fn", 900));
        Assert.Equal((800, 1000), ThroneYears.Propose(BookWith((1000, null)), "fn", 1066));  // still in office: before
    }
}
