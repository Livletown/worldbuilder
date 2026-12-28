// HouseTreeEditsTests.cs
//
// WHAT: the changes drawn with the mouse on the picture of the houses (HouseTreeEdits.cs).

using System.Linq;
using Worldbuilder.Model.HouseTrees;
using Xunit;

namespace Worldbuilder.Model.Tests.HouseTests;

public sealed class HouseTreeEditsTests
{
    private static HouseTreePlan Tree { get; } = new HouseTreePlan(
        new[]
        {
            new HousePlan("a") { From = 1000, Until = 1100 },
            new HousePlan("b") { From = 1020 },
            new HousePlan("c") { From = 1060, FirstParent = "a", SecondParent = "b" },
            new HousePlan("m") { DynastyId = "ln-1" },
        },
        new[] { new WeddingPlan("a", "b", 1050), new WeddingPlan("b", "m", 1080) }, 1200);

    private static HousePlan House(HouseTreePlan plan, string key)
    {
        return plan.Houses.Single(house => house.Key == key);
    }

    [Fact]
    public void A_house_can_be_drawn_in_both_directions_and_goes_on_at_the_last_year()
    {
        HousePlan drawn = House(HouseTreeEdits.AddHouse(Tree, "n", 1150, 1090), "n");
        Assert.Equal((1090.0, 1150.0), (drawn.From, drawn.Until!.Value));
        Assert.Null(House(HouseTreeEdits.AddHouse(Tree, "n", 1090, 1200), "n").Until);
    }

    [Fact]
    public void Moving_keeps_the_length_and_the_ends_never_cross()
    {
        HousePlan moved = House(HouseTreeEdits.MoveHouse(Tree, "a", 30), "a");
        Assert.Equal((1030.0, 1130.0), (moved.From, moved.Until!.Value));
        HousePlan stopped = House(HouseTreeEdits.MoveHouse(Tree, "a", 500), "a");
        Assert.Equal((1100.0, 1200.0), (stopped.From, stopped.Until!.Value));  // not longer, not shorter, not after the tree
        Assert.Equal(1199, House(HouseTreeEdits.MoveHouse(Tree, "b", 500), "b").From);
        Assert.Equal(1099, House(HouseTreeEdits.SetFounded(Tree, "a", 1150), "a").From);
        Assert.Equal(1001, House(HouseTreeEdits.SetEnd(Tree, "a", 900), "a").Until);
        Assert.Null(House(HouseTreeEdits.SetEnd(Tree, "a", 1200), "a").Until);
        Assert.True(HouseTreeEdits.AreSame(Tree, HouseTreeEdits.MoveHouse(Tree, "m", 30)));  // a dynasty of the map keeps its years
    }

    [Fact]
    public void A_wedding_can_found_a_house_and_is_then_its_origin()
    {
        HouseTreePlan founded = HouseTreeEdits.FoundFromWedding(Tree, "n", Tree.Weddings[1]);
        Assert.Equal(Tree.Weddings[0], Assert.Single(founded.Weddings));
        HousePlan house = House(founded, "n");
        Assert.Equal(("b", "m", 1080.0), (house.FirstParent, house.SecondParent, house.From));
        Assert.Same(founded, HouseTreeEdits.FoundFromWedding(founded, "o", Tree.Weddings[1]));  // gone meanwhile
    }

    [Fact]
    public void A_house_is_removed_with_its_weddings_and_those_that_came_from_it_stay()
    {
        HouseTreePlan without = HouseTreeEdits.RemoveHouse(Tree, "a");
        Assert.Equal(new[] { "b", "c", "m" }, without.Houses.Select(house => house.Key));
        Assert.Equal(("b", null), (House(without, "c").FirstParent, House(without, "c").SecondParent));
        Assert.Equal(Tree.Weddings[1], Assert.Single(without.Weddings));
    }

    [Fact]
    public void Weddings_are_added_moved_and_removed_one_at_a_time()
    {
        HouseTreePlan twice = HouseTreeEdits.AddWedding(Tree, "a", "b", 1050);
        Assert.Equal(3, twice.Weddings.Count);
        Assert.Equal(2, HouseTreeEdits.RemoveWedding(twice, new WeddingPlan("a", "b", 1050)).Weddings.Count);
        Assert.Equal(new[] { 1070.0, 1080, 1050 }, HouseTreeEdits.MoveWedding(twice, new WeddingPlan("a", "b", 1050), 1070).Weddings.Select(one => one.Year));
    }
}
