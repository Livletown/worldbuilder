// HouseTreePlan.cs
//
// WHAT: the tree of houses the user defines in "Generate people > Houses": one
// row for each house, one row for each wedding between two houses.
//
// WHERE A HOUSE COMES FROM:
//   - nothing: a new founder;
//   - one house: a younger son of it leaves and founds the new one (a branch);
//   - two houses: their wedding, in the year of the founding; the children of the
//     couple begin the new house.
// These are the three cases a dynasty of the map can have too (Lineage.cs).
//
// A HOUSE OF THE MAP is a row with DynastyId: others can come from it and marry
// into it. Its own people stay as they are.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.HouseTrees;

/// <summary>How many people of a house are made.</summary>
public enum HouseFullness
{
    /// <summary>The heads of the house, with their husbands and wives.</summary>
    HeadsOnly,

    /// <summary>The same, with all the children of the heads.</summary>
    HeadsAndChildren,

    /// <summary>Everyone: the younger children marry and have children too.</summary>
    Everyone,
}

/// <summary>One house of the tree (see the file header).</summary>
/// <param name="Key">A name for this row, so that others can refer to it; never shown.</param>
public sealed record HousePlan(string Key)
{
    /// <summary>The name, or "" to take one from the name lists.</summary>
    public string Name { get; init; } = "";

    /// <summary>The dynasty of the map this row stands for, or null for a new house.</summary>
    public string? DynastyId { get; init; }

    /// <summary>The year of the founding (not used for a house of the map).</summary>
    public double From { get; init; }

    /// <summary>The year in which the last one dies, or null when the house goes on after the end of the tree.</summary>
    public double? Until { get; init; }

    /// <summary>The row of the house it comes from, or null.</summary>
    public string? FirstParent { get; init; }

    /// <summary>The row of the second house, for a house born of a wedding, or null.</summary>
    public string? SecondParent { get; init; }

    /// <summary>How many people are made.</summary>
    public HouseFullness Fullness { get; init; } = HouseFullness.HeadsAndChildren;
}

/// <summary>A wedding between two houses of the tree, besides those that found a house.</summary>
/// <param name="FirstHouse">The row of one house.</param>
/// <param name="SecondHouse">The row of the other house.</param>
/// <param name="Year">When.</param>
public sealed record WeddingPlan(string FirstHouse, string SecondHouse, double Year);

/// <summary>The whole tree.</summary>
/// <param name="Houses">The houses, in any order.</param>
/// <param name="Weddings">The weddings, in any order.</param>
/// <param name="Until">The last year made.</param>
public sealed record HouseTreePlan(IReadOnlyList<HousePlan> Houses, IReadOnlyList<WeddingPlan> Weddings, double Until);

/// <summary>All that is needed to make the people.</summary>
/// <param name="Book">The map's characters.</param>
/// <param name="Plan">The tree.</param>
/// <param name="Settings">The people, their names and which children come first; Around is set for each house.</param>
/// <param name="Seed">The seed.</param>
public sealed record HouseTreeRequest(CharacterBook Book, HouseTreePlan Plan, LineSettings Settings, long Seed);

/// <summary>What became of one house.</summary>
/// <param name="Key">Its row.</param>
/// <param name="DynastyId">The dynasty made (or the one of the map); null when it could not be made.</param>
/// <param name="HeadIds">Its heads, one after the other.</param>
/// <param name="Problem">Why it could not be made as asked, or "".</param>
public sealed record MadeHouse(string Key, string? DynastyId, IReadOnlyList<string> HeadIds, string Problem);

/// <summary>What became of one wedding.</summary>
/// <param name="Plan">The wedding asked for.</param>
/// <param name="Marriage">The marriage, or null when it could not be made.</param>
/// <param name="Problem">Why not, or "".</param>
public sealed record MadeWedding(WeddingPlan Plan, Marriage? Marriage, string Problem);

/// <summary>The tree with its people; nothing is added to the map yet.</summary>
/// <param name="Seed">The seed used.</param>
/// <param name="Additions">Everything to add to the map.</param>
/// <param name="Preview">The map's characters with all of it added.</param>
/// <param name="Houses">One for each house, in the order of the plan.</param>
/// <param name="Weddings">One for each wedding, in the order of the plan.</param>
/// <param name="Notes">Remarks for the user.</param>
public sealed record HouseTree(long Seed, BookAdditions Additions, CharacterBook Preview, IReadOnlyList<MadeHouse> Houses,
    IReadOnlyList<MadeWedding> Weddings, IReadOnlyList<string> Notes);
