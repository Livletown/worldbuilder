// IslandSettings.cs
//
// WHAT: every choice the island generator offers (step 13): how big, how
// lumpy and how stretched the island is, how many islands, how many
// provinces, which coast style, and the random draw.
//
// WHY ONE RECORD: the window keeps one value of it and changes one field
// at a time ("with" expressions), and the planner checks all the numbers
// in one place (Check) before using them.

using System;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Islands;

/// <summary>
/// The island generator's settings. Example:
/// <c>new IslandSettings { Radius = 120, IslandCount = 5, Provinces = 12 }</c>.
/// </summary>
public sealed record IslandSettings
{
    /// <summary>The most islands in one group.</summary>
    public const int MaximumIslands = 40;

    /// <summary>The most provinces made at once.</summary>
    public const int MaximumProvinces = 500;

    /// <summary>The main island's mean distance from its centre to its coast, in map units (above 0).</summary>
    public double Radius { get; init; } = 100;

    /// <summary>How lumpy the outline is, from 0 (an ellipse) to 1 (deep bays and long capes).</summary>
    public double Irregularity { get; init; } = 0.6;

    /// <summary>How stretched the island is, from 0 (round) to 1 (about four times longer than wide).</summary>
    public double Elongation { get; init; }

    /// <summary>The direction of the stretch, in degrees from 0 to 180 (0: left to right, 90: top to bottom).</summary>
    public double Direction { get; init; }

    /// <summary>How many islands: 1 for one island, more for a group (archipelago) round the main one.</summary>
    public int IslandCount { get; init; } = 1;

    /// <summary>
    /// How many provinces in all the islands together (1 or more). They are
    /// shared out by area, with at least one per island, so a group of 3
    /// islands has at least 3 provinces whatever this says. An island too
    /// thin for its share stays one province.
    /// </summary>
    public int Provinces { get; init; } = 1;

    /// <summary>The coast's terrain style, or null to keep the outline as generated (smooth).</summary>
    public TerrainStyle? CoastStyle { get; init; } = StyleRegistry.FindNewest("noisy-fractured");

    /// <summary>The coast style's roughness, from 0 to 1.</summary>
    public double Roughness { get; init; } = 0.5;

    /// <summary>The style of the borders between the provinces of an island, or null for plain lines.</summary>
    public TerrainStyle? InlandStyle { get; init; } = StyleRegistry.FindNewest("smooth-fractured");

    /// <summary>The random draw: another seed gives other islands with the same settings ("Re-roll").</summary>
    public int Seed { get; init; } = 1;

    /// <summary>Checks every setting.</summary>
    /// <exception cref="ArgumentException">When a setting is outside its range, with the reason in plain words.</exception>
    public void Check()
    {
        if (!(Radius > 0 && Radius < 1e7))
        {
            throw new ArgumentException("The island size must be a number above 0.");
        }

        CheckShare(Irregularity, "irregularity");
        CheckShare(Elongation, "elongation");
        CheckShare(Roughness, "roughness");
        if (!(Direction >= 0 && Direction <= 180))
        {
            throw new ArgumentException("The direction must be from 0 to 180 degrees.");
        }

        if (IslandCount < 1 || IslandCount > MaximumIslands)
        {
            throw new ArgumentException("The number of islands must be from 1 to " + MaximumIslands + ".");
        }

        if (Provinces < 1 || Provinces > MaximumProvinces)
        {
            throw new ArgumentException("The number of provinces must be from 1 to " + MaximumProvinces + ".");
        }
    }

    private static void CheckShare(double value, string name)
    {
        // "!(a && b)" is also true for NaN (not a number), which must be refused too.
        if (!(value >= 0 && value <= 1))
        {
            throw new ArgumentException("The " + name + " must be from 0 to 1.");
        }
    }
}
