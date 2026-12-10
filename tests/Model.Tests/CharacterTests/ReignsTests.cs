// ReignsTests.cs
//
// WHAT: the reigns of a state's rulers (subset 1.9, Reigns.cs), the row
// the timeline can show under its periods: sorted by start, ended by the
// holding's end, else the ruler's death, else the next reign; a holding
// with no start left out; the lineage's colour carried.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class ReignsTests
{
    [Fact]
    public void Reigns_are_sorted_and_end_at_the_end_the_death_or_the_next_reign()
    {
        MapColour gold = new MapColour(200, 160, 0);
        Character first = new Character("ch-1", "Hugh") { LineageId = "ln-1", Death = new CharacterDate(1030, "") };
        Character second = new Character("ch-2", "Robert");
        Character third = new Character("ch-3", "Henry");
        Character unsure = new Character("ch-4", "Nobody");
        CharacterBook book = new CharacterBook(new[] { first, second, third, unsure }, new List<Marriage>(), new[] { new Lineage("ln-1", "Capet", gold) })
            .WithFunction(new StateFunction("fn-king", "st-1", "King") { IsHeadOfState = true })
            .WithHolding(new Holding("hd-3", "ch-3", "fn-king") { Start = 1060 })
            .WithHolding(new Holding("hd-1", "ch-1", "fn-king") { Start = 1000 })
            .WithHolding(new Holding("hd-2", "ch-2", "fn-king") { Start = 1030, End = 1050 })
            .WithHolding(new Holding("hd-4", "ch-4", "fn-king"));

        List<Reign> reigns = Reigns.Of(book, "st-1");
        Assert.Equal(new[] { "ch-1", "ch-2", "ch-3" }, reigns.ConvertAll(reign => reign.RulerId));
        Assert.Equal(1030, reigns[0].End);   // death
        Assert.Equal(gold, reigns[0].Colour);
        Assert.Equal(1050, reigns[1].End);   // holding's end
        Assert.Null(reigns[2].End);          // still reigning
        Assert.Empty(Reigns.Of(book, "st-other"));
    }
}
