// GuideBends.cs
//
// WHAT: counts how many straight pieces a guide has once wiggles smaller
// than 0.5 % of its length are ignored: 1 for a line drawn straight across,
// more for a guide that already follows the big shape of the border.
//
// WHY: the fitted styles (FittedStyle.CoarseOffset) add the big bays,
// headlands and bulges that a coarse guide leaves out, so they must know
// how coarse the guide is. Hand tremor is removed before, by the pen
// (ToolSettings.GuideSimplifyPixels), so the guides stored in a map have
// only the bends a person drew on purpose.
//
// Limits (known): the count is a whole number, so moving one guide corner
// across the tolerance changes the big shapes completely (another random
// pattern), not slightly. A smooth curve counts as many pieces, so it gets
// few big shapes: the person drew the big shape themselves.
//
// PART OF EVERY FITTED STYLE'S RECIPE: the fitted lines depend on this
// count. Never change this number or this method for a released style
// version; a new counting method needs new style versions.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Counts a guide's straight pieces (see the file header).</summary>
public static class GuideBends
{
    /// <summary>The simplifying tolerance, as a part of the guide length.</summary>
    public const double TolerancePart = 0.005;

    /// <summary>Counts the pieces of a guide.</summary>
    /// <param name="guide">The guide as drawn, at least 2 positions.</param>
    /// <param name="length">The guide's length, more than 0.</param>
    /// <returns>1 or more. Example: (0,0) (500,1) (1000,0) gives 1; a zigzag
    /// with 4 clear corners gives 5.</returns>
    public static int Count(IReadOnlyList<Position> guide, double length)
    {
        ArgumentNullException.ThrowIfNull(guide);
        int pieces = LineSimplifier.Simplify(guide, length * TolerancePart).Count - 1;
        return Math.Max(1, pieces);
    }
}
