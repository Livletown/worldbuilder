// RiverAndCityToolTests.cs
//
// WHAT: the River and City tools (step 7b) in the real main window, with
// (simulated) mouse and keyboard events: a river drawn as a water channel
// carves a fjord into an island, the side panel switches it off again, a
// click adds a city, dragging moves it, the Delete key removes it, Ctrl+Z
// brings it back, leaving the City tool unselects, and the pen follows a
// magnet river. Step 10c: the panel sets a city's value, and the map mode
// of that attribute fills the city's square with the value's colour.
// A picture of the result is saved for the step report.
//
// WHY: as WindowDrawingTests: the whole chain a user goes through
// (window -> map view -> tool -> command -> redraw) is checked.

using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class RiverAndCityToolTests
{
    [AvaloniaFact]
    public void A_channel_river_carves_a_fjord_and_the_panel_switches_it_off()
    {
        MainWindow window = OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            window.FindControl<CheckBox>("RiverChannelCheck")!.IsChecked = true;
            window.FindControl<RadioButton>("RiverToolButton")!.IsChecked = true;
            session.UseTool(ToolChoice.River);
            session.Rivers.Effects = new RiverEffects(false, false, true, 10);
            session.Rivers.ChannelWidthPixels = 30;

            Stroke(window, new Position(800, 150), new Position(800, 550));
            Assert.Single(session.Editor.Features.Rivers);
            Assert.Equal(1, session.Editor.Map.ProvinceCount);
            Assert.Null(session.Editor.Map.FindProvinceAt(new Position(800, 450)));
            Assert.NotNull(session.Editor.Map.FindProvinceAt(new Position(800, 650)));

            // The new river is selected: the panel shows it and switches it off.
            FeaturePanel panel = window.FindControl<FeaturePanel>("FeatureSidePanel")!;
            Assert.True(panel.IsVisible);
            River river = session.Features.SelectedRiver!;
            CommandResult result = panel.ChangeEffects(river.Effects with { Channel = false })!;
            Assert.True(result.WasDone, result.RefusalReason);
            Assert.NotNull(session.Editor.Map.FindProvinceAt(new Position(800, 450)));

            // Switched on again for the picture, with two cities.
            Assert.True(panel.ChangeEffects(river.Effects)!.WasDone);
            session.UseTool(ToolChoice.City);
            Click(window, new Position(600, 600));
            Click(window, new Position(1000, 400));
            Assert.Equal(2, session.Editor.Features.Cities.Count);
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "rivers-and-cities.png");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Cities_are_added_dragged_deleted_with_the_key_and_undone()
    {
        MainWindow window = OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            session.UseTool(ToolChoice.City);
            Click(window, new Position(600, 600));
            City city = Assert.Single(session.Editor.Features.Cities);
            Assert.Equal(city.Id, session.Features.SelectedId);

            Stroke(window, new Position(600, 600), new Position(700, 650));
            City moved = session.Editor.Features.Cities[0];
            Assert.Equal(city.Id, moved.Id);
            Assert.True(SegmentMath.Distance(moved.Position, new Position(700, 650)) < 2, moved.Position.ToString());

            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(session.Editor.Features.Cities);
            Assert.Null(session.Features.SelectedId);

            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(session.Editor.Features.Cities);

            // Leaving the City tool unselects; Delete then removes nothing.
            Click(window, new Position(700, 650));
            Assert.NotNull(session.Features.SelectedId);
            session.UseTool(ToolChoice.Draw);
            Assert.Null(session.Features.SelectedId);
            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(session.Editor.Features.Cities);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_pen_follows_a_magnet_river_and_a_click_selects_a_river()
    {
        MainWindow window = OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            session.UseTool(ToolChoice.River);
            session.Rivers.Effects = new RiverEffects(true, false, false, 10);
            Stroke(window, new Position(800, 300), new Position(820, 500), new Position(800, 700));
            River river = Assert.Single(session.Editor.Features.Rivers);

            // A click away from it selects nothing; a click on it selects it.
            Click(window, new Position(500, 500));
            Assert.Null(session.Features.SelectedId);
            Click(window, new Position(820, 500));
            Assert.Equal(river.Id, session.Features.SelectedId);

            // A pen line drawn a little beside the river follows it exactly.
            session.UseTool(ToolChoice.Draw);
            Stroke(window, new Position(800, 300), new Position(824, 500), new Position(800, 700));
            Assert.Equal(2, session.Editor.Map.ProvinceCount);
            // The river's bend is now a position of the border.
            Assert.True(HasPositionNear(session.Editor.Map, new Position(820, 500)));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_panel_sets_a_city_value_and_its_map_mode_colours_the_city()
    {
        MainWindow window = OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            CategoryChoice red = new CategoryChoice("ch-red", "Red folk", new MapColour(0xE0, 0x10, 0x10));
            AttributeDefinition culture = AttributeDefinition.MakeCategory("at-culture", "Culture", new[] { red });
            Assert.True(session.Editor.Execute(new CreateAttributeCommand(culture)).WasDone);
            session.UseTool(ToolChoice.City);
            Click(window, new Position(600, 600));
            City city = Assert.Single(session.Editor.Features.Cities);

            FeaturePanel panel = window.FindControl<FeaturePanel>("FeatureSidePanel")!;
            CommandResult result = panel.SetCityValue("at-culture", AttributeValue.FromChoice("ch-red"))!;
            Assert.True(result.WasDone, result.RefusalReason);
            Assert.Equal(AttributeValue.FromChoice("ch-red"), session.Editor.Attributes.ValueOf("at-culture", city.Id));

            // Leave the City tool so its selection mark does not cover the square.
            session.UseTool(ToolChoice.Pan);
            window.ShowMapMode("at-culture");
            Dispatcher.UIThread.RunJobs();
            Color seen = PixelAtMap(window, city.Position);
            Assert.True(seen.R > 180 && seen.G < 80 && seen.B < 80, seen.ToString());
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "city-values-step-10c.png");

            // Undo removes the value: the square is drawn as usual again (dark).
            session.Undo();
            Dispatcher.UIThread.RunJobs();
            Color after = PixelAtMap(window, city.Position);
            Assert.True(after.R < 100, after.ToString());
        }
        finally
        {
            window.Close();
        }
    }

    private static Color PixelAtMap(MainWindow window, Position where)
    {
        MapView view = window.FindControl<MapView>("MapArea")!;
        Point at = ToWindow(window, view, where);
        return RenderingTests.MapImages.PixelAt(window.CaptureRenderedFrame()!, (int)at.X, (int)at.Y);
    }

    private static bool HasPositionNear(ProvinceMap map, Position where)
    {
        foreach (Worldbuilder.Model.Geometry.Border border in map.Borders)
        {
            foreach (Position position in map.FullLine(border))
            {
                if (SegmentMath.Distance(position, where) < 1e-6)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Opens the main window with an empty map, then draws a square island
    // from map position (400, 300) to (1200, 700) with the Draw tool.
    private static MainWindow OpenWithIsland()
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
        window.Session!.UseTool(ToolChoice.Draw);
        Stroke(window, new Position(400, 300), new Position(1200, 300), new Position(1200, 700), new Position(400, 700), new Position(400, 300));
        Assert.Equal(1, window.Session.Editor.Map.ProvinceCount);
        return window;
    }

    // Holds the left button and moves through the given map positions in small steps.
    private static void Stroke(MainWindow window, params Position[] corners)
    {
        MapView view = window.FindControl<MapView>("MapArea")!;
        window.MouseDown(ToWindow(window, view, corners[0]), MouseButton.Left);
        for (int i = 0; i + 1 < corners.Length; i++)
        {
            for (int step = 1; step <= 10; step++)
            {
                double t = step / 10.0;
                Position a = corners[i];
                Position b = corners[i + 1];
                window.MouseMove(ToWindow(window, view, new Position(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t)), RawInputModifiers.LeftMouseButton);
            }
        }

        window.MouseUp(ToWindow(window, view, corners[corners.Length - 1]), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Click(MainWindow window, Position where)
    {
        MapView view = window.FindControl<MapView>("MapArea")!;
        Point at = ToWindow(window, view, where);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static Point ToWindow(Window window, MapView view, Position map)
    {
        Position screen = view.Viewport.ToScreen(map);
        return view.TranslatePoint(new Point(screen.X, screen.Y), window)!.Value;
    }
}
