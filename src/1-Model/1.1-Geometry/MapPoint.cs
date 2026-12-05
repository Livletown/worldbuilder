// MapPoint.cs
//
// WHAT: a point where borders start and end (a "junction"), such as the spot
// where three provinces meet.
//
// WHY: borders are stored once and shared by both neighbouring provinces
// (design decision 6). Borders meet at these points; a border refers to its
// two end points by ID instead of copying their positions, so moving a point
// moves the ends of every border attached to it.

using System;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// A junction point of the border network.
/// Example: <c>new MapPoint("pt-0a1b2c3d4e5f", new Position(50, 0))</c>.
/// </summary>
public sealed class MapPoint
{
    /// <summary>Creates a point.</summary>
    /// <param name="id">Stable ID, normally made by <see cref="StableIds.NewPointId"/>.</param>
    /// <param name="position">Where the point is.</param>
    /// <param name="extras">Fields from newer file versions (null means none).</param>
    public MapPoint(string id, Position position, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        Id = id;
        Position = position;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The point's stable ID, unique in the map.</summary>
    public string Id { get; }

    /// <summary>Where the point is on the map.</summary>
    public Position Position { get; }

    /// <summary>Fields written by a newer version of the app, kept unchanged.</summary>
    public ExtraFields Extras { get; }
}
