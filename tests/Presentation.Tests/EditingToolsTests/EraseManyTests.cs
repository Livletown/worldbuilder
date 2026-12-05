// EraseManyTests.cs
//
// WHAT: tests of "erase many at once" (the project owner's request after
// step 13):
//   - the Select tool picks lone lines and rivers with a click, and with a
//     rectangle those entirely inside it (with provinces and cities);
//   - Delete (EditingSession.DeleteSelected) erases the whole mixed
//     selection in one undo step;
//   - the Eraser's Rectangle and Lasso modes delete everything inside the
//     area in one undo step;
//   - the right-button eraser of the pens stays in Borders mode.
//
// WHY: these gestures can remove much of a map at once; their rules must
// hold without a person checking by eye. The view's zoom is 1 pixel per
// map unit, so screen and map positions are the same numbers here.

using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class EraseManyTests
{
    [AvaloniaFact]
    public void A_click_on_a_lone_line_or_a_river_selects_it_and_shift_click_adds_the_other()
    {
        (MapView view, MapEditor editor, string riverId) = Scene();
        SelectTool select = new SelectTool(view, editor);
        view.Tool = select;

        Click(select, new Position(450, 152), false);  // 2 pixels from the lone line
        Assert.Single(select.SelectedLoneLines);
        Assert.Empty(select.Selected);

        Click(select, new Position(603, 200), true);  // 3 pixels from the river, with Shift
        Assert.Single(select.SelectedLoneLines);
        Assert.Equal(new[] { riverId }, select.SelectedRivers);

        // A click on a province, without Shift: only the province now.
        Click(select, new Position(250, 250), false);
        Assert.Single(select.Selected);
        Assert.Empty(select.SelectedLoneLines);
        Assert.Empty(select.SelectedRivers);

        // Escape (ClearSelection) empties everything.
        Click(select, new Position(450, 152), true);
        Assert.True(select.HasSelection);
        select.ClearSelection();
        Assert.False(select.HasSelection);
    }

    [AvaloniaFact]
    public void A_rectangle_selects_what_is_inside_and_delete_erases_it_all_in_one_step()
    {
        (MapView view, MapEditor editor, string riverId) = Scene();
        EditingSession session = new EditingSession(view, editor);
        SelectTool select = session.Selection;
        view.Tool = select;
        int steps = editor.History.UndoCount;

        // Around everything except the right-hand province.
        Drag(select, new Position(50, 50), new Position(650, 350));
        Assert.Single(select.Selected);
        Assert.Single(select.SelectedCities);
        Assert.Single(select.SelectedLoneLines);
        Assert.Equal(new[] { riverId }, select.SelectedRivers);

        CommandResult result = session.DeleteSelected()!;
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal(1, editor.Map.ProvinceCount);  // the province outside the rectangle
        Assert.Empty(editor.Map.FindLoneBorderIds());
        Assert.Empty(editor.Features.Rivers);
        Assert.Empty(editor.Features.Cities);
        Assert.False(select.HasSelection);

        session.Undo();
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Single(editor.Map.FindLoneBorderIds());
        Assert.Single(editor.Features.Rivers);
        Assert.Single(editor.Features.Cities);
    }

    [AvaloniaFact]
    public void A_line_only_partly_inside_the_rectangle_is_not_selected()
    {
        (MapView view, MapEditor editor, _) = Scene();
        SelectTool select = new SelectTool(view, editor);

        // The lone line runs from x 400 to 500; the river from y 100 to 300.
        Drag(select, new Position(420, 120), new Position(650, 250));
        Assert.Empty(select.SelectedLoneLines);
        Assert.Empty(select.SelectedRivers);
    }

    [AvaloniaFact]
    public void Ctrl_a_selects_lone_lines_and_rivers_too()
    {
        (MapView view, MapEditor editor, _) = Scene();
        SelectTool select = new SelectTool(view, editor);
        select.SelectAll();
        Assert.Equal(2, select.Selected.Count);
        Assert.Single(select.SelectedLoneLines);
        Assert.Single(select.SelectedRivers);
        Assert.Single(select.SelectedCities);
    }

    [AvaloniaFact]
    public void The_eraser_rectangle_deletes_everything_inside_in_one_step()
    {
        (MapView view, MapEditor editor, _) = Scene();
        EraserTool eraser = new EraserTool(view, editor) { Mode = EraserMode.Rectangle };
        view.Tool = eraser;
        int steps = editor.History.UndoCount;

        eraser.Pressed(new Position(50, 50), false);
        eraser.Moved(new Position(300, 200), true);
        Assert.Equal(4, eraser.Area.Count);
        eraser.Moved(new Position(650, 350), true);
        eraser.Released(new Position(650, 350));

        Assert.Empty(eraser.Area);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal("Delete selection", editor.History.NextUndoName);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Empty(editor.Map.FindLoneBorderIds());
        Assert.Empty(editor.Features.Rivers);
        Assert.Empty(editor.Features.Cities);
    }

    [AvaloniaFact]
    public void The_eraser_lasso_deletes_only_what_its_shape_holds_and_a_click_deletes_nothing()
    {
        (MapView view, MapEditor editor, _) = Scene();
        EraserTool eraser = new EraserTool(view, editor) { Mode = EraserMode.Lasso };
        int steps = editor.History.UndoCount;

        // A click: no area, nothing erased.
        eraser.Pressed(new Position(150, 150), false);
        eraser.Released(new Position(150, 150));
        Assert.Equal(steps, editor.History.UndoCount);

        // A triangle round the lone line only.
        eraser.Pressed(new Position(350, 120), false);
        eraser.Moved(new Position(550, 120), true);
        eraser.Moved(new Position(450, 250), true);
        eraser.Released(new Position(351, 121));

        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Empty(editor.Map.FindLoneBorderIds());
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Single(editor.Features.Rivers);
    }

    [AvaloniaFact]
    public void The_right_button_eraser_of_the_pens_keeps_erasing_borders_whatever_the_eraser_mode()
    {
        (MapView view, MapEditor editor, _) = Scene();
        EditingSession session = new EditingSession(view, editor);
        session.Eraser.Mode = EraserMode.Rectangle;
        session.UseTool(ToolChoice.Draw);
        Assert.Same(session.RightButtonEraser, view.RightButtonTool);
        Assert.Equal(EraserMode.Lines, session.RightButtonEraser.Mode);
    }

    [AvaloniaFact]
    public void Changing_the_eraser_mode_during_a_drag_erases_nothing()
    {
        (MapView view, MapEditor editor, _) = Scene();
        EraserTool eraser = new EraserTool(view, editor) { Mode = EraserMode.Rectangle };
        int steps = editor.History.UndoCount;
        eraser.Pressed(new Position(50, 50), false);
        eraser.Moved(new Position(650, 350), true);
        eraser.Mode = EraserMode.Lasso;
        eraser.Released(new Position(650, 350));
        Assert.Equal(steps, editor.History.UndoCount);
        Assert.Empty(eraser.Area);
    }

    [AvaloniaFact]
    public void Undo_takes_lines_and_rivers_that_are_gone_out_of_the_selection()
    {
        (MapView view, MapEditor editor, string riverId) = Scene();
        SelectTool select = new SelectTool(view, editor);
        string lone = editor.Map.FindLoneBorderIds()[0];

        // Undo the city, then the river: the river leaves the selection.
        select.SelectAll();
        editor.Undo();
        editor.Undo();
        Assert.Empty(select.SelectedRivers);
        Assert.Equal(new[] { lone }, select.SelectedLoneLines);

        // Undo the lone line too: it leaves the selection.
        editor.Undo();
        Assert.Empty(select.SelectedLoneLines);
        Assert.NotNull(riverId);
    }

    [AvaloniaFact]
    public void Delete_with_only_cities_selected_deletes_them_and_scale_and_rotate_deletes_provinces_only()
    {
        (MapView view, MapEditor editor, _) = Scene();
        EditingSession session = new EditingSession(view, editor);
        session.Selection.SelectAll();

        // Scale and rotate: only the two provinces it shows.
        Assert.True(session.DeleteSelected(true)!.WasDone);
        Assert.Equal(0, editor.Map.ProvinceCount);
        Assert.Single(editor.Features.Cities);
        Assert.Single(editor.Map.FindLoneBorderIds());

        // Then the rest (city, lone line, river) with Select's Delete.
        Assert.True(session.DeleteSelected()!.WasDone);
        Assert.Empty(editor.Features.Cities);
        Assert.Empty(editor.Features.Rivers);
        Assert.Empty(editor.Map.FindLoneBorderIds());
    }

    [AvaloniaFact]
    public void A_press_on_a_selected_province_beside_a_river_still_moves_it()
    {
        (MapView view, MapEditor editor, string riverId) = Scene();
        SelectTool select = new SelectTool(view, editor) { FitToNeighbours = false };
        view.Tool = select;

        // A river along the inside of the left province, 3 pixels from the press.
        River inner = new River(StableIds.NewRiverId(), "Brook", new[] { new Position(203, 120), new Position(203, 280) }, null, RiverEffects.None);
        Assert.True(editor.Execute(new AddRiverCommand(inner, 1)).WasDone);
        string province = editor.Map.FindProvinceAt(new Position(250, 250))!;
        select.SelectOnly(new[] { province });

        select.Pressed(new Position(200, 200), false);
        select.Moved(new Position(200, 220), true);
        Assert.Empty(select.SelectedRivers);
        Assert.Equal(new[] { province }, select.Selected);
        Assert.True(select.IsMoving);
        select.Cancel();
        Assert.NotNull(riverId);
    }

    // The test scene: two square provinces (100..300 and 700..900 across,
    // 100..300 down), a lone line from (400,150) to (500,150), a river from
    // (600,100) to (600,300), and a city at (150,150).
    private static (MapView View, MapEditor Editor, string RiverId) Scene()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        editor.Execute(new DrawLineCommand(Square(100, 100, 200), 1));
        editor.Execute(new DrawLineCommand(Square(700, 100, 200), 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(400, 150), new Position(500, 150) }, 1));
        River river = new River(StableIds.NewRiverId(), "Test river", new[] { new Position(600, 100), new Position(600, 300) },
            null, RiverEffects.None);
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        editor.Execute(new AddCityCommand(new City(StableIds.NewCityId(), "Kemper", new Position(150, 150))));
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Single(editor.Map.FindLoneBorderIds());
        return (view, editor, river.Id);
    }

    private static void Click(SelectTool select, Position at, bool shift)
    {
        select.Pressed(at, shift);
        select.Released(at);
    }

    private static void Drag(SelectTool select, Position from, Position to)
    {
        select.Pressed(from, false);
        select.Moved(new Position((from.X + to.X) / 2, (from.Y + to.Y) / 2), true);
        select.Moved(to, true);
        select.Released(to);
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
