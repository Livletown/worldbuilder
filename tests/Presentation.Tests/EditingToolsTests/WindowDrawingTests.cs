// WindowDrawingTests.cs
//
// WHAT: drawing in the real main window with (simulated) mouse and keyboard
// events: a closed stroke with the left button makes a province, Ctrl+Z
// undoes it, Ctrl+Y redoes it, the right button moves the map instead of
// drawing, the toolbar's Undo button follows the history, and Escape
// clears the selection.
//
// WHY: the other tool tests call the tools directly. This one checks the
// whole chain a user goes through: window -> map view -> tool -> command ->
// redraw, so a broken connection anywhere is caught.

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class WindowDrawingTests
{
    [AvaloniaFact]
    public void Drawing_with_the_mouse_then_undo_and_redo_with_the_keyboard()
    {
        MainWindow window = OpenWithEmptyMap();
        try
        {
            window.Session!.UseTool(ToolChoice.Draw);
            DrawSquare(window, MouseButton.Left);
            Assert.Equal(1, window.Session.Editor.Map.ProvinceCount);
            Assert.True(window.FindControl<MenuItem>("UndoButton")!.IsEnabled);

            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, window.Session.Editor.Map.ProvinceCount);
            Assert.False(window.FindControl<MenuItem>("UndoButton")!.IsEnabled);

            window.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, window.Session.Editor.Map.ProvinceCount);

            // The new province really appears on screen.
            MapView view = window.FindControl<MapView>("MapArea")!;
            Avalonia.Media.Imaging.WriteableBitmap? frame = window.CaptureRenderedFrame();
            RenderingTests.MapImages.Save(frame!, "drawn-square.png");
            Point inside = ToWindow(window, view, new Position(800, 500));
            Avalonia.Media.Color seen = RenderingTests.MapImages.PixelAt(frame!, (int)inside.X, (int)inside.Y);
            Assert.False(RenderingTests.MapImages.Near(MapPainter.BackgroundColour, seen), $"saw {seen}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_middle_button_moves_the_map_and_draws_nothing()
    {
        // Since step 13 the RIGHT button erases while a pen is in use
        // (QuickEraseAndImageTests.cs); the middle button still moves the map.
        MainWindow window = OpenWithEmptyMap();
        try
        {
            window.Session!.UseTool(ToolChoice.Draw);
            MapView view = window.FindControl<MapView>("MapArea")!;
            double offsetBefore = view.Viewport.OffsetX;
            DrawSquare(window, MouseButton.Middle);
            Assert.Empty(window.Session.Editor.Map.Borders);
            Assert.NotEqual(offsetBefore, view.Viewport.OffsetX);

            // With a tool that does not use it, the right button moves the map too.
            window.Session.UseTool(ToolChoice.Select);
            offsetBefore = view.Viewport.OffsetX;
            Point start = view.TranslatePoint(new Point(view.Bounds.Width / 2, view.Bounds.Height / 2), window)!.Value;
            window.MouseDown(start, MouseButton.Right);
            window.MouseMove(new Point(start.X + 60, start.Y), RawInputModifiers.RightMouseButton);
            window.MouseUp(new Point(start.X + 60, start.Y), MouseButton.Right);
            Assert.Equal(offsetBefore + 60, view.Viewport.OffsetX, 6);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Escape_clears_the_selection_and_switching_tools_keeps_it()
    {
        MainWindow window = OpenWithEmptyMap();
        try
        {
            window.Session!.UseTool(ToolChoice.Draw);
            DrawSquare(window, MouseButton.Left);
            window.Session.UseTool(ToolChoice.Select);
            MapView view = window.FindControl<MapView>("MapArea")!;
            Point inside = ToWindow(window, view, new Position(800, 500));
            window.MouseDown(inside, MouseButton.Left);
            window.MouseUp(inside, MouseButton.Left);
            Assert.Single(window.Session.Selection.Selected);

            window.Session.UseTool(ToolChoice.Draw);
            window.Session.UseTool(ToolChoice.Select);
            Assert.Single(window.Session.Selection.Selected);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(window.Session.Selection.Selected);
        }
        finally
        {
            window.Close();
        }
    }

    // Opens the main window, waits for the demo map, then starts an empty map.
    private static MainWindow OpenWithEmptyMap()
    {
        MainWindow window = new MainWindow();
        window.Show();
        Stopwatch watch = Stopwatch.StartNew();
        while (!window.DemoMapShown.IsCompleted && watch.Elapsed.TotalSeconds < 60)
        {
            Dispatcher.UIThread.RunJobs();
        }

        window.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // A square from map position (400, 300) to (1200, 700), drawn with the
    // mouse in small steps and closed at its start.
    private static void DrawSquare(MainWindow window, MouseButton button)
    {
        MapView view = window.FindControl<MapView>("MapArea")!;
        Position[] corners =
        {
            new Position(400, 300), new Position(1200, 300), new Position(1200, 700), new Position(400, 700), new Position(400, 300),
        };
        window.MouseDown(ToWindow(window, view, corners[0]), button);
        for (int i = 0; i + 1 < corners.Length; i++)
        {
            for (int step = 1; step <= 10; step++)
            {
                double t = step / 10.0;
                Position a = corners[i];
                Position b = corners[i + 1];
                window.MouseMove(ToWindow(window, view, new Position(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t)));
            }
        }

        window.MouseUp(ToWindow(window, view, corners[corners.Length - 1]), button);
        Dispatcher.UIThread.RunJobs();
    }

    // Map position -> pixel in the window. Read the viewport each time: the
    // right button moves the map while the square is "drawn".
    private static Point ToWindow(Window window, MapView view, Position map)
    {
        Position screen = view.Viewport.ToScreen(map);
        return view.TranslatePoint(new Point(screen.X, screen.Y), window)!.Value;
    }
}
