// SheetPlan.cs
//
// WHAT: a sheet of paper planned in advance: what lies inside the frame, and
// how large the frame's ornaments are.
//
// WHY: on screen the sheet is as large as the land and the drawings on it. An
// exported picture in the cartographer style also needs empty sea round the
// land, or a frame round one part of the map, so it says the size itself.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>A sheet planned in advance (see the file header).</summary>
/// <param name="Inner">The box inside the frame, in map units.</param>
/// <param name="OrnamentSize">The size of the frame's ornaments: the usual width of a mountain on a map as large as the box.</param>
public sealed record SheetPlan(BoundingBox Inner, double OrnamentSize)
{
    /// <summary>The box round the frame.</summary>
    /// <param name="frame">The frame's style.</param>
    /// <returns>The inner box, larger by the frame's room.</returns>
    public BoundingBox Outer(Cartography.FrameChoice frame)
    {
        return Inner.Grow(FrameDrawings.RoomOf(frame) * OrnamentSize);
    }
}
