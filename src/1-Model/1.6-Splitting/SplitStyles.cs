// SplitStyles.cs
//
// WHAT: which border style a new border gets, and how much softer it is
// made on small provinces.
//
// WHICH STYLE (spec 4.2 to 4.4, decision card of 5 December 2026):
//   - every new border has the style of all new borders, unless a pinned
//     centre gave its province its own style;
//   - when the two provinces of a border want different styles: a
//     centre's own style beats the style of all new borders; between two
//     own styles, the rougher wins. Roughness order: none (straight) <
//     smooth < rule < river < clean steps < rough steps < fjords. Fjords
//     are rough steps plus fjords, so they come last (inferred). A custom
//     style comes between river and clean steps (inferred: nothing in the
//     spec places it); a tie is broken by the style's name, so the result
//     never depends on which province is named first.
//
// SOFTER BENDS ON SMALL PROVINCES (the owner's choice B, spec 4.5): the
// SIDEWAYS distances of a walk style (how far a line may wander from its
// guide, in both layers) are multiplied by
//     clamp(sqrt(area of the smaller province) / (4 x the big layer's max distance), 0.1, 1).
// Lengths ALONG the line (piece lengths, km between turns, fjord mouths)
// are kept in km. A first version shrank them too, which gave small split
// provinces finer steps than hand-drawn borders on the same map; the
// owner saw this as "not respecting the scale" (0.11.1). So a softened
// border has the same step sizes as any other border, only flatter.
// Only borders made by this tool are softened (inferred, not
// contradicted); everywhere else the styles keep their fixed km scale.
// A softened style is a new, unnamed version of the style, so its border
// keeps no recipe (SplitProvinceCommand.cs explains why).

using System;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>Chooses and softens the styles of new borders (see the file header).</summary>
public static class SplitStyles
{
    /// <summary>The style of the border between two new provinces.</summary>
    /// <param name="first">The first province's own style, or null when it has none.</param>
    /// <param name="second">The second province's own style, or null when it has none.</param>
    /// <param name="all">The style of all new borders (null: straight borders).</param>
    /// <returns>The style to use (null: straight). Example: (null, Rough steps, Clean steps) gives Rough steps.</returns>
    public static TerrainStyle? Choose(TerrainStyle? first, TerrainStyle? second, TerrainStyle? all)
    {
        if (first == null && second == null)
        {
            return all;
        }

        if (first == null || second == null)
        {
            return first ?? second;
        }

        double firstRank = Rank(first);
        double secondRank = Rank(second);
        if (firstRank != secondRank)
        {
            return firstRank > secondRank ? first : second;
        }

        return string.CompareOrdinal(first.Name, second.Name) >= 0 ? first : second;
    }

    /// <summary>How rough a style is, for <see cref="Choose"/>: higher is rougher.</summary>
    /// <param name="style">A style, or null for straight borders.</param>
    /// <returns>From 0 (straight) to 6 (fjords); 3.5 for any other style.</returns>
    public static double Rank(TerrainStyle? style)
    {
        if (style == null)
        {
            return 0;
        }

        switch (style.Name)
        {
            case "smooth":
                return 1;
            case "rule":
                return 2;
            case "river":
                return 3;
            case "smooth-fractured":
                return 4;
            case "noisy-fractured":
                return 5;
            case "fjords":
                return 6;
            default:
                return 3.5;
        }
    }

    /// <summary>The softening factor of spec 4.5 for a style on a border of small provinces.</summary>
    /// <param name="style">The style (only walk styles are softened).</param>
    /// <param name="smallerArea">The area of the smaller of the border's two provinces, in km².</param>
    /// <returns>From 0.1 to 1; 1 means "unchanged". Example: Clean steps (max distance 27 km) next to a 2,916 km² province gives 0.5.</returns>
    public static double SofteningOf(TerrainStyle? style, double smallerArea)
    {
        if (style is not WalkStyle walk || !(walk.Settings.Big.MaxDistance > 0))
        {
            return 1;
        }

        double across = Math.Sqrt(Math.Max(0, smallerArea));
        return PlainMath.Clamp(across / (4 * walk.Settings.Big.MaxDistance), 0.1, 1);
    }

    /// <summary>A copy of a walk style with its sideways distances multiplied (see the file header).</summary>
    /// <param name="style">The style.</param>
    /// <param name="factor">From 0.1 to 1; 1 gives the style itself.</param>
    /// <returns>The softened style (same name and version, for display), or the style itself when the factor is 1 or it is not a walk style.</returns>
    public static TerrainStyle? Soften(TerrainStyle? style, double factor)
    {
        if (style is not WalkStyle walk || factor >= 1)
        {
            return style;
        }

        WalkSettings settings = walk.Settings;
        WalkSettings softened = new WalkSettings
        {
            Big = SoftenLayer(settings.Big, factor),
            Small = SoftenLayer(settings.Small, factor),
            RoundCorners = settings.RoundCorners,
            Twist = settings.Twist,
            Fjords = settings.Fjords,
        };
        return new WalkStyle(walk.Name, walk.Version, walk.DisplayName, softened);
    }

    private static LayerSettings SoftenLayer(LayerSettings layer, double factor)
    {
        // Only the sideways distance shrinks: the piece length is a size along
        // the line, and keeping it in km keeps the map's scale (file header).
        return layer with { MaxDistance = layer.MaxDistance * factor };
    }
}
