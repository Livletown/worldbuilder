// MapModeTests.cs
//
// WHAT: map modes in step 8: the numbered list (plain provinces, then each
// attribute, a group family's levels largest first, keys 1 to 9 then 0);
// switching in the real window by key and by button; keys typed into a box
// do not switch; the legend shows the shown mode with its counts, follows
// value changes, and hides when "Legend" is unticked. Also a picture for
// people: the demo map by regions, with the legend
// (artifacts/visual-tests/map-modes-step-8.png).

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;
using FantasyMap.Presentation.Interface;
using FantasyMap.Presentation.Rendering;
using FantasyMap.Presentation.Tests.RenderingTests;
using Xunit;

namespace FantasyMap.Presentation.Tests.InterfaceTests;

public sealed class MapModeTests
{
    private static readonly MapColour Red = new MapColour(200, 0, 0);

    [Fact]
    public void Modes_are_numbered_in_order_with_group_levels_largest_first()
    {
        AttributeBook book = AttributeBook.Empty
            .WithNewAttribute(AttributeDefinition.MakeCategory("at-culture", "Culture", new[] { new CategoryChoice("ch-1", "Breton", Red) }))
            .WithNewAttribute(AttributeDefinition.MakeGroups("at-geo", "Geography",
                new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") }, new ProvinceGroup[0]))
            .WithNewAttribute(AttributeDefinition.KeepFromNewerApp("at-new", "Future", "{}"))
            .WithNewAttribute(AttributeDefinition.MakeText("at-notes", ""));

        List<MapModeEntry> modes = MapModeList.Build(book);

        Assert.Equal(
            new[]
            {
                new MapModeEntry(null, null, "Provinces", "1"),
                new MapModeEntry("at-culture", null, "Culture", "2"),
                new MapModeEntry("at-geo", "lv-region", "Geography: Region", "3"),
                new MapModeEntry("at-geo", "lv-area", "Geography: Area", "4"),
                new MapModeEntry("at-notes", null, "(no name)", "5"),
            },
            modes);
        Assert.Equal(3, MapModeList.PositionOf(modes, "at-geo", "lv-area"));
        Assert.Equal(2, MapModeList.PositionOf(modes, "at-geo", "lv-deleted")); // the family's largest level
        Assert.Equal(0, MapModeList.PositionOf(modes, "at-deleted", null));
    }

    [Fact]
    public void Keys_1_to_9_then_0_give_the_first_ten_modes()
    {
        Assert.Equal(0, MapModeList.PositionOfKey(Key.D1));
        Assert.Equal(8, MapModeList.PositionOfKey(Key.D9));
        Assert.Equal(9, MapModeList.PositionOfKey(Key.D0));
        Assert.Equal(4, MapModeList.PositionOfKey(Key.NumPad5));
        Assert.Equal(-1, MapModeList.PositionOfKey(Key.A));

        // Twelve attributes: modes 11 to 13 have no key.
        AttributeBook book = AttributeBook.Empty;
        for (int i = 0; i < 12; i++)
        {
            book = book.WithNewAttribute(AttributeDefinition.MakeText("at-" + i, "Notes " + i));
        }

        List<MapModeEntry> modes = MapModeList.Build(book);
        Assert.Equal("0", modes[9].KeyLabel);
        Assert.Equal("", modes[10].KeyLabel);
        Assert.Equal(13, modes.Count);
    }

    [AvaloniaFact]
    public void Keys_and_buttons_switch_modes_and_the_legend_follows()
    {
        MainWindow window = OpenWithTwoProvinces(out string west, out string east);
        try
        {
            EditingSession session = window.Session!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            MapModeBar bar = window.FindControl<MapModeBar>("ModeBar")!;
            LegendBox legend = window.FindControl<LegendBox>("Legend")!;
            AttributeDefinition culture = AttributeDefinition.MakeCategory(StableIds.NewAttributeId(), "Culture",
                new[] { new CategoryChoice("ch-breton", "Breton", Red) });
            Assert.True(session.Editor.Execute(new CreateAttributeCommand(culture)).WasDone);
            Assert.True(session.Editor.Execute(new SetAttributeValueCommand(culture.Id, new[] { west }, AttributeValue.FromChoice("ch-breton"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "1  Provinces", "2  Culture" }, bar.ButtonNames);

            // Key 2: Culture, with its legend (1 Breton, 1 without a value).
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(culture.Id, window.ShownAttributeId);
            Assert.Equal(1, bar.PressedPosition);
            Assert.IsType<AttributeColouring>(view.Painter.Colouring);
            Assert.True(legend.IsVisible);
            Assert.Equal(new[] { new LegendEntry(Red, "Breton", 1), new LegendEntry(null, MapLegend.NoValueLabel, 1) }, legend.Shown!.Entries);

            // A new value: the legend counts again.
            Assert.True(session.Editor.Execute(new SetAttributeValueCommand(culture.Id, new[] { east }, AttributeValue.FromChoice("ch-breton"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { new LegendEntry(Red, "Breton", 2) }, legend.Shown!.Entries);

            // A key with no mode (9) changes nothing; key 1: plain provinces.
            window.KeyPressQwerty(PhysicalKey.Digit9, RawInputModifiers.None);
            Assert.Equal(culture.Id, window.ShownAttributeId);
            window.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.ShownAttributeId);
            Assert.IsType<DistinctColouring>(view.Painter.Colouring);
            Assert.Equal("Provinces", legend.Shown!.Title);

            // The Culture button.
            ToggleButton cultureButton = Buttons(bar)[1];
            cultureButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(culture.Id, window.ShownAttributeId);
            Assert.True(cultureButton.IsChecked);
            Assert.False(Buttons(bar)[0].IsChecked);

            // Clicking the pressed button again keeps it pressed.
            cultureButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.True(Buttons(bar)[1].IsChecked);

            // Unticking "Legend" hides it.
            bar.LegendWanted = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(legend.IsVisible);
            bar.LegendWanted = true;
            Assert.True(legend.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_digit_typed_into_a_box_does_not_switch_modes()
    {
        MainWindow window = OpenWithTwoProvinces(out string west, out _);
        try
        {
            EditingSession session = window.Session!;
            AttributeDefinition notes = AttributeDefinition.MakeText(StableIds.NewAttributeId(), "Notes");
            Assert.True(session.Editor.Execute(new CreateAttributeCommand(notes)).WasDone);
            window.ShowMapMode(null);
            session.Selection.Pressed(window.FindControl<MapView>("MapArea")!.Viewport.ToScreen(new Position(300, 500)), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(west, session.Selection.Selected[0]);

            TextBox box = FirstTextBox(window.FindControl<AttributePanel>("AttributeSidePanel")!);
            box.Focus();
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.ShownAttributeId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Picture_of_the_region_map_mode_with_its_legend()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            GroupPanelTests.WaitForDemoMap(window);
            EditingSession session = window.Session!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDefinition family = GroupPanelTests.DemoFamily(session, view);
            Dispatcher.UIThread.RunJobs();
            int regions = MapModeList.PositionOf(window.MapModes, family.Id, family.Levels[1].Id);
            window.ShowMapModeAt(regions);
            Dispatcher.UIThread.RunJobs();
            LegendBox legend = window.FindControl<LegendBox>("Legend")!;
            Assert.Equal("Geography: Region", legend.Shown!.Title);
            Assert.Equal(12, legend.Shown.Entries.Count); // 12 regions, every province placed
            MapImages.Save(window.CaptureRenderedFrame()!, "map-modes-step-8.png");
        }
        finally
        {
            window.Close();
        }
    }

    // An empty map with two square provinces (West and East), Select tool on.
    private static MainWindow OpenWithTwoProvinces(out string west, out string east)
    {
        MainWindow window = new MainWindow();
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        window.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        EditingSession session = window.Session!;
        Position[] westSquare = { new(100, 300), new(500, 300), new(500, 700), new(100, 700), new(100, 300) };
        Position[] eastSquare = { new(700, 300), new(1100, 300), new(1100, 700), new(700, 700), new(700, 300) };
        Assert.True(session.Editor.Execute(new DrawLineCommand(westSquare, 1)).WasDone);
        Assert.True(session.Editor.Execute(new DrawLineCommand(eastSquare, 1)).WasDone);
        session.UseTool(ToolChoice.Select);
        west = session.Editor.Map.FindProvinceAt(new Position(300, 500))!;
        east = session.Editor.Map.FindProvinceAt(new Position(900, 500))!;
        return window;
    }

    private static List<ToggleButton> Buttons(MapModeBar bar)
    {
        List<ToggleButton> buttons = new List<ToggleButton>();
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(bar))
        {
            if (item is ToggleButton button && button is not CheckBox)
            {
                buttons.Add(button);
            }
        }

        return buttons;
    }

    private static TextBox FirstTextBox(Control panel)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(panel))
        {
            if (item is TextBox box)
            {
                return box;
            }
        }

        throw new Xunit.Sdk.XunitException("No text box in the panel.");
    }
}
