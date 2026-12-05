// ViewportTests.cs
//
// WHAT: checks pan and zoom arithmetic.
// WHY: if zooming moved the point under the cursor, the map would slide
// away while zooming, the most annoying bug a map viewer can have.

using System;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

/// <summary>Tests of Viewport and DetailLevels.</summary>
public sealed class ViewportTests
{
    [Fact]
    public void Map_to_screen_and_back_gives_the_same_position()
    {
        Viewport viewport = new Viewport();
        viewport.Pan(30, -12);
        viewport.ZoomAt(new Position(100, 100), 2.5);
        Position map = new Position(17.25, -3.5);
        Position back = viewport.ToMap(viewport.ToScreen(map));
        Assert.Equal(map.X, back.X, 9);
        Assert.Equal(map.Y, back.Y, 9);
    }

    [Fact]
    public void Zooming_keeps_the_point_under_the_cursor_in_place()
    {
        Viewport viewport = new Viewport();
        viewport.Pan(40, 25);
        Position cursor = new Position(321, 123);
        Position underCursor = viewport.ToMap(cursor);
        viewport.ZoomAt(cursor, 1.2);
        viewport.ZoomAt(cursor, 1.2);
        viewport.ZoomAt(cursor, 0.5);
        Position after = viewport.ToScreen(underCursor);
        Assert.Equal(cursor.X, after.X, 9);
        Assert.Equal(cursor.Y, after.Y, 9);
    }

    [Fact]
    public void Zoom_stays_within_its_limits()
    {
        Viewport viewport = new Viewport();
        for (int i = 0; i < 200; i++)
        {
            viewport.ZoomAt(new Position(0, 0), 10);
        }

        Assert.Equal(Viewport.MaxScale, viewport.Scale);
        for (int i = 0; i < 400; i++)
        {
            viewport.ZoomAt(new Position(0, 0), 0.1);
        }

        Assert.Equal(Viewport.MinScale, viewport.Scale);
        Assert.Throws<ArgumentException>(() => viewport.ZoomAt(new Position(0, 0), 0));
    }

    [Fact]
    public void Fit_shows_the_whole_box_centred()
    {
        Viewport viewport = new Viewport();
        viewport.FitTo(new BoundingBox(0, 0, 1000, 500), 800, 600, 0);
        Assert.Equal(0.8, viewport.Scale, 9);
        BoundingBox visible = viewport.VisibleMapBox(800, 600);
        Assert.Equal(0, visible.MinX, 9);
        Assert.Equal(1000, visible.MaxX, 9);
        Assert.Equal(250, (visible.MinY + visible.MaxY) / 2, 9);
    }

    [Fact]
    public void Panning_moves_the_visible_box()
    {
        Viewport viewport = new Viewport();
        viewport.Pan(-50, 0);
        Assert.Equal(50, viewport.VisibleMapBox(100, 100).MinX, 9);
    }

    [Theory]
    [InlineData(1, -1)]
    [InlineData(0.01, 5)]
    [InlineData(2, -2)]
    [InlineData(0.5, 0)]
    public void Detail_level_keeps_the_error_under_half_a_pixel(double scale, int expectedLevel)
    {
        int level = DetailLevels.LevelFor(scale);
        Assert.Equal(expectedLevel, level);
        Assert.True(DetailLevels.ToleranceOf(level) * scale <= DetailLevels.ErrorPixels);
        Assert.True(DetailLevels.ToleranceOf(level + 1) * scale > DetailLevels.ErrorPixels);
    }

    [Fact]
    public void Detail_levels_cover_every_allowed_zoom()
    {
        Assert.Equal(DetailLevels.Finest, DetailLevels.LevelFor(1e12));
        Assert.True(DetailLevels.LevelFor(Viewport.MinScale) < DetailLevels.Coarsest);
        Assert.Equal(8, DetailLevels.ToleranceOf(3));
        Assert.Equal(0.25, DetailLevels.ToleranceOf(-2));
    }

    [Fact]
    public void Only_a_few_levels_are_kept_and_the_farthest_goes_first()
    {
        Assert.Equal(-5, DetailLevels.FarthestFrom(new[] { 2, -5, 1 }, 3));
        Assert.Equal(-1, DetailLevels.FarthestFrom(new[] { 1, -1 }, 0));
        Assert.Throws<ArgumentException>(() => DetailLevels.FarthestFrom(new int[0], 0));
    }
}
