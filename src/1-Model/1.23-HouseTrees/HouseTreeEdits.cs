// HouseTreeEdits.cs
//
// WHAT: the changes that can be drawn with the mouse on the picture of the houses
// ("Generate people > Houses"): each one takes a tree and gives the changed tree.
//
// WHY HERE and not beside the mouse: a drag only says "this house, that year"; what
// follows from it for the rest of the tree (a wedding disappears with its house, a house
// that reaches the last year goes on) is easier to read and to test without a window.
//
// IMPOSSIBLE TREES ARE ALLOWED: a branch dragged before its parent house stays
// where it is put, and HouseCheck says what is wrong, as it does for years that are typed.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Worldbuilder.Model.HouseTrees;

/// <summary>Changes a tree of houses (see the file header).</summary>
public static class HouseTreeEdits
{
    /// <summary>Adds a house that comes from nobody.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="key">The key of the new row.</param>
    /// <param name="oneYear">Its first or its last year.</param>
    /// <param name="otherYear">The other one; from the last year of the tree on, the house goes on.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan AddHouse(HouseTreePlan plan, string key, double oneYear, double otherYear)
    {
        ArgumentNullException.ThrowIfNull(plan);
        HousePlan house = new HousePlan(key) { From = Math.Min(oneYear, otherYear), Until = LastYear(plan, Math.Max(oneYear, otherYear)) };
        return plan with { Houses = plan.Houses.Append(house).ToList() };
    }

    /// <summary>Adds a branch: a younger son leaves a house and founds a new one.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="key">The key of the new row.</param>
    /// <param name="parent">The key of the house it leaves.</param>
    /// <param name="year">The year of the founding.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan AddBranch(HouseTreePlan plan, string key, string parent, double year)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan with { Houses = plan.Houses.Append(new HousePlan(key) { From = year, FirstParent = parent }).ToList() };
    }

    /// <summary>Adds a wedding between two houses.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="first">The key of one house.</param>
    /// <param name="second">The key of the other one.</param>
    /// <param name="year">When.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan AddWedding(HouseTreePlan plan, string first, string second, double year)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan with { Weddings = plan.Weddings.Append(new WeddingPlan(first, second, year)).ToList() };
    }

    /// <summary>A wedding founds a house: the wedding becomes the origin of a new row, in the same year.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="key">The key of the new row.</param>
    /// <param name="wedding">The wedding; nothing changes when it is no longer in the tree.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan FoundFromWedding(HouseTreePlan plan, string key, WeddingPlan wedding)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(wedding);
        if (!plan.Weddings.Contains(wedding))
        {
            return plan;
        }

        HousePlan founded = new HousePlan(key) { From = wedding.Year, FirstParent = wedding.FirstHouse, SecondParent = wedding.SecondHouse };
        return RemoveWedding(plan, wedding) with { Houses = plan.Houses.Append(founded).ToList() };
    }

    /// <summary>Moves a house in time; how long it lasts stays the same, so it stops at the last year of the tree.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="key">The house.</param>
    /// <param name="years">By how many years, negative for earlier.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan MoveHouse(HouseTreePlan plan, string key, double years)
    {
        return Change(plan, key, house =>
        {
            double latest = house.Until == null ? plan.Until - 1 - house.From : plan.Until - house.Until.Value;
            double moved = Math.Min(years, Math.Max(0, latest));
            return house with { From = house.From + moved, Until = house.Until + moved };
        });
    }

    /// <summary>Changes the year in which a house is founded; at the latest one year before its end.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="key">The house.</param>
    /// <param name="year">The year.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan SetFounded(HouseTreePlan plan, string key, double year)
    {
        return Change(plan, key, house => house with { From = Math.Min(year, (house.Until ?? plan.Until) - 1) });
    }

    /// <summary>Changes the year in which a house dies out; from the last year of the tree on, it goes on.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="key">The house.</param>
    /// <param name="year">The year; at the earliest one year after the founding.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan SetEnd(HouseTreePlan plan, string key, double year)
    {
        return Change(plan, key, house => house with { Until = LastYear(plan, Math.Max(year, house.From + 1)) });
    }

    /// <summary>Moves a wedding to another year.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="wedding">The wedding.</param>
    /// <param name="year">The new year.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan MoveWedding(HouseTreePlan plan, WeddingPlan wedding, double year)
    {
        ArgumentNullException.ThrowIfNull(plan);
        List<WeddingPlan> weddings = plan.Weddings.ToList();
        int place = weddings.IndexOf(wedding);
        if (place >= 0)
        {
            weddings[place] = wedding with { Year = year };
        }

        return plan with { Weddings = weddings };
    }

    /// <summary>Removes a house, with its weddings. The houses that came from it stay, and come from nobody or from the other house.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="key">The house.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan RemoveHouse(HouseTreePlan plan, string key)
    {
        ArgumentNullException.ThrowIfNull(plan);
        List<HousePlan> houses = plan.Houses.Where(house => house.Key != key).Select(house => house with
        {
            FirstParent = house.FirstParent == key ? house.SecondParent : house.FirstParent,
            SecondParent = house.FirstParent == key || house.SecondParent == key ? null : house.SecondParent,
        }).ToList();
        return plan with { Houses = houses, Weddings = plan.Weddings.Where(wedding => wedding.FirstHouse != key && wedding.SecondHouse != key).ToList() };
    }

    /// <summary>Removes a wedding.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="wedding">The wedding.</param>
    /// <returns>The changed tree.</returns>
    public static HouseTreePlan RemoveWedding(HouseTreePlan plan, WeddingPlan wedding)
    {
        ArgumentNullException.ThrowIfNull(plan);
        List<WeddingPlan> weddings = plan.Weddings.ToList();
        weddings.Remove(wedding);  // only one, when two rows say the same
        return plan with { Weddings = weddings };
    }

    /// <summary>Whether two trees say the same, row by row.</summary>
    /// <param name="first">One.</param>
    /// <param name="second">The other.</param>
    /// <returns>True when they do.</returns>
    public static bool AreSame(HouseTreePlan first, HouseTreePlan second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return first.Until.Equals(second.Until) && first.Houses.SequenceEqual(second.Houses) && first.Weddings.SequenceEqual(second.Weddings);
    }

    // No end at all once it would come after the tree.
    private static double? LastYear(HouseTreePlan plan, double year)
    {
        return year >= plan.Until ? null : year;
    }

    // A house of the map keeps its own years: nothing to change.
    private static HouseTreePlan Change(HouseTreePlan plan, string key, Func<HousePlan, HousePlan> change)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan with { Houses = plan.Houses.Select(house => house.Key == key && house.DynastyId == null ? change(house) : house).ToList() };
    }
}
