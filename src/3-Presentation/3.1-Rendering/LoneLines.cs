// LoneLines.cs
//
// WHAT: the lines of the map that belong to no province ("lone" borders),
// and their loose ends, ready to draw.
//
// WHY: step 6b. A line drawn in empty space that does not (yet) close an
// area is no province's border, so the province drawing never showed it:
// the user could not see it, nor finish it into a province. Lone lines are
// drawn on top of the map in their own colour, with a dot on each loose end
// (a junction where only one border ends), where the pen can continue.
//
// Speed: after every edit, the whole list is found again (one look at each
// border's two sides, a few milliseconds on 10,000 provinces); only the
// lone lines themselves, usually few, are kept as positions.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The lone lines of a map and their loose ends (see the file header).</summary>
public sealed class LoneLines
{
    private readonly List<List<Position>> lines = new List<List<Position>>();
    private readonly List<Position> looseEnds = new List<Position>();

    /// <summary>The lone lines, each as its whole line (junctions included).</summary>
    public IReadOnlyList<IReadOnlyList<Position>> Lines
    {
        get { return lines; }
    }

    /// <summary>The loose ends of lone lines: junctions where only one border ends.</summary>
    public IReadOnlyList<Position> LooseEnds
    {
        get { return looseEnds; }
    }

    /// <summary>Finds the lone lines of a map again (after it was shown or edited).</summary>
    /// <param name="map">The map, or null for none.</param>
    public void Refresh(ProvinceMap? map)
    {
        lines.Clear();
        looseEnds.Clear();
        if (map == null)
        {
            return;
        }

        foreach (string borderId in map.FindLoneBorderIds())
        {
            Border border = map.GetBorder(borderId);
            lines.Add(map.FullLine(border));
            AddIfLoose(map, border.StartPointId);
            if (border.EndPointId != border.StartPointId)
            {
                AddIfLoose(map, border.EndPointId);
            }
        }
    }

    private void AddIfLoose(ProvinceMap map, string pointId)
    {
        if (map.BorderCountAt(pointId) == 1)
        {
            looseEnds.Add(map.GetPoint(pointId).Position);
        }
    }
}
