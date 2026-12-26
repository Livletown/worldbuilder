// PenToolTests.cs
//
// WHAT: tests of the pen tool (subset 3.2): strokes become lines on the
// map, closed strokes make provinces, the snap marker says what a line end
// will join, a click or an Escape changes nothing.
//
// WHY: the pen is how the project owner will draw every province; its rules (closing,
// snapping, simplifying) must hold without a person checking by eye.
// The view's zoom is 1 pixel per map unit (a new Viewport), so screen and
// map positions are the same numbers here.

using System.Collections.Generic;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class PenToolTests
{
    [AvaloniaFact]
    public void A_closed_stroke_makes_a_province_and_undo_removes_it()
    {
        (MapView view, MapEditor editor, PenTool pen) = Setup();
        Stroke(pen, 100, 100, 300, 100, 300, 300, 100, 300, 102, 101);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(1, editor.History.UndoCount);
        Assert.Equal(1, view.Shapes!.Count);

        // The view follows undo through the editor's change notice.
        editor.Undo();
        Assert.Equal(0, editor.Map.ProvinceCount);
        Assert.Equal(0, view.Shapes.Count);
    }

    [AvaloniaFact]
    public void A_stroke_with_a_terrain_style_becomes_a_generated_border_with_a_recipe()
    {
        (MapView view, MapEditor editor, PenTool pen) = Setup();
        pen.Style = StyleRegistry.FindNewest("fjord-coast");
        pen.Roughness = 0.5;
        Stroke(pen, 100, 100, 500, 100, 500, 500, 100, 500, 100, 100);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Border coast = editor.Map.Borders[0];
        Assert.True(coast.InnerLine.Count > 100, "a fjord coast has far more positions than the stroke");
        Assert.Equal("fjord-coast", editor.FindRecipe(coast.Id)!.StyleName);
        Assert.Equal("Draw fjord coast", editor.History.NextUndoName);
        Assert.Equal(1, view.Shapes!.Count);
    }

    [AvaloniaFact]
    public void A_stroke_across_a_province_splits_it()
    {
        (MapView view, MapEditor editor, PenTool pen) = Setup();
        Stroke(pen, 100, 100, 300, 100, 300, 300, 100, 300, 100, 100);
        Stroke(pen, 200, 50, 200, 350);
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal(2, view.Shapes!.Count);
    }

    [AvaloniaFact]
    public void The_snap_marker_shows_junctions_borders_and_nothing()
    {
        (MapView view, MapEditor editor, PenTool pen) = Setup();
        Stroke(pen, 100, 100, 300, 100, 300, 300, 100, 300, 100, 100);

        pen.Moved(new Position(103, 102), false);
        Assert.Equal(SnapKind.Point, pen.CurrentSnap!.Value.Kind);

        pen.Moved(new Position(200, 305), false);
        Assert.Equal(SnapKind.Border, pen.CurrentSnap!.Value.Kind);
        Assert.Equal(new Position(200, 300), pen.CurrentSnap.Value.Where);

        pen.Moved(new Position(200, 200), false);
        Assert.Equal(SnapKind.None, pen.CurrentSnap!.Value.Kind);
    }

    [AvaloniaFact]
    public void A_click_without_moving_draws_nothing()
    {
        (MapView view, MapEditor editor, PenTool pen) = Setup();
        pen.Pressed(new Position(50, 50), false);
        pen.Released(new Position(50, 50));
        Assert.Empty(editor.Map.Borders);
        Assert.False(editor.History.CanUndo);
    }

    [AvaloniaFact]
    public void Escape_during_a_stroke_draws_nothing()
    {
        (MapView view, MapEditor editor, PenTool pen) = Setup();
        pen.Pressed(new Position(50, 50), false);
        pen.Moved(new Position(150, 50), true);
        Assert.True(pen.IsDrawing);
        pen.Cancel();
        pen.Released(new Position(150, 50));
        Assert.Empty(editor.Map.Borders);
    }

    [AvaloniaFact]
    public void A_refused_or_empty_line_gives_a_message()
    {
        (MapView view, MapEditor editor, PenTool pen) = Setup();
        List<string> messages = new List<string>();
        pen.StatusMessage += (sender, message) => messages.Add(message);
        Stroke(pen, 100, 100, 300, 100, 300, 300, 100, 300, 100, 100);

        // The same square again, on top: nothing new.
        Stroke(pen, 100, 100, 300, 100, 300, 300, 100, 300, 100, 100);
        Assert.Equal(2, messages.Count);
        Assert.StartsWith("Line drawn.", messages[0]);
        Assert.StartsWith("Line not drawn:", messages[1]);
    }

    [Fact]
    public void PrepareLine_closes_strokes_that_end_near_their_start()
    {
        List<Position> line = PenTool.PrepareLine(Positions(0, 0, 100, 0, 100, 100, 0, 100, 3, 4), 1);
        Assert.Equal(line[0], line[line.Count - 1]);
    }

    [Fact]
    public void PrepareLine_does_not_close_a_short_dash()
    {
        // The end is near the start, but the stroke never went far: a dash.
        List<Position> line = PenTool.PrepareLine(Positions(0, 0, 10, 0, 5, 0), 1);
        Assert.NotEqual(line[0], line[line.Count - 1]);
    }

    [Fact]
    public void PrepareLine_drops_positions_on_a_straight_stretch()
    {
        List<Position> line = PenTool.PrepareLine(Positions(0, 0, 10, 0, 20, 0, 30, 0, 40, 0), 1);
        Assert.Equal(2, line.Count);
    }

    [Fact]
    public void PrepareLine_turns_a_tiny_stroke_into_a_click()
    {
        Assert.Single(PenTool.PrepareLine(Positions(0, 0, 0.3, 0.2), 1));
    }

    // A map view with an empty map at 1 pixel per map unit, a pen, and the
    // editor's changes sent to the view (as EditingSession does).
    private static (MapView View, MapEditor Editor, PenTool Pen) Setup()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        PenTool pen = new PenTool(view, editor);
        view.Tool = pen;
        return (view, editor, pen);
    }

    // Presses at the first position, moves through the others in small
    // steps (like a real mouse), releases at the last.
    private static void Stroke(PenTool pen, params double[] xy)
    {
        List<Position> corners = Positions(xy);
        pen.Pressed(corners[0], false);
        for (int i = 0; i + 1 < corners.Count; i++)
        {
            for (int step = 1; step <= 20; step++)
            {
                double t = step / 20.0;
                Position a = corners[i];
                Position b = corners[i + 1];
                pen.Moved(new Position(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t), true);
            }
        }

        pen.Released(corners[corners.Count - 1]);
    }

    private static List<Position> Positions(params double[] xy)
    {
        List<Position> list = new List<Position>();
        for (int i = 0; i + 1 < xy.Length; i += 2)
        {
            list.Add(new Position(xy[i], xy[i + 1]));
        }

        return list;
    }
}
