// DetailLevels.cs
//
// WHAT: chooses how much detail borders are drawn with at a given zoom.
// Level k means "simplify borders with a tolerance of 2^k map units"
// (LineSimplifier in subset 1.1). Level 0 = 1 map unit, level -3 = 1/8,
// level 4 = 16 map units.
//
// WHY: design document, "Level of detail": zoomed out, borders are drawn
// with fewer positions. The level is chosen so the error stays under HALF
// A PIXEL, which the eye cannot see. Levels are powers of 2 so that a slow
// zoom reuses the same simplified lines for a while instead of making new
// ones at every wheel step (each level is computed once, then kept).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Picks a level of detail from the zoom (see the file header).</summary>
public static class DetailLevels
{
    /// <summary>The finest level (tolerance 2^-20 map units: in practice, every position kept).</summary>
    public const int Finest = -20;

    /// <summary>The coarsest level (tolerance 2^30 map units).</summary>
    public const int Coarsest = 30;

    /// <summary>The largest error allowed on screen, in pixels.</summary>
    public const double ErrorPixels = 0.5;

    /// <summary>
    /// The coarsest level whose tolerance is still at most half a pixel at this scale.
    /// </summary>
    /// <param name="scale">Pixels per map unit (<see cref="Viewport.Scale"/>), greater than 0.</param>
    /// <returns>A level between <see cref="Finest"/> and <see cref="Coarsest"/>.
    /// Example: scale 1 allows 0.5 map units, so level -1 (tolerance 0.5).
    /// Scale 0.01 allows 50 map units, so level 5 (tolerance 32).</returns>
    /// <exception cref="ArgumentException">When the scale is not greater than 0.</exception>
    public static int LevelFor(double scale)
    {
        if (!(scale > 0) || double.IsInfinity(scale))
        {
            throw new ArgumentException("The scale must be greater than 0.", nameof(scale));
        }

        double allowed = ErrorPixels / scale;

        // Walk the powers of 2 instead of using a logarithm: plain arithmetic,
        // exact (doubling and halving a power of 2 never rounds), and the
        // same on every computer.
        int level = 0;
        double tolerance = 1;
        while (tolerance > allowed && level > Finest)
        {
            tolerance /= 2;
            level--;
        }

        while (tolerance * 2 <= allowed && level < Coarsest)
        {
            tolerance *= 2;
            level++;
        }

        return level;
    }

    /// <summary>The tolerance of a level, in map units: 2 to the power of the level.</summary>
    /// <param name="level">A level between <see cref="Finest"/> and <see cref="Coarsest"/>.</param>
    /// <returns>The tolerance. Example: level 3 gives 8, level -1 gives 0.5.</returns>
    public static double ToleranceOf(int level)
    {
        int clamped = Math.Clamp(level, Finest, Coarsest);
        double tolerance = 1;
        for (int i = 0; i < clamped; i++)
        {
            tolerance *= 2;
        }

        for (int i = 0; i > clamped; i--)
        {
            tolerance /= 2;
        }

        return tolerance;
    }

    /// <summary>
    /// How many levels a province or border keeps at once. Zooming crosses
    /// a level every few wheel notches; keeping every level ever visited
    /// would let memory grow without end, so the one farthest from the
    /// current zoom is dropped (it is made again if the user zooms back).
    /// </summary>
    public const int KeptPerShape = 3;

    /// <summary>Among kept levels, the one farthest from a level (the one to drop first).</summary>
    /// <param name="kept">The levels kept now (at least one).</param>
    /// <param name="current">The level about to be added.</param>
    /// <returns>The level to drop. Ties: the finer one (it costs the most memory).</returns>
    public static int FarthestFrom(IEnumerable<int> kept, int current)
    {
        int? farthest = null;
        foreach (int level in kept)
        {
            if (farthest == null
                || Math.Abs(level - current) > Math.Abs(farthest.Value - current)
                || (Math.Abs(level - current) == Math.Abs(farthest.Value - current) && level < farthest.Value))
            {
                farthest = level;
            }
        }

        if (farthest == null)
        {
            throw new ArgumentException("At least one level must be kept.", nameof(kept));
        }

        return farthest.Value;
    }
}
