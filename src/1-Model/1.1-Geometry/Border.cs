// Border.cs
//
// WHAT: one border line between two junction points. It is stored once and
// shared by the provinces on both of its sides.
//
// WHY: see design decision 6 (shared borders: no gaps, no overlaps, exact SVG).
//
// The line itself: the border goes from its start point, through the
// positions of InnerLine in order, to its end point. The start and end
// positions are NOT repeated in InnerLine: they are read from the two
// MapPoints, so they can never disagree with them.
//
// A border may start and end at the same point (a "loop"), for example the
// whole coast of a small island. A loop needs at least 2 inner positions,
// otherwise it would enclose no area.
//
// The terrain-style recipe that produced the line (rough guide, style, seed)
// lives in subset 1.2 (BorderRecipe), because geometry must not know about
// styles. The map document links the two by the border's ID.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// A border line between two junction points.
/// Example: a straight border from point A to point B has an empty inner line;
/// a wiggly one has many inner positions.
/// </summary>
public sealed class Border
{
    /// <summary>Creates a border.</summary>
    /// <param name="id">Stable ID, normally made by <see cref="StableIds.NewBorderId"/>.</param>
    /// <param name="startPointId">ID of the <see cref="MapPoint"/> where the line starts.</param>
    /// <param name="endPointId">ID of the point where the line ends (may equal the start for a loop).</param>
    /// <param name="innerLine">Positions between start and end, in order. Copied.</param>
    /// <param name="extras">Fields from newer file versions (null means none).</param>
    public Border(string id, string startPointId, string endPointId, IEnumerable<Position> innerLine, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(startPointId);
        ArgumentNullException.ThrowIfNull(endPointId);
        ArgumentNullException.ThrowIfNull(innerLine);
        Id = id;
        StartPointId = startPointId;
        EndPointId = endPointId;
        // A copy, so that whoever built the list cannot change the border later.
        InnerLine = new List<Position>(innerLine);
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The border's stable ID, unique in the map.</summary>
    public string Id { get; }

    /// <summary>ID of the point where the line starts.</summary>
    public string StartPointId { get; }

    /// <summary>ID of the point where the line ends.</summary>
    public string EndPointId { get; }

    /// <summary>The positions between start and end, in drawing order.</summary>
    public IReadOnlyList<Position> InnerLine { get; }

    /// <summary>True when the border starts and ends at the same point (a closed loop).</summary>
    public bool IsLoop
    {
        get { return StartPointId == EndPointId; }
    }

    /// <summary>Fields written by a newer version of the app, kept unchanged.</summary>
    public ExtraFields Extras { get; }
}
