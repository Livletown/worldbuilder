// CityAttributeTests.cs
//
// WHAT: cities behave like provinces for attributes (step 10c), in the
// real main window: a city picked with the City tool shows in the
// attribute panel and gets a value there; its map mode colours the
// city's square; a rectangle with the Select tool selects cities with the
// provinces; one value or one group is set on both at once; the Paint tool
// paints a city it sweeps over; the legend counts cities.
//
// WHY: the project owner asked that cities "behave pretty much like
// provinces" for groups, painting, rectangle selection and the legend.

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Xunit;
using Avalonia.Headless.XUnit;

using Window = Worldbuilder.Presentation.Tests.EditingToolsTests.RiverAndCityToolTests;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class CityAttributeTests
{
    private static readonly CategoryChoice Red = new CategoryChoice("ch-red", "Red folk", new MapColour(0xE0, 0x10, 0x10));

    // The island map with a "Culture" category and one city at (600, 600).
    private static (MainWindow Window, City City) IslandWithCity()
    {
        MainWindow window = Window.OpenWithIsland();
        EditingSession session = window.Session!;
        AttributeDefinition culture = AttributeDefinition.MakeCategory("at-culture", "Culture", new[] { Red });
        Assert.True(session.Editor.Execute(new CreateAttributeCommand(culture)).WasDone);
        session.UseTool(ToolChoice.City);
        Window.Click(window, new Position(600, 600));
        return (window, Assert.Single(session.Editor.Features.Cities));
    }

    [AvaloniaFact]
    public void A_city_picked_with_the_City_tool_gets_a_value_in_the_attribute_panel_and_is_coloured()
    {
        (MainWindow window, City city) = IslandWithCity();
        try
        {
            EditingSession session = window.Session!;
            Assert.Equal(new[] { city.Id }, session.Selection.SelectedCities);
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;

            CommandResult result = panel.SetValueForSelection("at-culture", AttributeValue.FromChoice("ch-red"))!;

            Assert.True(result.WasDone, result.RefusalReason);
            Assert.Equal(AttributeValue.FromChoice("ch-red"), session.Editor.Attributes.ValueOf("at-culture", city.Id));
            session.UseTool(ToolChoice.Pan);
            window.ShowMapMode("at-culture");
            Dispatcher.UIThread.RunJobs();
            Color seen = Window.PixelAtMap(window, city.Position);
            Assert.True(seen.R > 180 && seen.G < 80 && seen.B < 80, seen.ToString());
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "city-values-step-10c.png");

            // The legend counts the city in its line.
            LegendEntry redLine = window.FindControl<LegendBox>("Legend")!.Shown!.Entries[0];
            Assert.Equal(1, redLine.ProvinceCount);

            session.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.True(Window.PixelAtMap(window, city.Position).R < 100);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_rectangle_selects_cities_with_provinces_and_a_group_is_set_on_both()
    {
        (MainWindow window, City city) = IslandWithCity();
        try
        {
            EditingSession session = window.Session!;
            AttributeDefinition family = AttributeDefinition.MakeGroups("at-geo", "Geography",
                new[] { new GroupLevel("lv-realm", "Realm") }, new ProvinceGroup[0]);
            Assert.True(session.Editor.Execute(new CreateAttributeCommand(family)).WasDone);
            session.UseTool(ToolChoice.Select);

            // From the sea round the island: the island and its city.
            Window.Stroke(window, new Position(350, 250), new Position(1250, 750));
            Assert.Single(session.Selection.Selected);
            Assert.Equal(new[] { city.Id }, session.Selection.SelectedCities);

            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            CommandResult result = panel.PlaceSelectionInNewGroup("at-geo", "lv-realm", "The Crown")!;
            Assert.True(result.WasDone, result.RefusalReason);
            AttributeValue? cityGroup = session.Editor.Attributes.ValueOf("at-geo", city.Id);
            Assert.NotNull(cityGroup);
            Assert.Equal(cityGroup, session.Editor.Attributes.ValueOf("at-geo", session.Selection.Selected[0]));

            // A click on the city alone selects only the city; Escape clears.
            Window.Click(window, city.Position);
            Assert.Empty(session.Selection.Selected);
            Assert.Single(session.Selection.SelectedCities);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_Paint_tool_paints_a_city_it_sweeps_over()
    {
        (MainWindow window, City city) = IslandWithCity();
        try
        {
            EditingSession session = window.Session!;
            session.UseTool(ToolChoice.Paint);

            // The window paints the map mode shown (and resets the Paint
            // tool's attribute when its paint row is refreshed), so the
            // mode is shown and every queued job run before the value is set.
            window.ShowMapMode("at-culture");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("at-culture", session.Painter.AttributeId);

            // The value is chosen in the Paint row, as a user does.
            ComboBox values = window.FindControl<ComboBox>("PaintValueBox")!;
            values.SelectedIndex = new System.Collections.Generic.List<string>((System.Collections.Generic.IEnumerable<string>)values.ItemsSource!).IndexOf("Red folk");
            Dispatcher.UIThread.RunJobs();
            Assert.True(session.Painter.ValueChosen);

            // Through the city's real place: on macOS the window's layout
            // differs, so the click meant for (600, 600) lands elsewhere.
            Position at = city.Position;
            Window.Stroke(window, new Position(at.X - 50, at.Y), new Position(at.X + 50, at.Y));

            string provinceId = session.Editor.Map.Provinces[0].Id;
            AttributeValue? cityValue = session.Editor.Attributes.ValueOf("at-culture", city.Id);
            AttributeValue? provinceValue = session.Editor.Attributes.ValueOf("at-culture", provinceId);
            string state = "city " + cityValue + ", province " + provinceValue + ", city at " + city.Position
                + ", scale " + window.FindControl<Rendering.MapView>("MapArea")!.Viewport.Scale;
            Assert.True(Equals(AttributeValue.FromChoice("ch-red"), cityValue), state);
            Assert.True(Equals(AttributeValue.FromChoice("ch-red"), provinceValue), state);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Clicks_Ctrl_A_rename_dates_and_deletion_treat_cities_like_provinces()
    {
        (MainWindow window, City city) = IslandWithCity();
        try
        {
            EditingSession session = window.Session!;
            session.UseTool(ToolChoice.Select);
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;

            // Shift-click on the province adds it; Shift-click on the city takes it out.
            window.MouseDown(Window.ToWindow(window, window.FindControl<Rendering.MapView>("MapArea")!, new Position(900, 400)), MouseButton.Left, RawInputModifiers.Shift);
            window.MouseUp(Window.ToWindow(window, window.FindControl<Rendering.MapView>("MapArea")!, new Position(900, 400)), MouseButton.Left, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(session.Selection.Selected);
            Assert.Single(session.Selection.SelectedCities);
            window.MouseDown(Window.ToWindow(window, window.FindControl<Rendering.MapView>("MapArea")!, city.Position), MouseButton.Left, RawInputModifiers.Shift);
            window.MouseUp(Window.ToWindow(window, window.FindControl<Rendering.MapView>("MapArea")!, city.Position), MouseButton.Left, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(session.Selection.SelectedCities);

            // Ctrl+A selects the city too; with one city alone, the panel renames it.
            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(session.Selection.SelectedCities);
            Window.Click(window, city.Position);
            Assert.True(panel.RenameSelected("Kemper")!.WasDone);
            Assert.Equal("Kemper", session.Editor.Features.Cities[0].Name);

            // A value over dates reaches the city.
            Assert.True(session.Editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066))).WasDone);
            CommandResult span = panel.SetValueOverSpanForSelection("at-culture", AttributeValue.FromChoice("ch-red"), "dt-1066", null)!;
            Assert.True(span.WasDone, span.RefusalReason);
            Assert.Equal(AttributeValue.FromChoice("ch-red"), session.Editor.Timed.StateAt("dt-1066").ValueOf("at-culture", city.Id));

            // A deleted city leaves the selection.
            Assert.True(session.Editor.Execute(new DeleteCityCommand(city.Id)).WasDone);
            Assert.Empty(session.Selection.SelectedCities);
        }
        finally
        {
            window.Close();
        }
    }
}
