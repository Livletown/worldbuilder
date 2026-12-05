// SegmentMathTests.cs
//
// WHAT: checks the basic geometry calculations (distance, closest point,
// crossing of two segments), including the awkward cases: parallel and
// overlapping segments, segments that only touch at an end, and a segment of
// length zero.

using Worldbuilder.Model.Geometry;
using Xunit;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

public sealed class SegmentMathTests
{
    private static Position P(double x, double y)
    {
        return new Position(x, y);
    }

    [Fact]
    public void Distance_is_the_straight_line_distance()
    {
        Assert.Equal(5, SegmentMath.Distance(P(0, 0), P(3, 4)));
        Assert.Equal(0, SegmentMath.Distance(P(2, 2), P(2, 2)));
    }

    [Fact]
    public void Closest_parameter_is_the_projection_when_it_falls_inside_the_segment()
    {
        Assert.Equal(0.5, SegmentMath.ClosestParameter(P(5, 3), P(0, 0), P(10, 0)));
    }

    [Fact]
    public void Closest_parameter_is_clamped_to_the_nearest_end()
    {
        Assert.Equal(0, SegmentMath.ClosestParameter(P(-4, 1), P(0, 0), P(10, 0)));
        Assert.Equal(1, SegmentMath.ClosestParameter(P(14, -1), P(0, 0), P(10, 0)));
    }

    [Fact]
    public void A_segment_of_length_zero_behaves_like_a_point()
    {
        Assert.Equal(0, SegmentMath.ClosestParameter(P(3, 4), P(0, 0), P(0, 0)));
        Assert.Equal(5, SegmentMath.DistanceToSegment(P(3, 4), P(0, 0), P(0, 0)));
    }

    [Fact]
    public void Distance_to_a_segment_measures_to_its_closest_point()
    {
        Assert.Equal(3, SegmentMath.DistanceToSegment(P(5, 3), P(0, 0), P(10, 0)));
        Assert.Equal(5, SegmentMath.DistanceToSegment(P(13, 4), P(0, 0), P(10, 0)));
    }

    [Fact]
    public void Point_at_gives_the_exact_ends_and_the_middle()
    {
        Assert.Equal(P(1, 2), SegmentMath.PointAt(P(1, 2), P(5, 6), 0));
        Assert.Equal(P(5, 6), SegmentMath.PointAt(P(1, 2), P(5, 6), 1));
        Assert.Equal(P(3, 4), SegmentMath.PointAt(P(1, 2), P(5, 6), 0.5));
    }

    [Fact]
    public void Two_diagonals_cross_in_the_middle()
    {
        Assert.True(SegmentMath.TryCrossing(P(0, 0), P(10, 10), P(0, 10), P(10, 0), out SegmentCrossing crossing));
        Assert.Equal(P(5, 5), crossing.Where);
        Assert.Equal(0.5, crossing.TOnFirst);
        Assert.Equal(0.5, crossing.TOnSecond);
    }

    [Fact]
    public void Segments_that_would_cross_only_if_longer_do_not_cross()
    {
        Assert.False(SegmentMath.TryCrossing(P(0, 0), P(4, 4), P(0, 10), P(10, 0), out _));
    }

    [Fact]
    public void Segments_touching_at_an_end_count_as_crossing_there()
    {
        Assert.True(SegmentMath.TryCrossing(P(0, 0), P(5, 0), P(5, -3), P(5, 3), out SegmentCrossing crossing));
        Assert.Equal(P(5, 0), crossing.Where);
        Assert.Equal(1, crossing.TOnFirst);
    }

    [Fact]
    public void Parallel_segments_never_cross()
    {
        Assert.False(SegmentMath.TryCrossing(P(0, 0), P(10, 0), P(0, 1), P(10, 1), out _));
    }

    [Fact]
    public void Overlapping_segments_on_the_same_line_are_not_a_single_crossing()
    {
        // Overlaps are found by the snapping checks instead (see ContactFinder.cs).
        Assert.False(SegmentMath.TryCrossing(P(0, 0), P(10, 0), P(5, 0), P(15, 0), out _));
    }

    [Fact]
    public void A_zero_length_segment_never_crosses()
    {
        Assert.False(SegmentMath.TryCrossing(P(5, 0), P(5, 0), P(0, 0), P(10, 0), out _));
    }

    [Fact]
    public void Crossing_works_the_same_far_from_the_origin()
    {
        // Large coordinates: the parallel test is relative to segment length.
        Assert.True(SegmentMath.TryCrossing(P(1e6, 1e6), P(1e6 + 10, 1e6 + 10), P(1e6, 1e6 + 10), P(1e6 + 10, 1e6), out SegmentCrossing crossing));
        Assert.Equal(P(1e6 + 5, 1e6 + 5), crossing.Where);
    }

    [Fact]
    public void Bounding_boxes_touch_when_they_share_an_edge()
    {
        BoundingBox a = BoundingBox.Around(new[] { P(0, 0), P(2, 2) });
        BoundingBox b = BoundingBox.Around(new[] { P(2, 1), P(3, 3) });
        BoundingBox c = BoundingBox.Around(new[] { P(2.5, 0), P(3, 1) });
        Assert.True(a.Touches(b));
        Assert.False(a.Touches(c));
        Assert.True(a.Grow(0.5).Touches(c));
    }
}
