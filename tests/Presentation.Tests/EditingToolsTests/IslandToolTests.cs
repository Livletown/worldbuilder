// IslandToolTests.cs
//
// WHAT: tests of the Island tool (step 13, subset 3.2) and its controls in
// the main window (3.3): a drag from the centre sets the size and shows a
// preview; Re-roll changes it; Apply adds the islands in one undo step;
// the window's controls set the number of islands and provinces; a
// picture of the preview is saved for people
// (artifacts/visual-tests/island-tool-step-13.png).
//
// WHY: the planner and the command are tested in the model (subset 1.7);
// these tests check what a user really does with the mouse and the bar.

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

using Window = Worldbuilder.Presentation.Tests.EditingToolsTests.RiverAndCityToolTests;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class IslandToolTests
{
    [AvaloniaFact]
    public void A_drag_sets_the_size_and_Apply_adds_the_island_in_one_step()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        IslandTool tool = new IslandTool(view, editor);

        // The view shows map units 1:1 at first, so screen and map positions match.
        Position centre = view.Viewport.ToScreen(new Position(400, 300));
        tool.Pressed(centre, false);
        tool.Moved(new Position(centre.X + 120, centre.Y), true);
        tool.Released(new Position(centre.X + 120, centre.Y));

        Assert.NotNull(tool.Plan);
        Assert.Single(tool.Plan!.Outlines);
        Assert.Equal(120 / view.Viewport.Scale, tool.Settings.Radius, 6);
        Assert.Equal(0, tool.Settings.Direction, 6);

        IslandPlan before = tool.Plan;
        tool.Reroll();
        Assert.NotSame(before, tool.Plan);

        Assert.True(tool.Apply());
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal("Add island", editor.History.NextUndoName);
        Assert.Null(tool.Plan);
        editor.Undo();
        Assert.Equal(0, editor.Map.ProvinceCount);
    }

    [AvaloniaFact]
    public void Shift_places_more_islands_and_Apply_adds_them_all_in_one_step()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        IslandTool tool = new IslandTool(view, editor);

        DragIsland(tool, view.Viewport.ToScreen(new Position(300, 300)), false);
        DragIsland(tool, view.Viewport.ToScreen(new Position(800, 300)), true);
        DragIsland(tool, view.Viewport.ToScreen(new Position(1300, 300)), true);
        Assert.Equal(3, tool.PlacedGroups);

        // Ctrl+Z (the tool's own step) takes back the last one placed.
        Assert.NotNull(tool.UndoOwnStep());
        Assert.Equal(2, tool.PlacedGroups);

        Assert.True(tool.Apply());
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal("Add islands", editor.History.NextUndoName);
        editor.Undo();
        Assert.Equal(0, editor.Map.ProvinceCount);
    }

    private static void DragIsland(IslandTool tool, Position centre, bool shift)
    {
        tool.Pressed(centre, shift);
        tool.Moved(new Position(centre.X + 100, centre.Y), true);
        tool.Released(new Position(centre.X + 100, centre.Y));
    }

    [AvaloniaFact]
    public void The_window_bar_sets_islands_and_provinces_and_Apply_adds_them()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            window.PickTool(ToolChoice.Island);
            Assert.Equal(ToolChoice.Island, session.CurrentTool);
            Assert.True(window.FindControl<WrapPanel>("IslandControls")!.IsVisible);
            Assert.False(window.FindControl<WrapPanel>("SplitRow")!.IsVisible);
            Assert.Equal("Island", window.FindControl<TextBlock>("ToolNameText")!.Text);
            window.FindControl<NumericUpDown>("IslandCountBox")!.Value = 4;
            window.FindControl<NumericUpDown>("IslandProvincesBox")!.Value = 10;

            // A drag below and to the right of the square drawn by OpenWithIsland (400..1200 x 300..700).
            Window.Stroke(window, new Position(1420, 820), new Position(1500, 820));
            Assert.NotNull(session.Islands.Plan);
            Assert.Equal(4, session.Islands.Plan!.Outlines.Count + session.Islands.Plan.LeftOut);
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "island-tool-step-13.png");
            Assert.Contains("island(s)", window.FindControl<TextBlock>("IslandHint")!.Text);

            int islands = session.Islands.Plan.Outlines.Count;
            window.FindControl<Button>("IslandApplyButton")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.True(session.Editor.Map.ProvinceCount >= 1 + islands, window.FindControl<TextBlock>("MessageText")!.Text);
            Assert.Equal(islands == 1 ? "Add island" : "Add islands", session.Editor.History.NextUndoName);
            Assert.StartsWith("Added " + islands + " island(s)", window.FindControl<TextBlock>("MessageText")!.Text);
            Assert.Null(session.Islands.Plan);
        }
        finally
        {
            window.Close();
        }
    }
}
