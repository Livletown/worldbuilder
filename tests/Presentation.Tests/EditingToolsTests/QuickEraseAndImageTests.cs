// QuickEraseAndImageTests.cs
//
// WHAT: tests of three step 13 wishes of the project owner:
//   - while a pen (Draw, Draw straight) is in use, a RIGHT-drag erases
//     the borders it crosses, and the pen stays the tool in use;
//   - holding the Space bar, a left-drag moves the view with any tool;
//   - the Move image tool moves the background image and resizes it by a
//     corner, keeping its proportions (its place is part of the map).
// Also: a new empty map shows the Draw tool's settings.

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
