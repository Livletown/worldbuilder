// SelectToolClickTests.cs
//
// WHAT: the Select tool's clicks of 0.35.0: a left click selects one
// province, a right click the whole group or state of the map mode shown
// (Shift: added or taken out), a right DRAG still moves the map, and
// Ctrl+click (Ctrl+right click) shows the next (previous) map mode, going
// round. Also the window-free rule MapModeSteps.Next.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class SelectToolClickTests
{
    private static readonly Position West = new Position(300, 500);
    private static readonly Position East = new Position(900, 500);

    [AvaloniaFact]
    public void A_right_click_selects_what_the_window_calls_the_whole_group()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300), new Position(100, 300), new Position(100, 100),
        }, 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(200, 50), new Position(200, 350) }, 1));
        SelectTool select = new SelectTool(view, editor);
        string left = editor.Map.FindProvinceAt(new Position(150, 200))!;
        string right = editor.Map.FindProvinceAt(new Position(250, 200))!;

        // Without GroupOf a right click selects one province, like a left click.
        select.RightClicked(new Position(150, 200), KeyModifiers.None);
        Assert.Equal(new[] { left }, select.Selected);

        // With GroupOf: the clicked one first (a merge keeps it), then the others.
        select.GroupOf = id => new[] { left, right };
        select.RightClicked(new Position(250, 200), KeyModifiers.None);
        Assert.Equal(new[] { right, left }, select.Selected);

        // Shift+right click on a selected one takes the whole group out.
        select.RightClicked(new Position(150, 200), KeyModifiers.Shift);
        Assert.Empty(select.Selected);

        // A left click selects one province even with GroupOf set.
        select.Pressed(new Position(150, 200), false);
        select.Released(new Position(150, 200));
        Assert.Equal(new[] { left }, select.Selected);

        // A right click outside every province clears the selection.
        select.RightClicked(new Position(500, 500), KeyModifiers.None);
        Assert.Empty(select.Selected);
    }

    [AvaloniaFact]
    public void Real_right_clicks_select_a_whole_state_and_a_right_drag_still_moves_the_map()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            session.Selection.MacKeys = false;  // Windows keys on every computer (the Mac keys are tested below)
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDraft draft = new AttributeDraft { Name = "States", Kind = AttributeKind.States };
            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Dispatcher.UIThread.RunJobs();

            // Both provinces in one state, France.
            session.Selection.SelectAll();
            Assert.True(panel.PlaceSelectionInNewState(draft.Id, "France")!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(draft.Id, window.ShownAttributeId);

            // A real left click: one province.
            Point west = RiverAndCityToolTests.ToWindow(window, view, West);
            window.MouseDown(west, MouseButton.Left);
            window.MouseUp(west, MouseButton.Left);
            Assert.Single(session.Selection.Selected);

            // A real right click: the whole state (both provinces).
            window.MouseDown(west, MouseButton.Right);
            window.MouseUp(west, MouseButton.Right);
            Assert.Equal(2, session.Selection.Selected.Count);
            Assert.Equal(session.Editor.Map.FindProvinceAt(West), session.Selection.Selected[0]);

            // On a Mac, Ctrl+click is a right click: the whole state too.
            session.Selection.ClearSelection();
            session.Selection.MacKeys = true;
            window.MouseDown(west, MouseButton.Left, RawInputModifiers.Control);
            window.MouseUp(west, MouseButton.Left, RawInputModifiers.Control);
            Assert.Equal(2, session.Selection.Selected.Count);
            session.Selection.MacKeys = false;

            // A shaky right click (3 pixels) still selects, and the map does not move.
            session.Selection.ClearSelection();
            double offsetShaky = view.Viewport.OffsetX;
            window.MouseDown(west, MouseButton.Right);
            window.MouseMove(new Point(west.X + 3, west.Y), RawInputModifiers.RightMouseButton);
            window.MouseUp(new Point(west.X + 3, west.Y), MouseButton.Right);
            Assert.Equal(2, session.Selection.Selected.Count);
            Assert.Equal(offsetShaky, view.Viewport.OffsetX, 6);

            // Shift+right click on a selected province takes the whole state out.
            window.MouseDown(west, MouseButton.Right, RawInputModifiers.Shift);
            window.MouseUp(west, MouseButton.Right, RawInputModifiers.Shift);
            Assert.Empty(session.Selection.Selected);

            // Another tool (the eraser) does not select with a right click.
            session.UseTool(ToolChoice.Erase);
            window.MouseDown(west, MouseButton.Right);
            window.MouseUp(west, MouseButton.Right);
            Assert.Empty(session.Selection.Selected);
            session.UseTool(ToolChoice.Select);

            // A right drag moves the map (catching up the first pixels) and leaves the selection alone.
            session.Selection.ClearSelection();
            double offsetBefore = view.Viewport.OffsetX;
            window.MouseDown(west, MouseButton.Right);
            window.MouseMove(new Point(west.X + 60, west.Y), RawInputModifiers.RightMouseButton);
            window.MouseUp(new Point(west.X + 60, west.Y), MouseButton.Right);
            Assert.Equal(offsetBefore + 60, view.Viewport.OffsetX, 6);
            Assert.Empty(session.Selection.Selected);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Ctrl_click_shows_the_next_map_mode_and_ctrl_right_click_the_previous_one()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            session.Selection.MacKeys = false;  // Windows keys on every computer (the Mac keys are tested below)
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDraft draft = new AttributeDraft { Name = "Culture", Kind = AttributeKind.Category };
            draft.AddChoice().Name = "Breton";
            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, window.MapModes.Count);  // Provinces, Culture
            window.ShowMapMode(null);

            // Ctrl+click: Culture, and nothing selected.
            Point west = RiverAndCityToolTests.ToWindow(window, view, West);
            window.MouseDown(west, MouseButton.Left, RawInputModifiers.Control);
            window.MouseUp(west, MouseButton.Left, RawInputModifiers.Control);
            Assert.Equal(draft.Id, window.ShownAttributeId);
            Assert.Empty(session.Selection.Selected);

            // Ctrl+click again: round to the first mode, Provinces.
            window.MouseDown(west, MouseButton.Left, RawInputModifiers.Control);
            window.MouseUp(west, MouseButton.Left, RawInputModifiers.Control);
            Assert.Null(window.ShownAttributeId);

            // Ctrl+right click: the previous mode (round to the last one, Culture).
            window.MouseDown(west, MouseButton.Right, RawInputModifiers.Control);
            window.MouseUp(west, MouseButton.Right, RawInputModifiers.Control);
            Assert.Equal(draft.Id, window.ShownAttributeId);
            Assert.Empty(session.Selection.Selected);

            // A Mac's keys: Cmd+click shows the next mode, Cmd+right click the
            // previous one, and Ctrl+click is a right click (a province here,
            // since Culture has no groups or states).
            session.Selection.MacKeys = true;
            window.MouseDown(west, MouseButton.Left, RawInputModifiers.Meta);
            window.MouseUp(west, MouseButton.Left, RawInputModifiers.Meta);
            Assert.Null(window.ShownAttributeId);
            window.MouseDown(west, MouseButton.Right, RawInputModifiers.Meta);
            window.MouseUp(west, MouseButton.Right, RawInputModifiers.Meta);
            Assert.Equal(draft.Id, window.ShownAttributeId);
            Assert.Empty(session.Selection.Selected);
            window.MouseDown(west, MouseButton.Left, RawInputModifiers.Control);
            window.MouseUp(west, MouseButton.Left, RawInputModifiers.Control);
            Assert.Equal(draft.Id, window.ShownAttributeId);
            Assert.Single(session.Selection.Selected);
            session.Selection.ClearSelection();
            session.Selection.MacKeys = false;

            // Shift still adds to the selection.
            window.MouseDown(west, MouseButton.Left);
            window.MouseUp(west, MouseButton.Left);
            Point east = RiverAndCityToolTests.ToWindow(window, view, East);
            window.MouseDown(east, MouseButton.Left, RawInputModifiers.Shift);
            window.MouseUp(east, MouseButton.Left, RawInputModifiers.Shift);
            Assert.Equal(2, session.Selection.Selected.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void Next_goes_round_both_ways()
    {
        Assert.Equal(1, MapModeSteps.Next(4, 0, false));
        Assert.Equal(0, MapModeSteps.Next(4, 3, false));
        Assert.Equal(3, MapModeSteps.Next(4, 0, true));
        Assert.Equal(1, MapModeSteps.Next(4, 2, true));
        Assert.Equal(-1, MapModeSteps.Next(1, 0, false));
    }

    [Fact]
    public void A_right_click_on_rulers_and_holders_selects_top_states()
    {
        Assert.Equal(0, MapModeSteps.StateLevelOf(FunctionMapModes.RulersKey));
        Assert.Equal(0, MapModeSteps.StateLevelOf(FunctionMapModes.HoldersPrefix + "Duke"));
        Assert.Equal(2, MapModeSteps.StateLevelOf(FunctionMapModes.StateValueKeyOf("at-1", 2)));
        Assert.Equal(2, MapModeSteps.StateLevelOf(StateLevels.KeyOf(2)));
        Assert.Equal(0, MapModeSteps.StateLevelOf(null));
    }
}
