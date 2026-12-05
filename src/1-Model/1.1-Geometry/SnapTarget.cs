// SnapTarget.cs
//
// WHAT: the answer to "what would this position snap to?": nothing, an
// existing junction point, or a place on an existing border.
//
// WHY: the drawing tools (step 4) must show the user, before they click,
// where the line will really start or end. The same rules are used by
// BorderGraph.AddLine, so what is shown is what happens.

namespace Worldbuilder.Model.Geometry;

/// <summary>What kind of thing a position snaps to.</summary>
public enum SnapKind
{
    /// <summary>Nothing is near: a new point would be made exactly here.</summary>
    None,

    /// <summary>An existing junction point is near: it would be reused.</summary>
    Point,

    /// <summary>An existing border is near: it would be split here by a new junction.</summary>
    Border,
}

/// <summary>
/// Where a position snaps to. Example: a click 0.3 units from junction "pt-a",
/// with a snap distance of 1, gives Kind = Point, PointId = "pt-a", and Where =
/// the junction's position.
/// </summary>
/// <param name="Kind">What was found.</param>
/// <param name="Where">The snapped position (the original position when Kind is None).</param>
/// <param name="PointId">The junction's ID when Kind is Point, otherwise null.</param>
/// <param name="BorderId">The border's ID when Kind is Border, otherwise null.</param>
public readonly record struct SnapTarget(SnapKind Kind, Position Where, string? PointId, string? BorderId)
{
    /// <summary>Nothing near: the position stays where it is.</summary>
    /// <param name="where">The original position.</param>
    /// <returns>A target of kind None.</returns>
    public static SnapTarget Nothing(Position where)
    {
        return new SnapTarget(SnapKind.None, where, null, null);
    }

    /// <summary>Snaps to an existing junction point.</summary>
    /// <param name="where">The point's position.</param>
    /// <param name="pointId">The point's ID.</param>
    /// <returns>A target of kind Point.</returns>
    public static SnapTarget ToPoint(Position where, string pointId)
    {
        return new SnapTarget(SnapKind.Point, where, pointId, null);
    }

    /// <summary>Snaps to the nearest place on a border.</summary>
    /// <param name="where">The nearest position on the border.</param>
    /// <param name="borderId">The border's ID.</param>
    /// <returns>A target of kind Border.</returns>
    public static SnapTarget ToBorder(Position where, string borderId)
    {
        return new SnapTarget(SnapKind.Border, where, null, borderId);
    }
}
