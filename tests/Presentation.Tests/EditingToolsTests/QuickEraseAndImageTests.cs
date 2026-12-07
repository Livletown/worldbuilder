// QuickEraseAndImageTests.cs
//
// WHAT: tests of three step 13 wishes of the project owner:
//   - while a pen (Draw, Draw straight) is in use, a RIGHT-drag erases
//     the borders it crosses, and the pen stays the tool in use;
//   - holding the Space bar, a left-drag moves the view with any tool;
//   - the Move image tool moves the background image and resizes it by a
//     corner, keeping its proportions (its place is part of the map).
// Also: a new empty map shows the Draw tool's settings.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

using Window = Worldbuilder.Presentation.Tests.EditingToolsTests.RiverAndCityToolTests;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class QuickEraseAndImageTests
{
    [AvaloniaFact]
    public void A_right_drag_with_the_pen_erases_borders_and_keeps_the_pen()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            window.PickTool(ToolChoice.Draw);
            // Cut the square in two with a straight line from top to bottom.
            Window.Stroke(window, new Position(800, 250), new Position(800, 750));
            Assert.Equal(2, session.Editor.Map.ProvinceCount);

            // Right-drag across the new line: it is erased, the provinces join again.
            MapView view = window.FindControl<MapView>("MapArea")!;
            window.MouseDown(Window.ToWindow(window, view, new Position(700, 500)), MouseButton.Right);
            for (int step = 1; step <= 10; step++)
            {
                window.MouseMove(Window.ToWindow(window, view, new Position(700 + step * 20, 500)), RawInputModifiers.RightMouseButton);
            }

            window.MouseUp(Window.ToWindow(window, view, new Position(900, 500)), MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, session.Editor.Map.ProvinceCount);
            Assert.Equal(ToolChoice.Draw, session.CurrentTool);
            Assert.Same(session.Pen, view.Tool);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Holding_Space_a_left_drag_moves_the_view_instead_of_drawing()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            window.PickTool(ToolChoice.Draw);
            MapView view = window.FindControl<MapView>("MapArea")!;
            view.Focus();
            Position before = view.Viewport.ToScreen(new Position(0, 0));
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Window.Stroke(window, new Position(800, 250), new Position(800, 750));
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);

            Assert.Equal(1, session.Editor.Map.ProvinceCount);  // nothing drawn
            Assert.NotEqual(before, view.Viewport.ToScreen(new Position(0, 0)));  // the view moved
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_Move_image_tool_moves_the_image_and_resizes_it_keeping_its_proportions()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.SetBackground(new BackgroundImage("old map.png", new BoundingBox(100, 100, 300, 200)));
        BackgroundTool tool = new BackgroundTool(view, editor);
        Position Screen(double x, double y) => view.Viewport.ToScreen(new Position(x, y));

        // Move: grab the middle, drop 50 to the right and 20 down.
        tool.Pressed(Screen(200, 150), false);
        tool.Moved(Screen(250, 170), true);
        tool.Released(Screen(250, 170));
        Assert.Equal(new BoundingBox(150, 120, 350, 220), editor.Background!.Area);

        // Resize: drag the bottom-right corner; the top-left one stays, the proportions (2:1) too.
        tool.Pressed(Screen(350, 220), false);
        tool.Moved(Screen(550, 250), true);
        tool.Released(Screen(550, 250));
        BoundingBox area = editor.Background!.Area;
        Assert.Equal(150, area.MinX, 6);
        Assert.Equal(120, area.MinY, 6);
        Assert.Equal(2.0, (area.MaxX - area.MinX) / (area.MaxY - area.MinY), 6);
        Assert.Equal(400, area.MaxX - area.MinX, 6);
        Assert.Equal("old map.png", editor.Background.FileName);
    }

    [AvaloniaFact]
    public void The_Move_image_tool_stretches_one_way_and_turns_the_image()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.SetBackground(new BackgroundImage("old map.png", new BoundingBox(100, 100, 300, 200)));
        BackgroundTool tool = new BackgroundTool(view, editor);
        Position Screen(double x, double y) => view.Viewport.ToScreen(new Position(x, y));

        // The right side's square (300, 150): only the width changes, the left side stays.
        tool.Pressed(Screen(300, 150), false);
        tool.Moved(Screen(400, 180), true);
        tool.Released(Screen(400, 180));
        BoundingBox area = editor.Background!.Area;
        Assert.Equal(100, area.MinX, 6);
        Assert.Equal(400, area.MaxX, 6);
        Assert.Equal(100, area.MinY, 6);
        Assert.Equal(200, area.MaxY, 6);

        // The round handle above the top's middle (250, 100), dragged round
        // to the right of the centre (250, 150): a quarter turn clockwise
        // (Shift: steps of 15 degrees).
        Position handle = Screen(250, 100);
        handle = new Position(handle.X, handle.Y - BackgroundTool.TurnHandlePixels);
        tool.Pressed(handle, true);
        tool.Moved(Screen(600, 150), true);
        tool.Released(Screen(600, 150));
        Assert.Equal(90, editor.Background!.AngleDegrees);
        Assert.Equal("Turn image", editor.History.NextUndoName);
        Assert.Equal(area, editor.Background.Area);  // turning keeps the box
        editor.Undo();
        Assert.Equal(0, editor.Background!.AngleDegrees);
    }

    [AvaloniaFact]
    public void A_turned_image_is_resized_along_its_own_sides_and_its_opposite_corner_stays()
    {
        BackgroundFrame frame = new BackgroundFrame(new BoundingBox(0, 0, 200, 100), 90);
        // Turned a quarter clockwise round (100, 50): the top-left corner is now at (150, -50).
        List<Position> corners = frame.Corners();
        Assert.Equal(150, corners[0].X, 9);
        Assert.Equal(-50, corners[0].Y, 9);
        Assert.True(frame.Contains(new Position(100, 120)));
        Assert.False(frame.Contains(new Position(10, 50)));

        // The bottom-right corner (50, 150 on the map) dragged 100 further
        // along the picture's own width (down on the map), freely.
        BackgroundFrame bigger = frame.CornerDraggedTo(2, new Position(50, 250), false, 1);
        Position stays = bigger.Corners()[0];
        Assert.Equal(150, stays.X, 9);
        Assert.Equal(-50, stays.Y, 9);
        Assert.Equal(300, bigger.Area.MaxX - bigger.Area.MinX, 9);
        Assert.Equal(100, bigger.Area.MaxY - bigger.Area.MinY, 9);
        Assert.Equal(90, bigger.AngleDegrees);
    }

    [AvaloniaFact]
    public void A_new_empty_map_shows_the_Draw_settings()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            window.PickTool(ToolChoice.Island);
            window.StartEmptyMap();
            window.PickTool(ToolChoice.Draw);
            Assert.True(window.FindControl<WrapPanel>("DrawControls")!.IsVisible);
            Assert.False(window.FindControl<WrapPanel>("IslandControls")!.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }
}
