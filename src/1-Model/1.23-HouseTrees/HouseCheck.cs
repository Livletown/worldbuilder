// HouseCheck.cs
//
// WHAT: says beforehand what is impossible in a tree of houses, one plain sentence
// for a row. The window shows it beside the row; the maker leaves the row out.

using System;
using Worldbuilder.Model.Characters;
using System.Collections.Generic;
using System.Linq;

namespace Worldbuilder.Model.HouseTrees;

/// <summary>Finds what is impossible (see the file header).</summary>
public static class HouseCheck
{
    /// <summary>The most houses in one tree.</summary>
    public const int MostHouses = 50;

    /// <summary>The longest time a house is made for at once, in years (as for a throne, ThroneCheck).</summary>
    public const int MostYears = 3000;

    /// <summary>Why the whole tree cannot be made.</summary>
    /// <param name="request">The request.</param>
    /// <returns>A sentence, or null.</returns>
    public static string? Problem(HouseTreeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!request.Plan.Houses.Any(house => house.DynastyId == null))
        {
            return "Add a new house first.";
        }

        return request.Plan.Houses.Count > MostHouses ? "At most " + MostHouses + " houses can be made at once." : null;
    }

    /// <summary>Why one house cannot be made.</summary>
    /// <param name="request">The request.</param>
    /// <param name="house">The house, one of its plan.</param>
    /// <returns>A sentence, or null.</returns>
    public static string? Problem(HouseTreeRequest request, HousePlan house)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(house);
        HouseTreePlan plan = request.Plan;
        if (house.DynastyId != null)
        {
            return request.Book.FindLineage(house.DynastyId) == null ? "This dynasty is no longer on the map." : null;
        }

        if (!double.IsFinite(house.From) || (house.Until != null && !double.IsFinite(house.Until.Value)))
        {
            return "Its years must be numbers, for example 1020.";
        }

        if (house.From >= plan.Until)
        {
            return "It must be founded before the last year, " + Year(plan.Until) + ".";
        }

        if ((house.Until ?? plan.Until) - house.From > MostYears)
        {
            return "This is more than " + MostYears + " years.";
        }

        if (house.Until != null && house.Until - house.From < request.Settings.FewYears)
        {
            return "It must last at least " + request.Settings.FewYears + " years.";
        }

        if (house.FirstParent == null && house.SecondParent == null)
        {
            return null;
        }

        if (house.FirstParent == house.SecondParent)
        {
            return "It comes from the same house twice.";
        }

        int generation = request.Settings.GrownUpAge + 1;
        if (house.FirstParent != null && house.SecondParent != null && Math.Min(house.Until ?? plan.Until, plan.Until) - house.From < generation)
        {
            return "A child of the wedding must grow up in it: it needs at least " + generation + " years.";
        }

        return ParentProblem(request, house, house.FirstParent) ?? ParentProblem(request, house, house.SecondParent);
    }

    /// <summary>Why one wedding cannot be made.</summary>
    /// <param name="request">The request.</param>
    /// <param name="wedding">The wedding, one of its plan.</param>
    /// <returns>A sentence, or null.</returns>
    public static string? Problem(HouseTreeRequest request, WeddingPlan wedding)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(wedding);
        if (wedding.FirstHouse == wedding.SecondHouse)
        {
            return "Choose two different houses.";
        }

        foreach (string key in new[] { wedding.FirstHouse, wedding.SecondHouse })
        {
            HousePlan? house = Find(request.Plan, key);
            if (house == null)
            {
                return "Choose two houses.";
            }

            if (house.DynastyId == null && !Lives(house, wedding.Year, request.Plan))
            {
                return Named(request.Book, house) + " does not exist in " + Year(wedding.Year) + ".";
            }
        }

        return wedding.Year >= request.Plan.Until ? "The wedding must be before the last year, " + Year(request.Plan.Until) + "." : null;
    }

    /// <summary>The row with a key.</summary>
    /// <param name="plan">The tree.</param>
    /// <param name="key">The key, or null.</param>
    /// <returns>The row, or null.</returns>
    public static HousePlan? Find(HouseTreePlan plan, string? key)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return key == null ? null : plan.Houses.FirstOrDefault(house => house.Key == key);
    }

    /// <summary>The name of a row for a sentence.</summary>
    /// <param name="book">The map's characters.</param>
    /// <param name="house">The row.</param>
    /// <returns>The name of the dynasty of the map, the name typed, or "This house".</returns>
    public static string Named(CharacterBook book, HousePlan house)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(house);
        string name = book.FindLineage(house.DynastyId)?.ShownName ?? house.Name.Trim();
        return name.Length > 0 ? name : "This house";
    }

    private static string? ParentProblem(HouseTreeRequest request, HousePlan house, string? parentKey)
    {
        if (parentKey == null)
        {
            return null;
        }

        HousePlan? parent = Find(request.Plan, parentKey);
        if (parent == null || parent.Key == house.Key)
        {
            return "Choose which house it comes from.";
        }

        if (parent.DynastyId != null)
        {
            return null;
        }

        // A few years: somebody of the older house must be grown up by then, or marry.
        if (!Lives(parent, house.From, request.Plan) || house.From <= parent.From)
        {
            return Named(request.Book, parent) + " does not exist in " + Year(house.From) + ".";
        }

        // A parent that cannot be made leaves nobody to come from. No circle is possible: each parent is older.
        return Problem(request, parent) == null ? null : Named(request.Book, parent) + " cannot be made.";
    }

    private static bool Lives(HousePlan house, double year, HouseTreePlan plan)
    {
        return house.From <= year && year < (house.Until ?? plan.Until);
    }

    private static string Year(double number)
    {
        return CharacterDate.NumberText(number);
    }
}
