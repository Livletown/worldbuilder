// DrawLineCommand.cs
//
// WHAT: the command "draw a line": adds a drawn line to the map. Crossing
// a province splits it; a closed line makes a new province
// (ProvinceMap.AddLine in 1.1 has all the rules). With a terrain style
// (step 5), the drawn stroke is first turned into a natural-looking line.
//
// WHY: the pen tool (subset 3.2) turns a mouse stroke into this command.
//
// Styled lines, step by step:
//  1. the stroke's ends are snapped first, exactly as AddLine will snap
//     them, so the styled line starts and ends on the same junctions;
//  2. the style generates the final line from the stroke (the "guide");
//     if it crosses more existing borders than the stroke did, it is
//     made calmer (BorderCrossingCounter.cs);
//  3. the final line is added like any drawn line, with a smaller snap
//     distance so its own fine details are not glued together;
//  4. if it became exactly one new border, identical to the generated line,
//     that border gets a recipe (guide, style, version, roughness, seed:
//     decision 8b). If it was cut into several borders (it crossed or
//     joined other lines on the way), each piece gets the part of the
//     recipe between its ends (RecipePieces.cs), so a later resize can
//     generate it again instead of stretching it.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Draws one line. Example: <c>new DrawLineCommand(positions, 2.0)</c> where
/// 2.0 is the snap distance in map units; add a <see cref="BorderStyleChoice"/>
/// for a styled border.
/// </summary>
public sealed class DrawLineCommand : IMapCommand, IMakesRecipes
{
    private readonly List<Position> line;
    private readonly double snapDistance;
    private readonly BorderStyleChoice? style;
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();
    private int usedSeed;  // the seed of the generated line (another one is tried when the first does not fit)

    /// <summary>Prepares the command (the positions are copied).</summary>
    /// <param name="line">The drawn positions, in map units, at least 2.</param>
    /// <param name="snapDistance">Positions closer than this join existing points and borders; greater than 0.</param>
    /// <param name="style">A terrain style for the line, or null to keep the line exactly as drawn.</param>
    /// <exception cref="ArgumentException">Fewer than 2 positions, or a snap distance that is not above 0.</exception>
    public DrawLineCommand(IReadOnlyList<Position> line, double snapDistance, BorderStyleChoice? style = null)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.Count < 2)
        {
            throw new ArgumentException("A line needs at least 2 positions.", nameof(line));
        }

        if (!(snapDistance > 0) || double.IsInfinity(snapDistance))
        {
            throw new ArgumentException("The snap distance must be a number above 0.", nameof(snapDistance));
        }

        this.line = new List<Position>(line);
        this.snapDistance = snapDistance;
        this.style = style;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return style == null ? "Draw line" : "Draw " + style.Style.DisplayName.ToLowerInvariant(); }
    }

    /// <summary>
    /// The roughness really used by the last Apply: lower than chosen when
    /// the styled line had to be calmed to stay clear of other borders, 0
    /// when the stroke was kept as drawn. Null for an unstyled line.
    /// </summary>
    public double? UsedRoughness { get; private set; }

    /// <inheritdoc/>
    public IReadOnlyList<BorderRecipe> MadeRecipes
    {
        get { return madeRecipes; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        madeRecipes.Clear();
        UsedRoughness = null;
        if (style == null)
        {
            return map.AddLine(line, snapDistance).RefusalReason;
        }

        // 1. Snap the ends now, so the styled line ends where AddLine will end it.
        List<Position> guide = new List<Position>(line);
        // A stroke ending near its own start is closed (as AddLine would do).
        bool closed = SegmentMath.Distance(guide[0], guide[guide.Count - 1]) <= snapDistance;
        guide[0] = map.FindSnapTarget(guide[0], snapDistance).Where;
        guide[guide.Count - 1] = closed ? guide[0] : map.FindSnapTarget(guide[guide.Count - 1], snapDistance).Where;

        // 2. Generate. If the styled line crosses more existing borders than
        //    the stroke itself, it would cut unexpected slivers: first try
        //    five other random patterns (seeds) at the chosen roughness, then
        //    halve the roughness (twice), then keep the stroke as drawn.
        //    The seed that worked is the one stored in the recipe.
        //    The fine snap distance is at most 0.01 map units, whatever
        //    the zoom (FineSnap.cs explains the bug this fixed).
        double fineSnap = FineSnap.From(snapDistance);
        int strokeCrossings = BorderCrossingCounter.Count(map, guide, fineSnap);
        double roughness = style.Roughness;
        List<Position> final = guide;
        usedSeed = style.Seed;
        for (int attempt = 0; attempt < 8 && roughness > 0; attempt++)
        {
            int seed = attempt < 6 ? unchecked(style.Seed + attempt) : style.Seed;
            List<Position> candidate = style.Style.Generate(guide, roughness, seed);
            // The line must also not come so close to itself that AddLine
            // would glue two of its parts together.
            double gap = 2 * fineSnap;
            if (BorderCrossingCounter.Count(map, candidate, fineSnap) <= strokeCrossings
                && CrossingFinder.FindSelfCrossings(candidate, gap).Count == 0)
            {
                final = candidate;
                usedSeed = seed;
                break;
            }

            if (attempt >= 5)
            {
                roughness = attempt < 7 ? roughness / 2 : 0;
            }
        }

        UsedRoughness = final == guide ? 0 : roughness;

        // 3. Add.
        //    The ends are already exactly on their junctions, so a much
        //    smaller snap distance (FineSnap) is used: generated details (a narrow
        //    fjord, two close bends) are often closer together than the
        //    pen's snap distance and must not be glued to each other.
        ProvinceChanges changes = map.AddLine(final, fineSnap);
        if (changes.WasRefused)
        {
            return changes.RefusalReason;
        }

        // 4. The recipe for a border that is the whole, uncut line. A piece
        //    of the line (cut where it crosses other borders) gets the part
        //    of the guide between its ends (RecipePieces.cs: without it, a
        //    later resize stretches the piece's details). The added borders
        //    can also include pieces of old borders that the new line's
        //    ends cut; those never match the generated line.
        // The recipe of the whole line, before it has a border: the ID is a
        // stand-in, never stored (each piece's recipe gets its own ID).
        BorderRecipe wholeRecipe = new BorderRecipe(StandInId, guide, style.Style.Name, style.Style.Version, UsedRoughness.Value, usedSeed);
        RecipePieceIndex pieces = new RecipePieceIndex(new[] { (wholeRecipe, final) });
        foreach (string borderId in changes.Borders.AddedBorderIds)
        {
            List<Position> added = map.FullLine(map.GetBorder(borderId));
            BorderRecipe? made = SameLine(added, final)
                ? new BorderRecipe(borderId, guide, style.Style.Name, style.Style.Version, UsedRoughness.Value, usedSeed)
                : (UsedRoughness.Value > 0 ? pieces.Find(borderId, added) : null);
            if (made != null)
            {
                madeRecipes.Add(made);
            }
        }

        return null;
    }

    // The stand-in border ID of the whole line's recipe (see step 4).
    private const string StandInId = "whole-line";

    private static bool SameLine(List<Position> first, List<Position> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (first[i] != second[i])
            {
                return false;
            }
        }

        return true;
    }
}
