// SplitSettings.cs
//
// WHAT: every choice of the "split into provinces" tool (step 10d): how
// many provinces, which method, the shape settings, the pinned centres, the
// border style, and the random draw.
//
// WHY: the planner (SplitPlanner.cs) and the window both need the same
// list of choices. The default values are the project owner's favourite
// settings from the slider gallery (spec, section 3.2): evenness 1,
// irregular borders 1, size variation 1, stretch 0, style "Clean steps".
//
// Every setting from 0 to 1 is a plain-word slider in the window.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>The two ways of dividing the land (spec, section 3).</summary>
public enum SplitMethod
{
    /// <summary>Every centre grows at once until the provinces meet (the default).</summary>
    GrowFromCentres,

    /// <summary>The land is halved again and again across its longest direction (pinned centres are ignored).</summary>
    StraightCuts,

    /// <summary>
    /// As StraightCuts, but each cut is bent (an arc or an S) and wavier:
    /// "straight cuts but less straight" (the project owner, after 0.15.0).
    /// Added last, so the numbers of the two older methods never change.
    /// </summary>
    CurvedCuts,
}

/// <summary>
/// A centre the user clicked on the map. Its province can get its own
/// border style. Example: <c>new PinnedCentre(new Position(10, 20), null)</c>
/// uses the style of all new borders.
/// </summary>
public sealed class PinnedCentre
{
    /// <summary>Creates a pinned centre.</summary>
    /// <param name="where">The centre, in map units.</param>
    /// <param name="ownStyle">The border style of its province, or null for the style of all new borders.</param>
    public PinnedCentre(Position where, TerrainStyle? ownStyle)
    {
        Where = where;
        OwnStyle = ownStyle;
    }

    /// <summary>The centre, in map units.</summary>
    public Position Where { get; }

    /// <summary>The border style of its province, or null for the style of all new borders.</summary>
    public TerrainStyle? OwnStyle { get; }
}

/// <summary>The choices of one split (see the file header). Change them with "with" copies or the init setters.</summary>
public sealed record SplitSettings
{
    /// <summary>The most provinces one split can make (more would take too long to preview).</summary>
    public const int MaximumCount = 500;

    /// <summary>
    /// True: the number of provinces follows from <see cref="AverageSize"/>;
    /// false: it is <see cref="Number"/> (spec, section 2.1).
    /// </summary>
    public bool ByAverageSize { get; init; }

    /// <summary>The exact number of provinces to make, from 2 to <see cref="MaximumCount"/>.</summary>
    public int Number { get; init; } = 10;

    /// <summary>The wished average size of a new province, in square map units (km²), above 0.</summary>
    public double AverageSize { get; init; } = 10000;

    /// <summary>Grow from centres (default) or straight cuts.</summary>
    public SplitMethod Method { get; init; } = SplitMethod.GrowFromCentres;

    /// <summary>From 0 to 1: how far centres move to the middle of their province (0 to 10 rounds of Lloyd relaxation). Default 1.</summary>
    public double Evenness { get; init; } = 1;

    /// <summary>From 0 to 1: how much smooth random noise bends the borders. Default 1.</summary>
    public double Irregular { get; init; } = 1;

    /// <summary>From 0 to 1: how different the provinces' sizes are. Default 1.</summary>
    public double SizeVariation { get; init; } = 1;

    /// <summary>From 0 to 1: how much provinces are stretched along <see cref="StretchDirection"/>. Default 0.</summary>
    public double Stretch { get; init; }

    /// <summary>The direction of the stretch, in degrees from 0 to 180 (0 = left to right, 90 = top to bottom).</summary>
    public double StretchDirection { get; init; }

    /// <summary>The random draw: "Re-roll" picks another number. The same number gives the same split.</summary>
    public int Seed { get; init; } = 1;

    /// <summary>The centres the user pinned (only used by "Grow from centres"). Empty by default.</summary>
    public IReadOnlyList<PinnedCentre> Pins { get; init; } = new List<PinnedCentre>();

    /// <summary>The style of all new borders, or null for straight borders. Default: "Clean steps".</summary>
    public TerrainStyle? Style { get; init; } = StyleRegistry.FindNewest("smooth-fractured");

    /// <summary>The roughness given to the styles, from 0 to 1 (0.5 is the approved look).</summary>
    public double Roughness { get; init; } = 0.5;

    /// <summary>The number of provinces to make in a province of this area.</summary>
    /// <param name="area">The area of the province, in square map units.</param>
    /// <returns>
    /// From 2 to <see cref="MaximumCount"/>, and never fewer than the pinned centres.
    /// Example: an area of 50,000 with an average size of 10,000 gives 5.
    /// </returns>
    public int CountFor(double area)
    {
        int count = Number;
        if (ByAverageSize)
        {
            double wished = Math.Round(area / AverageSize);
            count = wished > MaximumCount ? MaximumCount : (int)wished;
        }

        if (Method == SplitMethod.GrowFromCentres && Pins.Count > count)
        {
            count = Pins.Count;
        }

        return Math.Clamp(count, 2, MaximumCount);
    }

    /// <summary>Checks every setting.</summary>
    /// <exception cref="ArgumentException">When a setting is outside its range, with the reason in plain words.</exception>
    public void Check()
    {
        if (!ByAverageSize && (Number < 2 || Number > MaximumCount))
        {
            throw new ArgumentException("The number of provinces must be from 2 to " + MaximumCount + ".");
        }

        if (ByAverageSize && !(AverageSize > 0 && AverageSize < double.PositiveInfinity))
        {
            throw new ArgumentException("The average size must be a number above 0.");
        }

        CheckShare(Evenness, "evenness");
        CheckShare(Irregular, "irregular borders");
        CheckShare(SizeVariation, "size variation");
        CheckShare(Stretch, "stretch");
        CheckShare(Roughness, "roughness");
        if (!(StretchDirection >= 0 && StretchDirection <= 180))
        {
            throw new ArgumentException("The stretch direction must be from 0 to 180 degrees.");
        }

        ArgumentNullException.ThrowIfNull(Pins);
    }

    private static void CheckShare(double value, string name)
    {
        if (!(value >= 0 && value <= 1))
        {
            throw new ArgumentException("The " + name + " must be from 0 to 1.");
        }
    }
}
