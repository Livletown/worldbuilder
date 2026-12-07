// MirrorAndStretchTests.cs
//
// WHAT: tests of mirroring and stretching provinces (0.42.0, the project
// owner's request): ShapeTransform with its own factor across and down,
// and TransformProvincesCommand with such transforms. An L-shaped
// province is used, so a mirror really changes where its land is.
//
// WHY: a mirror turns every outline "inside out" (its corners go round
// the other way); the province must still come out as ONE province with
// the same area, and its neighbours must not be touched.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class MirrorAndStretchTests
{
    // The pen's snap distance at zoom 1 (8 screen pixels), in map units.
    private const double PenSnap = 8;

    [Fact]
    public void A_mirror_swaps_sides_round_the_centre()
    {
        ShapeTransform leftRight = ShapeTransform.Mirror(new Position(10, 10), true);
        Assert.Equal(new Position(8, 13), leftRight.Apply(new Position(12, 13)));
        Assert.True(leftRight.Mirrors);
        Assert.False(leftRight.ChangesSize);

        ShapeTransform upDown = ShapeTransform.Mirror(new Position(10, 10), false);
        Assert.Equal(new Position(12, 7), upDown.Apply(new Position(12, 13)));

        // Both factors negative is a half turn, not a mirror.
        Assert.False(new ShapeTransform(new Position(0, 0), new Position(0, 0), -1, -1, 0).Mirrors);
    }

    [Fact]
    public void A_stretch_changes_one_direction_only()
    {
        ShapeTransform wider = new ShapeTransform(new Position(0, 0), new Position(100, 100), 2, 1, 0);
        Assert.Equal(new Position(120, 110), wider.Apply(new Position(110, 110)));
        Assert.True(wider.ChangesSize);
        Assert.Throws<System.ArgumentException>(() => new ShapeTransform(new Position(0, 0), new Position(0, 0), 0, 1, 0));
        Assert.Throws<System.ArgumentException>(() => new ShapeTransform(new Position(0, 0), new Position(0, 0), -1, 0));
    }

    [Fact]
    public void A_mirrored_L_is_one_province_with_the_same_area_on_the_other_side()
    {
        MapEditor editor = LShape();
        string id = editor.Map.Provinces[0].Id;
        double area = ProvinceChecks.Area(editor.Map, id);
        // The L's foot points right, at (250, 250); its box is 100 to 300 across.
        Assert.Equal(id, editor.Map.FindProvinceAt(new Position(250, 250)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(150, 250)));

        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { id },
            ShapeTransform.Mirror(new Position(200, 200), true), 0, PenSnap));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal("Mirror province", result.CommandName);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(area, ProvinceChecks.Area(editor.Map, id), 6);
        Assert.Equal(id, editor.Map.FindProvinceAt(new Position(150, 250)));  // the foot now points left
        Assert.Null(editor.Map.FindProvinceAt(new Position(250, 250)));
        ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(PenSnap), true);
    }

    [Fact]
    public void A_stretched_square_is_twice_as_wide_and_as_high()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new DrawLineCommand(Square(100, 100, 100), 2)).WasDone);
        string id = editor.Map.Provinces[0].Id;

        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { id },
            new ShapeTransform(new Position(0, 0), new Position(150, 150), 2, 1, 0), 0, PenSnap));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal("Stretch province", result.CommandName);
        Assert.Equal(20000, ProvinceChecks.Area(editor.Map, id), 6);
        Assert.Equal(id, editor.Map.FindProvinceAt(new Position(60, 150)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(150, 210)));
    }

    [Fact]
    public void A_mirrored_fjord_coast_keeps_its_recipe_and_stays_one_province()
    {
        List<Position> ring = new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
        MapEditor editor = new MapEditor();
        BorderStyleChoice fjords = new BorderStyleChoice(StyleRegistry.FindNewest("fjords")!, 0.5, 4);
        Assert.True(editor.Execute(new DrawLineCommand(ring, 2, fjords)).WasDone);
        string id = editor.Map.Provinces[0].Id;
        double area = ProvinceChecks.Area(editor.Map, id);

        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { id },
            ShapeTransform.Mirror(new Position(360, 300), false), 0, PenSnap, BorderRestyler.For(editor)));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(area, ProvinceChecks.Area(editor.Map, id), 3);
        Assert.NotNull(editor.FindRecipe(editor.Map.Borders[0].Id));  // the style follows the mirrored coast
    }

    // An L: a 200 x 100 bar on top, and a 100 x 100 foot under its right half.
    private static MapEditor LShape()
    {
        MapEditor editor = new MapEditor();
        List<Position> ring = new List<Position>
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300),
            new Position(200, 300), new Position(200, 200), new Position(100, 200), new Position(100, 100),
        };
        Assert.True(editor.Execute(new DrawLineCommand(ring, 2)).WasDone);
        Assert.Equal(1, editor.Map.ProvinceCount);
        return editor;
    }

    private static List<Position> Square(double left, double top, double size)
    {
        return new List<Position>
        {
            new Position(left, top), new Position(left + size, top), new Position(left + size, top + size),
            new Position(left, top + size), new Position(left, top),
        };
    }
}
