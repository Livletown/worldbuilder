// StyledMoveTests.cs
//
// WHAT: tests of moving provinces whose borders were drawn with a terrain
// style ("fjords"): the moved province stays ONE province with its area,
// and no stray line or tiny province is left behind.
//
// WHY: bug found with a map of the project owner (after step 11): a fjord
// island moved on its own turned into one big province, several tiny loop
// provinces and a stray one-segment line. The moved outline was drawn with
// the pen's snap distance, which glued the close details of the fjords to
// each other. TransformProvincesCommand.cs now draws it with the fine snap
// distance, and ProvinceMoverPieces.cs erases any piece of a moved outline
// that no province uses.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class StyledMoveTests
{
    // The pen's snap distance at zoom 1 (8 screen pixels), in map units.
    private const double PenSnap = 8;

    // The fit distance at zoom 1 (12 screen pixels), in map units.
    private const double PenFit = 12;

    [Fact]
    public void A_fjord_island_moved_alone_stays_one_province_with_its_area()
    {
        foreach (int seed in new[] { 1, 2, 3, 4, 5, 210766 })
        {
            foreach (double fit in new[] { 0.0, PenFit })
            {
                MapEditor editor = FjordIsland(seed);
                string id = editor.Map.Provinces[0].Id;
                double area = ProvinceChecks.Area(editor.Map, id);
                string before = MapFingerprint.Of(editor.Map);

                CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { id },
                    ShapeTransform.Move(new Position(500, -100)), fit, PenSnap));

                Assert.True(result.WasDone, $"seed {seed}, fit {fit}: {result.RefusalReason}");
                Assert.Equal(1, editor.Map.ProvinceCount);
                Assert.Single(editor.Map.Borders);
                Assert.Equal(area, ProvinceChecks.Area(editor.Map, id), 6);
                ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(PenSnap), true);
                editor.Undo();
                Assert.Equal(before, MapFingerprint.Of(editor.Map));
            }
        }
    }

    [Fact]
    public void A_pasted_fjord_island_is_one_province_with_the_same_area()
    {
        MapEditor editor = FjordIsland(210766);
        string source = editor.Map.Provinces[0].Id;
        double area = ProvinceChecks.Area(editor.Map, source);
        CopiedProvince copy = CopiedProvince.From(editor.Map, source)!;

        Assert.True(editor.Execute(new PasteProvincesCommand(new[] { copy }, new Position(700, 0), PenFit, PenSnap)).WasDone);

        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal(2, editor.Map.Borders.Count);
        foreach (Province province in editor.Map.Provinces)
        {
            Assert.Equal(area, ProvinceChecks.Area(editor.Map, province.Id), 6);
        }
    }

    [Fact]
    public void A_fjord_island_moved_by_the_single_move_command_stays_one_province()
    {
        MapEditor editor = FjordIsland(210766);
        string id = editor.Map.Provinces[0].Id;
        double area = ProvinceChecks.Area(editor.Map, id);

        Assert.True(editor.Execute(new MoveProvinceCommand(id, new Position(500, -100), 0, PenSnap)).WasDone);

        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Single(editor.Map.Borders);
        Assert.Equal(area, ProvinceChecks.Area(editor.Map, id), 6);
    }

    // The clean-up (ProvinceMoverCleanUp.cs) must never erase a lone line
    // the user drew, even when fitting pulls the moved outline onto it.
    [Fact]
    public void Fitting_onto_a_lone_line_keeps_the_line()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new DrawLineCommand(Square(640, 250, 100), PenSnap)).WasDone);
        List<Position> lone = new List<Position> { new Position(600, 150), new Position(600, 450) };
        Assert.True(editor.Execute(new DrawLineCommand(lone, PenSnap)).WasDone);
        string square = editor.Map.FindProvinceAt(new Position(690, 300))!;

        // The square's left side lands 5 units from the line: within the fit distance.
        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { square },
            ShapeTransform.Move(new Position(-35, 0)), PenFit, PenSnap)).WasDone);

        for (int y = 150; y <= 450; y += 10)
        {
            Assert.NotNull(editor.Map.FindBorderNear(new Position(600, y), 0.01));
        }
    }

    [Fact]
    public void A_square_moved_onto_a_fjord_coast_never_takes_its_land_or_leaves_stray_lines()
    {
        for (int dx = 20; dx <= 120; dx += 20)
        {
            for (int dy = -150; dy <= 150; dy += 50)
            {
                foreach (double fit in new[] { 0.0, PenFit })
                {
                    MapEditor editor = FjordIsland(210766);
                    string island = editor.Map.Provinces[0].Id;
                    double islandArea = ProvinceChecks.Area(editor.Map, island);
                    Assert.True(editor.Execute(new DrawLineCommand(Square(640, 250, 100), PenSnap)).WasDone);
                    string square = editor.Map.FindProvinceAt(new Position(690, 300))!;

                    CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { square },
                        ShapeTransform.Move(new Position(-dx, dy)), fit, PenSnap));
                    if (!result.WasDone)
                    {
                        continue;
                    }

                    string where = $"moved by ({-dx}, {dy}) with fit {fit}";
                    Assert.True(editor.Map.HasProvince(island), where + ": the island vanished");
                    Assert.Equal(islandArea, ProvinceChecks.Area(editor.Map, island), 6);
                    Assert.Equal(0, LoneBorderCount(editor.Map));
                    ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(PenSnap), false);
                }
            }
        }
    }

    // Moves found by a search where fitting against the fjords left a
    // short piece of the moved outline between two empty slivers: a lone
    // line nobody drew. ProvinceMoverPieces.cs (EraseUnusedNewBorders)
    // erases it; undo must still give back the map exactly.
    [Theory]
    [InlineData(1, 120, -80)]
    [InlineData(2, 75, 40)]
    [InlineData(210766, 105, 60)]
    public void Fitting_against_fjords_leaves_no_stray_piece_of_the_moved_outline(int seed, int dx, int dy)
    {
        MapEditor editor = FjordIsland(seed);
        string island = editor.Map.Provinces[0].Id;
        double islandArea = ProvinceChecks.Area(editor.Map, island);
        Assert.True(editor.Execute(new DrawLineCommand(Square(640, 250, 100), PenSnap)).WasDone);
        string square = editor.Map.FindProvinceAt(new Position(690, 300))!;
        string before = MapFingerprint.Of(editor.Map);

        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { square },
            ShapeTransform.Move(new Position(-dx, dy)), PenFit, PenSnap));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(0, LoneBorderCount(editor.Map));
        Assert.Equal(islandArea, ProvinceChecks.Area(editor.Map, island), 6);
        ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(PenSnap), false);
        editor.Undo();
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    // A closed island coast drawn with the "fjords" style: its narrow
    // fjords come much closer to each other than the pen's snap distance.
    private static MapEditor FjordIsland(int seed)
    {
        List<Position> ring = new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
        MapEditor editor = new MapEditor();
        BorderStyleChoice fjords = new BorderStyleChoice(StyleRegistry.FindNewest("fjords")!, 0.5, seed);
        Assert.True(editor.Execute(new DrawLineCommand(ring, 2, fjords)).WasDone);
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

    // Borders with no province on either side (shown as lone lines).
    private static int LoneBorderCount(ProvinceMap map)
    {
        int count = 0;
        foreach (Border border in map.Borders)
        {
            if (map.ProvinceOnLeftOf(new BorderStep(border.Id, false)) == null
                && map.ProvinceOnLeftOf(new BorderStep(border.Id, true)) == null)
            {
                count++;
            }
        }

        return count;
    }
}
