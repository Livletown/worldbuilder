// EditingToolsV3Tests.cs
//
// WHAT: tests of step 10c's tools (subset 3.2) and shortcuts (3.3):
//   - Select / move: a drag that starts on a province NOT selected draws a
//     selection area and never moves anything (the step 10b accident);
//     a drag on a selected province moves the whole selection; rectangle,
//     lasso and Shift;
//   - the pen's straight-segment mode (nodes, Enter, Backspace, closing);
//   - the Paint tool (one undo step per sweep, picking a value up);
//   - the Scale and rotate tool;
//   - copy, paste, cut, delete and select all of EditingSession.
//
// WHY: these tools change many provinces at once; their rules must hold
// without a person checking by eye. The view's zoom is 1 pixel per map
// unit, so screen and map positions are the same numbers here.

using System.Collections.Generic;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class EditingToolsV3Tests
{
    [AvaloniaFact]
    public void A_drag_from_an_unselected_province_selects_an_area_and_moves_nothing()
    {
        (MapView view, MapEditor editor) = Grid();
        SelectTool select = new SelectTool(view, editor);
        int steps = editor.History.UndoCount;

        // From inside the top-left square, far across the map: before step
        // 10c, the Move tool would have moved that province.
        Drag(select, new Position(150, 150), new Position(260, 160), false);
        Assert.Equal(steps, editor.History.UndoCount);
        // The rectangle (150,150)-(260,160) holds the labels of no square
        // exactly; it surely holds none of the bottom row.
        Assert.DoesNotContain(editor.Map.FindProvinceAt(new Position(150, 250)), select.Selected);

        // A rectangle round the whole top row selects its two squares.
        Drag(select, new Position(90, 90), new Position(310, 195), false);
        Assert.Equal(2, select.Selected.Count);
        Assert.Contains(editor.Map.FindProvinceAt(new Position(150, 150))!, select.Selected);
        Assert.Contains(editor.Map.FindProvinceAt(new Position(250, 150))!, select.Selected);

        // Shift adds the bottom row.
        Drag(select, new Position(90, 205), new Position(310, 310), true);
        Assert.Equal(4, select.Selected.Count);
        Assert.Equal(steps, editor.History.UndoCount);
    }

    [AvaloniaFact]
    public void A_lasso_selects_the_provinces_it_goes_round()
    {
        (MapView view, MapEditor editor) = Grid();
        SelectTool select = new SelectTool(view, editor) { Lasso = true };
        select.Pressed(new Position(90, 90), false);
        select.Moved(new Position(310, 90), true);
        select.Moved(new Position(310, 310), true);
        select.Moved(new Position(200, 310), true);
        select.Moved(new Position(200, 200), true);
        select.Moved(new Position(90, 200), true);
        select.Released(new Position(90, 95));

        // An L shape: top left, top right and bottom right, not bottom left.
        Assert.Equal(3, select.Selected.Count);
        Assert.DoesNotContain(editor.Map.FindProvinceAt(new Position(150, 250))!, select.Selected);
    }

    [AvaloniaFact]
    public void Dragging_a_selected_province_moves_the_whole_selection_in_one_step()
    {
        (MapView view, MapEditor editor) = Grid();
        SelectTool select = new SelectTool(view, editor) { FitToNeighbours = false };
        string topLeft = editor.Map.FindProvinceAt(new Position(150, 150))!;
        string topRight = editor.Map.FindProvinceAt(new Position(250, 150))!;
        select.SelectOnly(new[] { topLeft, topRight });
        int steps = editor.History.UndoCount;

        Drag(select, new Position(150, 150), new Position(150, 20), false);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal("Move provinces", editor.History.NextUndoName);
        Assert.Equal(topLeft, editor.Map.FindProvinceAt(new Position(150, 20)));
        Assert.Equal(topRight, editor.Map.FindProvinceAt(new Position(250, 20)));
        Assert.Equal(2, select.Selected.Count);
    }

    [AvaloniaFact]
    public void Escape_during_a_move_drag_moves_nothing()
    {
        (MapView view, MapEditor editor) = Grid();
        SelectTool select = new SelectTool(view, editor);
        select.SelectOnly(new[] { editor.Map.FindProvinceAt(new Position(150, 150))! });
        int steps = editor.History.UndoCount;
        select.Pressed(new Position(150, 150), false);
        select.Moved(new Position(150, 40), true);
        Assert.True(select.IsMoving);
        select.Cancel();
        select.Released(new Position(150, 40));
        Assert.Equal(steps, editor.History.UndoCount);
        Assert.Single(select.Selected);
    }

    [AvaloniaFact]
    public void Cut_and_paste_carry_a_province_with_a_hole_and_its_island()
    {
        // A square with a smaller square inside: the outer one has a hole.
        // Before the fix after 0.41.0 it could not be copied, so Ctrl+X
        // left it; now both go, and pasting puts both back, hole and all.
        MapView view = NewView(out MapEditor editor);
        editor.Execute(new DrawLineCommand(Square(100, 100, 200), 1));
        editor.Execute(new DrawLineCommand(Square(150, 150, 50), 1));
        EditingSession session = new EditingSession(view, editor);
        session.Selection.SelectAll();
        session.CutSelected();
        Assert.Equal(2, session.CopiedCount);
        Assert.Equal(0, editor.Map.ProvinceCount);

        CommandResult? pasted = session.Paste(new Position(200, 200));

        Assert.NotNull(pasted);
        Assert.True(pasted!.WasDone, pasted.RefusalReason);
        Assert.Equal(2, editor.Map.ProvinceCount);
        string outer = editor.Map.FindProvinceAt(new Position(120, 120))!;
        string inner = editor.Map.FindProvinceAt(new Position(175, 175))!;
        Assert.NotEqual(outer, inner);
        Assert.Equal(2, editor.Map.GetProvince(outer).Rings.Count);
    }

    [AvaloniaFact]
    public void The_straight_pen_draws_its_nodes_and_closes_on_the_first_one()
    {
        MapView view = NewView(out MapEditor editor);
        PenTool pen = new PenTool(view, editor) { StraightSegments = true };
        Click(pen, new Position(100, 100));
        Click(pen, new Position(300, 100));
        Click(pen, new Position(500, 500));
        pen.RemoveLastNode();
        Assert.Equal(2, pen.Nodes.Count);
        Click(pen, new Position(300, 300));
        Click(pen, new Position(100, 300));
        Click(pen, new Position(102, 101));  // the first node again: closed

        Assert.Empty(pen.Nodes);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(new[] { editor.Map.Provinces[0].Id }, new[] { editor.Map.FindProvinceAt(new Position(200, 200)) });
        // Straight: a node position is a corner of the province.
        Assert.Null(editor.Map.FindProvinceAt(new Position(99, 200)));
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(101, 200)));

        // An open line finished with Enter (FinishNodes) cuts the square.
        Click(pen, new Position(200, 90));
        Click(pen, new Position(200, 310));
        pen.FinishNodes();
        Assert.Equal(2, editor.Map.ProvinceCount);
    }

    [AvaloniaFact]
    public void Painting_sweeps_values_onto_provinces_in_one_step_and_shift_click_picks_one_up()
    {
        (MapView view, MapEditor editor) = Grid();
        CategoryChoice breton = new CategoryChoice("ch-b", "Breton", new MapColour(10, 20, 30));
        AttributeDefinition culture = AttributeDefinition.MakeCategory("at-c", "Culture", new[] { breton });
        editor.Execute(new CreateAttributeCommand(culture));
        PaintTool paint = new PaintTool(view, editor) { AttributeId = "at-c" };
        int steps = editor.History.UndoCount;

        // No value chosen yet: nothing is painted (never "no value" by mistake).
        paint.Pressed(new Position(150, 150), false);
        paint.Released(new Position(150, 150));
        Assert.Equal(steps, editor.History.UndoCount);
        paint.Value = AttributeValue.FromChoice("ch-b");
        paint.ValueChosen = true;

        paint.Pressed(new Position(150, 150), false);
        paint.Moved(new Position(250, 150), true);
        paint.Moved(new Position(250, 250), true);
        Assert.Equal(3, paint.Marked.Count);
        paint.Released(new Position(250, 250));

        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal(AttributeValue.FromChoice("ch-b"), editor.Attributes.ValueOf("at-c", editor.Map.FindProvinceAt(new Position(250, 250))!));
        Assert.Null(editor.Attributes.ValueOf("at-c", editor.Map.FindProvinceAt(new Position(150, 250))!));

        paint.Value = null;
        paint.Pressed(new Position(150, 150), true);  // Shift: pick up
        Assert.Equal(AttributeValue.FromChoice("ch-b"), paint.Value);
        Assert.Equal(steps + 1, editor.History.UndoCount);
    }

    [AvaloniaFact]
    public void Dragging_a_corner_resizes_the_selection_round_its_centre()
    {
        MapView view = NewView(out MapEditor editor);
        editor.Execute(new DrawLineCommand(Square(100, 100, 100), 1));
        SelectTool select = new SelectTool(view, editor);
        select.SelectAll();
        TransformTool transform = new TransformTool(view, editor, select) { FitToNeighbours = false };

        // The bottom-right corner (200, 200) dragged to (250, 250): twice
        // as far from the centre (150, 150), so twice the size.
        transform.Pressed(new Position(200, 200), false);
        transform.Moved(new Position(250, 250), true);
        Assert.Equal(2, transform.CurrentScale);
        transform.Released(new Position(250, 250));

        Assert.Equal("Resize province", editor.History.NextUndoName);
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(55, 55)));
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(245, 245)));

        // The round handle above the box turns it; Shift: steps of 15 degrees.
        BoundingBox box = transform.SelectionBox()!.Value;
        Position handle = new Position((box.MinX + box.MaxX) / 2, box.MinY - TransformTool.TurnHandlePixels);
        transform.Pressed(handle, true);
        transform.Moved(new Position(box.MaxX + 300, 150), true);
        Assert.Equal(90, transform.CurrentAngle);
        transform.Cancel();
    }

    [AvaloniaFact]
    public void A_side_square_stretches_one_way_and_Shift_on_a_corner_stretches_freely()
    {
        MapView view = NewView(out MapEditor editor);
        editor.Execute(new DrawLineCommand(Square(100, 100, 100), 1));
        SelectTool select = new SelectTool(view, editor);
        select.SelectAll();
        TransformTool transform = new TransformTool(view, editor, select) { FitToNeighbours = false };

        // The right side's square (200, 150) dragged to (250, 150): twice
        // as far from the centre across, the height unchanged.
        transform.Pressed(new Position(200, 150), false);
        transform.Moved(new Position(250, 170), true);
        Assert.Equal(2, transform.CurrentScale);
        Assert.Equal(1, transform.CurrentScaleY);
        transform.Released(new Position(250, 170));
        Assert.Equal("Stretch province", editor.History.NextUndoName);
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(60, 150)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(150, 90)));

        // Shift on the bottom-right corner (250, 200): width and height each
        // follow the mouse (the width back to 100, the height to 200).
        transform.Pressed(new Position(250, 200), true);
        transform.Moved(new Position(200, 250), true);
        Assert.Equal(0.5, transform.CurrentScale);
        Assert.Equal(2, transform.CurrentScaleY);
        transform.Cancel();
    }

    [AvaloniaFact]
    public void The_mirror_buttons_flip_the_selection_as_one_undo_step()
    {
        MapView view = NewView(out MapEditor editor);
        // An L: a bar on top, a foot under its right half.
        editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300), new Position(200, 300),
            new Position(200, 200), new Position(100, 200), new Position(100, 100),
        }, 1));
        EditingSession session = new EditingSession(view, editor);
        session.Selection.SelectAll();
        int steps = editor.History.UndoCount;

        session.MirrorSelected(true);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal("Mirror province", editor.History.NextUndoName);
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(150, 250)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(250, 250)));

        // Upside down: the bar goes to the bottom, the foot (left) to the top.
        session.MirrorSelected(false);
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(150, 150)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(250, 150)));
    }

    [AvaloniaFact]
    public void Copy_paste_cut_delete_and_select_all_work_through_the_session()
    {
        (MapView view, MapEditor editor) = Grid();
        EditingSession session = new EditingSession(view, editor);
        string topLeft = editor.Map.FindProvinceAt(new Position(150, 150))!;
        session.Selection.SelectOnly(new[] { topLeft });

        Assert.Equal(1, session.CopySelected());
        // No cursor over the map in a test: the copy lands 30 pixels down
        // and right, onto the grid, and is refused (it would vanish).
        Assert.False(session.Paste()!.WasDone);

        session.SelectAll();
        Assert.Equal(4, session.Selection.Selected.Count);
        session.Selection.SelectOnly(new[] { topLeft });
        session.CutSelected();
        Assert.Equal(3, editor.Map.ProvinceCount);
        Assert.Equal(1, session.CopiedCount);

        // Pasting where it was cut from: the hole is empty, so it fits,
        // and the pasted province becomes the selection.
        CommandResult pasted = session.Paste(new Position(150, 150))!;
        Assert.True(pasted.WasDone, pasted.RefusalReason);
        Assert.Equal(4, editor.Map.ProvinceCount);
        Assert.Single(session.Selection.Selected);

        session.Selection.SelectAll();
        Assert.True(session.DeleteSelected()!.WasDone);
        Assert.Equal(0, editor.Map.ProvinceCount);
        session.Undo();
        Assert.Equal(4, editor.Map.ProvinceCount);
    }

    private static void Drag(SelectTool select, Position from, Position to, bool shift)
    {
        select.Pressed(from, shift);
        select.Moved(new Position((from.X + to.X) / 2, (from.Y + to.Y) / 2), true);
        select.Moved(to, true);
        select.Released(to);
    }

    private static void Click(IMapTool tool, Position at)
    {
        tool.Pressed(at, false);
        tool.Released(at);
    }

    // A 2 x 2 grid of 100-unit squares from (100, 100) to (300, 300).
    private static (MapView View, MapEditor Editor) Grid()
    {
        MapView view = NewView(out MapEditor editor);
        editor.Execute(new DrawLineCommand(Square(100, 100, 200), 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(200, 100), new Position(200, 300) }, 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(100, 200), new Position(300, 200) }, 1));
        Assert.Equal(4, editor.Map.ProvinceCount);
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
