// RecipePieceIndexJoins.cs
//
// WHAT: another part of RecipePieceIndex ("partial class"): finding the
// recipe of a border in either direction, and of a border that is made of
// SEVERAL pieces joined end to end (0.17.2).
//
// WHY (the project owner: "a border should not lose its style at all"):
// a border can be made of parts of several old borders. Example: half of
// a styled island, moved away alone. Its outline was a piece of the coast
// plus the line that cut the island; at its new place nothing touches it,
// so those two parts become ONE border (a junction joins only three or
// more borders). That border is a piece of no single old line, so before
// 0.17.2 it got no recipe, and the next resize stretched it.
//
// HOW (plain steps):
//   1. the border's line is cut at every position that was an end of one
//      of the styled lines (an old junction);
//   2. each part is looked up on its own, in either direction (a part
//      gets the piece of the guide between its ends, RecipePieces.cs);
//   3. if the parts found cover at least half of the border's length, the
//      border gets a recipe: the guides of the parts one after the other
//      (a part found nowhere, such as a plain border, is its own guide),
//      with the style, roughness and seed of the longest part found.
//      Parts drawn in another style are then made again in that style:
//      better than losing the style of all of them.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Recipes of borders found in either direction, or joined from pieces (see the file header).</summary>
public sealed partial class RecipePieceIndex
{
    /// <summary>
    /// The recipe of a border that is a piece of one of the lines, in either
    /// direction, or made of several such pieces joined end to end; null
    /// when less than half of its length comes from styled lines. A joined
    /// border takes the style of its longest part: parts drawn in another
    /// style are made again in that one (see the file header).
    /// </summary>
    /// <param name="borderId">The border, for the new recipe.</param>
    /// <param name="line">The border's line, from its start to its end.</param>
    /// <returns>The recipe (its guide runs from the border's start to its end), or null.</returns>
    public BorderRecipe? FindEitherWay(string borderId, IReadOnlyList<Position> line)
    {
        System.ArgumentNullException.ThrowIfNull(borderId);
        System.ArgumentNullException.ThrowIfNull(line);
        return OnePieceEitherWay(borderId, line) ?? JoinedPieces(borderId, line);
    }

    // A piece of one line, forwards, or backwards (then its guide is turned round).
    private BorderRecipe? OnePieceEitherWay(string borderId, IReadOnlyList<Position> line)
    {
        BorderRecipe? forward = Find(borderId, line);
        if (forward != null)
        {
            return forward;
        }

        List<Position> backwards = new List<Position>(line);
        backwards.Reverse();
        BorderRecipe? turned = Find(borderId, backwards);
        if (turned == null)
        {
            return null;
        }

        List<Position> guide = new List<Position>(turned.Guide);
        guide.Reverse();
        return new BorderRecipe(borderId, guide, turned.StyleName, turned.StyleVersion, turned.Roughness, turned.Seed,
            turned.Extras);
    }

    // Steps 1 to 3 of the file header.
    private BorderRecipe? JoinedPieces(string borderId, IReadOnlyList<Position> line)
    {
        List<List<Position>> parts = CutAtOldJunctions(line);
        if (parts.Count < 2)
        {
            return null;
        }

        // First each part's recipe (or none), and the longest part found.
        List<BorderRecipe?> found = new List<BorderRecipe?>();
        BorderRecipe? longest = null;
        double longestLength = 0;
        double foundLength = 0;
        double total = 0;
        foreach (List<Position> part in parts)
        {
            double length = LengthOf(part);
            total += length;
            BorderRecipe? recipe = OnePieceEitherWay(borderId, part);
            found.Add(recipe);
            if (recipe != null)
            {
                foundLength += length;
                if (length > longestLength)
                {
                    longestLength = length;
                    longest = recipe;
                }
            }
        }

        if (longest == null || foundLength < total / 2)
        {
            return null;
        }

        // Then the guide: each part's guide; a part found nowhere is
        // simplified first (StyleRoutes.cs), so its old details are not
        // doubled by the style's own when it is made again.
        List<Position> guide = new List<Position>();
        for (int i = 0; i < parts.Count; i++)
        {
            IReadOnlyList<Position> partGuide = found[i]?.Guide ?? StyleRoutes.FromLine(parts[i],
                StyleRoutes.Tolerance(StyleRegistry.Find(longest.StyleName, longest.StyleVersion), longest.Roughness, parts[i], RecipePieces.EndTolerance));
            // Each part starts where the one before ended: that position once.
            for (int k = guide.Count == 0 ? 0 : 1; k < partGuide.Count; k++)
            {
                guide.Add(partGuide[k]);
            }
        }

        if (guide.Count < 2)
        {
            return null;
        }

        return new BorderRecipe(borderId, guide, longest.StyleName, longest.StyleVersion, longest.Roughness, longest.Seed,
            longest.Extras);
    }

    // The line cut at its inner positions that were an end of a styled line.
    private List<List<Position>> CutAtOldJunctions(IReadOnlyList<Position> line)
    {
        List<List<Position>> parts = new List<List<Position>>();
        List<Position> current = new List<Position> { line[0] };
        for (int k = 1; k < line.Count; k++)
        {
            current.Add(line[k]);
            if (k < line.Count - 1 && lineEnds.Contains(line[k]))
            {
                parts.Add(current);
                current = new List<Position> { line[k] };
            }
        }

        parts.Add(current);
        return parts;
    }

    private static double LengthOf(IReadOnlyList<Position> line)
    {
        double length = 0;
        for (int i = 0; i < line.Count - 1; i++)
        {
            length += SegmentMath.Distance(line[i], line[i + 1]);
        }

        return length;
    }
}
