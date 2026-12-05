// ZoomedOutDrawingTests.cs
//
// WHAT: tests of the step 10b fix "rough steps (noisy fractured), clean steps
// (smooth fractured) and fjords turn smooth on big provinces": a styled province keeps its full
// roughness whatever the zoom it was drawn at, small or big.
//
// WHY: the pen's snap distance is 8 screen pixels, so it is large in map
// units when zoomed out (about 57 km when a 7,000 km map fills a 1,000
// pixel window). The generated line used to have to keep 1/50 of it from
// itself; its fine details could not, so the stroke was kept as drawn
// (smooth). FineSnap.cs explains the fix.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public class ZoomedOutDrawingTests
{
    // A rough closed stroke round (0, 0), drawn as a user would: 40 positions, a slight wobble.
    private static List<Position> Circle(double radius)
    {
        List<Position> stroke = new List<Position>();
        for (int i = 0; i < 40; i++)
        {
            double angle = 2 * Math.PI * i / 40;
            double r = radius * (1 + (0.05 * Math.Sin(3 * angle)));
            stroke.Add(new Position(r * Math.Cos(angle), r * Math.Sin(angle)));
        }

        stroke.Add(stroke[0]);
        return stroke;
    }

    [Theory]
    [InlineData("noisy-fractured", 40, 16)]
    [InlineData("noisy-fractured", 600, 57)]
    [InlineData("smooth-fractured", 40, 16)]
    [InlineData("smooth-fractured", 150, 5)]
    [InlineData("smooth-fractured", 600, 57)]
    [InlineData("fjords", 600, 57)]
    [InlineData("fjords", 1500, 120)]
    public void A_styled_province_keeps_its_roughness_at_any_zoom(string style, double radius, double snapDistance)
    {
        MapEditor editor = new MapEditor();
        BorderStyleChoice choice = new BorderStyleChoice(StyleRegistry.FindNewest(style)!, 0.5, 7);
        DrawLineCommand command = new DrawLineCommand(Circle(radius), snapDistance, choice);
        Assert.True(editor.Execute(command).WasDone);

        Assert.Equal(0.5, command.UsedRoughness);
        Assert.Equal(1, editor.Map.ProvinceCount);
        // UsedRoughness 0.5 already says the generated line was used, not the stroke; check it too.
        Assert.NotEqual(Circle(radius), editor.Map.FullLine(editor.Map.Borders[0]));
    }

    [Fact]
    public void A_styled_line_drawn_zoomed_out_across_a_province_splits_it_and_keeps_its_roughness()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new DrawLineCommand(Circle(600), 57)).WasDone);
        List<Position> across = new List<Position> { new Position(-700, 10), new Position(0, -20), new Position(700, 10) };
        BorderStyleChoice choice = new BorderStyleChoice(StyleRegistry.FindNewest("noisy-fractured")!, 0.5, 3);
        DrawLineCommand command = new DrawLineCommand(across, 57, choice);
        Assert.True(editor.Execute(command).WasDone);
        Assert.Equal(0.5, command.UsedRoughness);
        Assert.Equal(2, editor.Map.ProvinceCount);
    }

    [Fact]
    public void The_fine_snap_distance_never_exceeds_ten_metres()
    {
        Assert.Equal(0.005, FineSnap.From(0.5), 12);
        Assert.Equal(FineSnap.Largest, FineSnap.From(2));
        Assert.Equal(FineSnap.Largest, FineSnap.From(57));
    }
}
