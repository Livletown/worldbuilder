// SpouseChoices.cs
//
// WHAT: whether the husbands and wives made by "Generate people" belong to a
// dynasty, and to which one (the project owner's wish, 0.92.0: rulers, and
// everyone else, should not only marry people without a dynasty).
//
// ONE RECORD FOR EVERY GENERATOR, so that a throne, houses and relatives follow
// the same choices. Who is found or made: SpouseDynasties.cs, and SpouseFinder.cs
// (subset 1.21) for people who exist already.

using System.Collections.Generic;

namespace Worldbuilder.Model.Generators;

/// <summary>Which dynasties the husbands and wives come from.</summary>
public enum SpouseSource
{
    /// <summary>The dynasties there are, and now and then a new one.</summary>
    AnyDynasty,

    /// <summary>Only dynasties of the map.</summary>
    MapDynasties,

    /// <summary>Only new dynasties: those of the map get no new member.</summary>
    NewDynasties,

    /// <summary>Only the dynasties picked by the user.</summary>
    Chosen,
}

/// <summary>The choices about husbands and wives (see the file header).</summary>
public sealed record SpouseChoices
{
    /// <summary>Nobody who marries in has a dynasty: the generators' usual way before 0.92.0.</summary>
    public static SpouseChoices WithoutDynasty { get; } = new SpouseChoices { Percent = 0 };

    /// <summary>What the window proposes at first (inferred: most lords marry other lords, some do not).</summary>
    public static SpouseChoices Usual { get; } = new SpouseChoices();

    /// <summary>How many of the husbands and wives come from a dynasty, in % (0 to 100).</summary>
    public int Percent { get; init; } = 75;

    /// <summary>Which dynasties.</summary>
    public SpouseSource Source { get; init; }

    /// <summary>For Chosen: the IDs of the dynasties.</summary>
    public IReadOnlyList<string> DynastyIds { get; init; } = new List<string>();

    /// <summary>True to look first for an unmarried person of the map who fits; only their marriage is new then.</summary>
    public bool MarryPeopleOfTheMap { get; init; } = true;

    /// <summary>
    /// True when the children of a ruler, or of the head of a house, stay in the ruler's dynasty even against
    /// the rule of the dynasties: those of a queen then belong to hers. False: they follow the rule.
    /// </summary>
    public bool ChildrenStayWithHeads { get; init; }
}
