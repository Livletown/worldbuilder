// ShapeToPlace.cs
//
// WHAT: one province outline to put on the map at a new place (step 10c):
// which province it is (an existing one being moved, scaled or rotated, or
// a new copy being pasted), and its outline at the new place.
//
// A province with a hole (a lake, or an island province inside it) also
// gives its holes: the rings that are its inner edges, moved with it
// (fix after 0.41.0: before, such a province could not be moved at all,
// so a selection holding one, typically a sea or a lake around islands,
// was always refused).
//
// WHY A SMALL CLASS: ProvinceMap.PlaceShapes places several outlines at
// once (moving a whole selection is one edit), and each needs these
// facts together. Example: moving "pv-a" 10 units right is
// new ShapeToPlace("pv-a", outlineShiftedBy10, "", ExtraFields.None);
// the name and extras are only used for a NEW province (a pasted copy):
// an existing province keeps its own.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>An outline to place on the map for one province (see the file header).</summary>
public sealed class ShapeToPlace
{
    /// <summary>Creates the description.</summary>
    /// <param name="provinceId">An existing province (moved) or a new, unused ID (a pasted copy).</param>
    /// <param name="outline">The outline at its new place, at least 3 positions; it may repeat its first position at the end. Copied.</param>
    /// <param name="name">The name of a NEW province (ignored for an existing one).</param>
    /// <param name="extras">The extra fields of a NEW province (ignored for an existing one); null for none.</param>
    /// <param name="holes">The province's holes at the new place (each at least 3 positions, inside the outline);
    /// null or empty for none. Copied.</param>
    /// <exception cref="ArgumentException">When the outline or a hole has fewer than 3 positions.</exception>
    public ShapeToPlace(string provinceId, IEnumerable<Position> outline, string name, ExtraFields? extras = null,
        IEnumerable<IEnumerable<Position>>? holes = null)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentNullException.ThrowIfNull(name);
        List<IReadOnlyList<Position>> holeCopies = new List<IReadOnlyList<Position>>();
        if (holes != null)
        {
            foreach (IEnumerable<Position> hole in holes)
            {
                holeCopies.Add(OpenCopy(hole, nameof(holes)));
            }
        }

        ProvinceId = provinceId;
        Outline = OpenCopy(outline, nameof(outline));
        Holes = holeCopies;
        Name = name;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The province's ID.</summary>
    public string ProvinceId { get; }

    /// <summary>The outline at the new place, NOT repeating its first position at the end.</summary>
    public IReadOnlyList<Position> Outline { get; }

    /// <summary>The holes at the new place (each NOT repeating its first position at the end); empty for none.</summary>
    public IReadOnlyList<IReadOnlyList<Position>> Holes { get; }

    /// <summary>The name for a new province.</summary>
    public string Name { get; }

    /// <summary>The extra fields for a new province.</summary>
    public ExtraFields Extras { get; }

    /// <summary>The outline closed: its first position repeated at the end (as AddLine wants it).</summary>
    /// <returns>A new list.</returns>
    public List<Position> ClosedOutline()
    {
        List<Position> closed = new List<Position>(Outline);
        closed.Add(Outline[0]);
        return closed;
    }

    /// <summary>Every ring closed (first position repeated at the end): the outline first, then the holes.</summary>
    /// <returns>New lists, one per ring.</returns>
    public List<List<Position>> ClosedRings()
    {
        List<List<Position>> rings = new List<List<Position>>();
        rings.Add(ClosedOutline());
        foreach (IReadOnlyList<Position> hole in Holes)
        {
            List<Position> closed = new List<Position>(hole);
            closed.Add(hole[0]);
            rings.Add(closed);
        }

        return rings;
    }

    // A copy of a ring without its first position repeated at the end;
    // refused when fewer than 3 positions are left.
    private static List<Position> OpenCopy(IEnumerable<Position> ring, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(ring, parameterName);
        List<Position> copy = new List<Position>(ring);
        if (copy.Count > 1 && copy[0] == copy[copy.Count - 1])
        {
            copy.RemoveAt(copy.Count - 1);
        }

        if (copy.Count < 3)
        {
            throw new ArgumentException("An outline needs at least 3 different positions.", parameterName);
        }

        return copy;
    }
}
