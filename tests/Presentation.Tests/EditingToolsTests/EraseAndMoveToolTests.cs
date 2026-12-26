// EraseAndMoveToolTests.cs
//
// WHAT: tests of step 6b's tools (subset 3.2) and the lone lines (3.1):
// the eraser marks the border under the cursor and erases what a drag
// passes over in one undo step; the move tool drags a province and fits
// it; lone lines are listed with their loose ends and drawn in orange.
//
// WHY: these tools are how the project owner will correct his maps; their rules must
// hold without a person checking by eye. The view's zoom is 1 pixel per
// map unit, so screen and map positions are the same numbers here.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class EraseAndMoveToolTests
{
    [AvaloniaFact]
    public void The_eraser_marks_the_border_under_the_cursor_and_a_click_erases_it()
    {
        (MapView view, MapEditor editor) = SplitSquare();
        EraserTool eraser = new EraserTool(view, editor);
        view.Tool = eraser;

        eraser.Moved(new Position(200, 150), false);
        Assert.NotNull(eraser.BorderUnderCursor);
        eraser.Moved(new Position(150, 150), false);
        Assert.Null(eraser.BorderUnderCursor);

        eraser.Pressed(new Position(203, 150), false);
        eraser.Released(new Position(203, 150));
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal("Erase border", editor.History.NextUndoName);
        Assert.Equal(1, view.Shapes!.Count);
    }

    [AvaloniaFact]
    public void Dragging_the_eraser_over_two_borders_erases_both_in_one_step()
    {
        (MapView view, MapEditor editor) = SplitSquare();
        editor.Execute(new DrawLineCommand(new[] { new Position(100, 200), new Position(300, 200) }, 1));
        Assert.Equal(4, editor.Map.ProvinceCount);
        int steps = editor.History.UndoCount;
        EraserTool eraser = new EraserTool(view, editor);

        // From the vertical middle line to the horizontal one, along neither.
        eraser.Pressed(new Position(200, 130), false);
        eraser.Moved(new Position(240, 180), true);
        eraser.Moved(new Position(260, 200), true);
        Assert.Equal(2, eraser.Marked.Count);
        eraser.Released(new Position(260, 200));

        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal("Erase borders", editor.History.NextUndoName);

        // Top left, top right and bottom right are now one province.
        Assert.Equal(2, editor.Map.ProvinceCount);
    }

    [AvaloniaFact]
    public void Dragging_a_selected_province_moves_it_and_a_tiny_drag_does_nothing()
    {
        // Since step 10c, moving is part of the Select tool.
        MapView view = NewView(out MapEditor editor);
        editor.Execute(new DrawLineCommand(Square(100, 100, 100), 1));
        string id = editor.Map.Provinces[0].Id;
        SelectTool mover = new SelectTool(view, editor);
        view.Tool = mover;
        mover.Pressed(new Position(150, 150), false);
        mover.Released(new Position(150, 150));
        Assert.Equal(new[] { id }, mover.Selected);

        // Less than DragStartPixels: a click, never a move.
        mover.Pressed(new Position(150, 150), false);
        mover.Moved(new Position(154, 150), true);
        mover.Released(new Position(154, 150));
        Assert.Equal(1, editor.History.UndoCount);  // only the drawing

        mover.Pressed(new Position(150, 150), false);
        mover.Moved(new Position(300, 180), true);
        Assert.True(mover.IsMoving);
        mover.Released(new Position(400, 150));
        Assert.Equal("Move province", editor.History.NextUndoName);
        Assert.Equal(id, editor.Map.FindProvinceAt(new Position(400, 150)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(150, 150)));
    }

    [AvaloniaFact]
    public void Fit_closes_a_gap_the_user_can_see()
    {
        MapView view = NewView(out MapEditor editor);
        editor.Execute(new DrawLineCommand(Square(100, 100, 100), 1));
        editor.Execute(new DrawLineCommand(Square(205, 100, 100), 1));  // 5 pixels apart
        string right = editor.Map.FindProvinceAt(new Position(250, 150))!;
        SelectTool select = new SelectTool(view, editor);
        select.SelectOnly(new[] { right });

        Assert.True(select.FitSelected().WasDone);
        Assert.Equal(right, editor.Map.FindProvinceAt(new Position(202, 150)));
    }

    [AvaloniaFact]
    public void Lone_lines_and_their_loose_ends_are_listed_and_drawn_in_orange()
    {
        MapView view = NewView(out MapEditor editor);
        editor.Execute(new DrawLineCommand(new[] { new Position(20, 50), new Position(80, 50) }, 1));
        Assert.Single(view.Lone.Lines);
        Assert.Equal(2, view.Lone.LooseEnds.Count);

        RenderTargetBitmap image = new RenderTargetBitmap(new PixelSize(100, 100));
        using (DrawingContext context = image.CreateDrawingContext())
        {
            view.Painter.PaintMap(context, view.Shapes, view.Viewport, new Size(100, 100));
            view.Painter.PaintLoneLines(context, view.Lone, view.Viewport, new Size(100, 100));
        }

        Assert.True(MapImages.Near(MapPainter.LoneLineColour, MapImages.PixelAt(image, 50, 50)));
        Assert.True(MapImages.Near(MapPainter.LoneLineColour, MapImages.PixelAt(image, 20, 47)));  // the dot
        Assert.True(MapImages.Near(MapPainter.BackgroundColour, MapImages.PixelAt(image, 50, 30)));

        // Closing the line into a province: nothing lone is left.
        editor.Execute(new DrawLineCommand(new[] { new Position(80, 50), new Position(50, 90), new Position(20, 50) }, 1));
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Empty(view.Lone.Lines);
        Assert.Empty(view.Lone.LooseEnds);
    }

    // A square of 200 x 200 at (100, 100), split by a vertical line at x = 200.
    private static (MapView View, MapEditor Editor) SplitSquare()
    {
        MapView view = NewView(out MapEditor editor);
        editor.Execute(new DrawLineCommand(Square(100, 100, 200), 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(200, 100), new Position(200, 300) }, 1));
        Assert.Equal(2, editor.Map.ProvinceCount);
        return (view, editor);
    }

    private static MapView NewView(out MapEditor editor)
    {
        MapView view = new MapView();
        editor = new MapEditor();
        view.ShowMap(editor.Map);
        MapView shown = view;
        editor.Changed += (sender, changes) => shown.ApplyChanges(changes);
        return view;
    }

    private static Position[] Square(double x, double y, double size)
    {
        return new[]
        {
            new Position(x, y), new Position(x + size, y), new Position(x + size, y + size),
            new Position(x, y + size), new Position(x, y),
        };
    }
}
