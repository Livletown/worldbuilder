// BorderLines.cs
//
// WHAT: keeps the line of each border at each level of detail, computed the
// first time it is needed, and forgets a border's lines when it changes.
//
// WHY: a border is shared by the two provinces on its sides. Simplifying it
// once here, and giving both provinces the SAME simplified line, is what
// keeps them without gaps at every zoom (LineSimplifier.cs explains more).
// Keeping the results means panning costs nothing, and an edit only
// recomputes the few borders it touched.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Border lines per level of detail, computed on demand and kept (see the file header).</summary>
internal sealed class BorderLines
{
    private readonly ProvinceMap map;

    // Full lines (junctions included), by border ID.
    private readonly Dictionary<string, List<Position>> fullLines = new Dictionary<string, List<Position>>();

    // Simplified lines, by border ID, then by level.
    private readonly Dictionary<string, Dictionary<int, List<Position>>> simplified =
        new Dictionary<string, Dictionary<int, List<Position>>>();

    /// <summary>Creates an empty store for the borders of one map.</summary>
    /// <param name="map">The map whose borders are drawn.</param>
    public BorderLines(ProvinceMap map)
    {
        this.map = map;
    }

    /// <summary>The whole line of a border, junctions included (kept after the first call).</summary>
    /// <param name="borderId">An existing border's ID.</param>
    /// <returns>The positions; the caller must not change the list.</returns>
    public List<Position> FullLine(string borderId)
    {
        if (!fullLines.TryGetValue(borderId, out List<Position>? line))
        {
            line = map.FullLine(map.GetBorder(borderId));
            fullLines.Add(borderId, line);
        }

        return line;
    }

    /// <summary>The line of a border simplified for a level of detail (kept after the first call).</summary>
    /// <param name="borderId">An existing border's ID.</param>
    /// <param name="level">The level (see DetailLevels).</param>
    /// <returns>The positions, ends unchanged; the caller must not change the list.</returns>
    public List<Position> LineAt(string borderId, int level)
    {
        if (!simplified.TryGetValue(borderId, out Dictionary<int, List<Position>>? byLevel))
        {
            byLevel = new Dictionary<int, List<Position>>();
            simplified.Add(borderId, byLevel);
        }

        if (!byLevel.TryGetValue(level, out List<Position>? line))
        {
            if (byLevel.Count >= DetailLevels.KeptPerShape)
            {
                byLevel.Remove(DetailLevels.FarthestFrom(byLevel.Keys, level));
            }

            List<Position> full = FullLine(borderId);
            line = LineSimplifier.Simplify(full, DetailLevels.ToleranceOf(level));

            // Zoomed far in, nothing is removed: share the full line rather
            // than keep a second copy of the same positions.
            if (line.Count == full.Count)
            {
                line = full;
            }

            byLevel.Add(level, line);
        }

        return line;
    }

    /// <summary>Forgets everything kept for a border (after it changed or was removed).</summary>
    /// <param name="borderId">The border's ID.</param>
    public void Forget(string borderId)
    {
        fullLines.Remove(borderId);
        simplified.Remove(borderId);
    }

    /// <summary>
    /// Joins the border lines of a ring into one closed outline, each
    /// junction once (the same rule as the model's own outlines).
    /// </summary>
    /// <param name="ring">The ring: border steps walked in order.</param>
    /// <param name="lineOf">Gives a border's line (full or simplified) in its own direction.</param>
    /// <returns>A new list of positions; the last one connects back to the first.</returns>
    public static List<Position> RingOutline(ProvinceRing ring, Func<string, List<Position>> lineOf)
    {
        List<Position> outline = new List<Position>();
        foreach (BorderStep step in ring.Steps)
        {
            List<Position> line = lineOf(step.BorderId);

            // Every position but the last: the last is the next step's first.
            if (step.Reversed)
            {
                for (int i = line.Count - 1; i > 0; i--)
                {
                    outline.Add(line[i]);
                }
            }
            else
            {
                for (int i = 0; i < line.Count - 1; i++)
                {
                    outline.Add(line[i]);
                }
            }
        }

        return outline;
    }
}
