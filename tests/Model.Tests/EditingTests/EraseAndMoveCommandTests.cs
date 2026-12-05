// EraseAndMoveCommandTests.cs
//
// WHAT: tests of step 6b's commands through MapEditor: erasing borders and
// moving (or fitting) a province are each one undo step, undo gives back
// the exact map, redo gives back the edited one, and a refused move leaves
// the map untouched. A stress test moves provinces of a grid map around.
//
// WHY: rule 6 of CLAUDE.md: every change is a named, undoable command.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class EraseAndMoveCommandTests
{
    [Fact]
    public void Erasing_is_one_undo_step_and_undo_gives_back_the_exact_map()
    {
        MapEditor editor = GridEditor(3);
        string before = MapFingerprint.Of(editor.Map);
        List<string> borders = new List<string>
        {
            editor.Map.FindBorderNear(new Position(10, 5), 0.5)!,
            editor.Map.FindBorderNear(new Position(20, 5), 0.5)!,
        };

        CommandResult result = editor.Execute(new EraseBordersCommand(borders));
        Assert.True(result.WasDone);
        Assert.Equal("Erase borders", editor.History.NextUndoName);
        Assert.Equal(7, editor.Map.ProvinceCount);
        string after = MapFingerprint.Of(editor.Map);

        editor.Undo();
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
        editor.Redo();
        Assert.Equal(after, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void Moving_is_one_undo_step_and_a_refused_move_changes_nothing()
    {
        MapEditor editor = GridEditor(3);
        string before = MapFingerprint.Of(editor.Map);
        string corner = editor.Map.FindProvinceAt(new Position(25, 25))!;

        // Onto the middle of the grid: nothing of it would remain.
        CommandResult refused = editor.Execute(new MoveProvinceCommand(corner, new Position(-10, -10), 0, 0.5));
        Assert.False(refused.WasDone);
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
        Assert.False(editor.History.CanUndo);

        // Out of the grid, into empty space.
        CommandResult moved = editor.Execute(new MoveProvinceCommand(corner, new Position(40, 0), 0, 0.5));
        Assert.True(moved.WasDone);
        Assert.Equal("Move province", editor.History.NextUndoName);
        Assert.Equal(corner, editor.Map.FindProvinceAt(new Position(65, 25)));
        ProvinceChecks.AssertConsistent(editor.Map, 0.5, true);

        editor.Undo();
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void Fitting_in_place_is_named_fit_province()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), 0.25));
        editor.Execute(new DrawLineCommand(Shapes.Line(11, 0, 21, 0, 21, 10, 11, 10, 11, 0), 0.25));
        string right = editor.Map.FindProvinceAt(new Position(15, 5))!;

        CommandResult result = editor.Execute(new MoveProvinceCommand(right, new Position(0, 0), 2, 0.25));
        Assert.True(result.WasDone);
        Assert.Equal("Fit province", editor.History.NextUndoName);
        Assert.Equal(right, editor.Map.FindProvinceAt(new Position(10.5, 5)));
    }

    [Fact]
    public void Moving_grid_provinces_around_keeps_the_map_clean_and_undo_exact()
    {
        // A 5 x 5 grid; each move drops a province somewhere else, often
        // half over its neighbours, with and without fitting.
        MapEditor editor = GridEditor(5);
        Random random = new Random(6);
        string start = MapFingerprint.Of(editor.Map);
        int done = 0;
        for (int round = 0; round < 25; round++)
        {
            List<Province> provinces = new List<Province>(editor.Map.Provinces);
            Province chosen = provinces[random.Next(provinces.Count)];
            Position offset = new Position(random.Next(-30, 31) + 0.37, random.Next(-30, 31) + 0.21);
            double fit = random.Next(2) == 0 ? 0 : 2.5;
            string before = MapFingerprint.Of(editor.Map);
            CommandResult result = editor.Execute(new MoveProvinceCommand(chosen.Id, offset, fit, 0.5));
            if (!result.WasDone)
            {
                Assert.Equal(before, MapFingerprint.Of(editor.Map));
                continue;
            }

            done++;
            // Outlines are drawn with the fine snap distance (MoveProvinceCommand.cs),
            // so junctions may lie closer together than the pen's 0.5.
            ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(0.5), false);
        }

        Assert.True(done >= 10, $"only {done} of 25 moves were made");
        while (editor.History.CanUndo)
        {
            editor.Undo();
        }

        Assert.Equal(start, MapFingerprint.Of(editor.Map));
    }

    // A grid of size x size squares of 10 units, with an empty history.
    private static MapEditor GridEditor(int size)
    {
        ProvinceMap map = new ProvinceMap();
        double end = size * 10;
        map.AddLine(Shapes.Line(0, 0, end, 0, end, end, 0, end, 0, 0), 0.5);
        for (int i = 1; i < size; i++)
        {
            map.AddLine(Shapes.Line(i * 10, 0, i * 10, end), 0.5);
            map.AddLine(Shapes.Line(0, i * 10, end, i * 10), 0.5);
        }

        return new MapEditor(map);
    }
}
