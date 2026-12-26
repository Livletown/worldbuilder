// MapModeTests.cs
//
// WHAT: map modes in step 8: the numbered list (plain provinces, then each
// attribute, a group family's levels largest first, keys 1 to 9 then 0);
// switching in the real window by key and in the list; keys typed into a
// box do not switch; the legend shows the shown mode with its counts,
// follows value changes, and the L key hides and shows it. Also a picture for
// people: the demo map by regions, with the legend
// (artifacts/visual-tests/map-modes-step-8.png).

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.LookTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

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
    public void Keys_and_the_list_switch_modes_and_the_legend_follows()
    {
        MainWindow window = OpenWithTwoProvinces(out string west, out string east);
        try
        {
            EditingSession session = window.Session!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            ComboBox list = window.FindControl<ComboBox>("MapModeBox")!;
            LegendBox legend = window.FindControl<LegendBox>("Legend")!;
            AttributeDefinition culture = AttributeDefinition.MakeCategory(StableIds.NewAttributeId(), "Culture",
                new[] { new CategoryChoice("ch-breton", "Breton", Red) });
            Assert.True(session.Editor.Execute(new CreateAttributeCommand(culture)).WasDone);
            Assert.True(session.Editor.Execute(new SetAttributeValueCommand(culture.Id, new[] { west }, AttributeValue.FromChoice("ch-breton"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "1  Provinces", "2  Culture" }, (IList<string>)list.ItemsSource!);

            // Key 2: Culture, with its legend (1 Breton, 1 without a value).
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(culture.Id, window.ShownAttributeId);
            Assert.Equal(1, list.SelectedIndex);
            Assert.IsType<AttributeColouring>(view.Painter.Colouring);
            Assert.True(legend.IsVisible);
            Assert.Equal(new[] { new LegendEntry(Red, "Breton", 1), new LegendEntry(null, MapLegend.NoValueLabel, 1) }, legend.Shown!.Entries);

            // A new value: the legend counts again; undo and redo too.
            Assert.True(session.Editor.Execute(new SetAttributeValueCommand(culture.Id, new[] { east }, AttributeValue.FromChoice("ch-breton"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { new LegendEntry(Red, "Breton", 2) }, legend.Shown!.Entries);
            session.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, legend.Shown!.Entries[0].ProvinceCount);
            session.Redo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, legend.Shown!.Entries[0].ProvinceCount);

            // A key with no mode (9) changes nothing; key 1: plain provinces.
            window.KeyPressQwerty(PhysicalKey.Digit9, RawInputModifiers.None);
            Assert.Equal(culture.Id, window.ShownAttributeId);
            window.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.ShownAttributeId);
            Assert.Equal(0, list.SelectedIndex);
            Assert.IsType<DistinctColouring>(view.Painter.Colouring);
            Assert.Equal("Provinces", legend.Shown!.Title);

            // Shift+2 also works (a French keyboard needs Shift for digits); Ctrl+2 does not.
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.Control);
            Assert.Null(window.ShownAttributeId);
            window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(culture.Id, window.ShownAttributeId);
            window.ShowMapMode(null);
            Dispatcher.UIThread.RunJobs();

            // Picking in the list still works.
            list.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(culture.Id, window.ShownAttributeId);
            Assert.Equal("Culture", legend.Shown!.Title);

            // Shift+L hides the legend, Shift+L again shows it; Ctrl+L does nothing here.
            window.KeyPressQwerty(PhysicalKey.L, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();
            Assert.False(legend.IsVisible);
            window.KeyPressQwerty(PhysicalKey.L, RawInputModifiers.Control);
            Assert.False(legend.IsVisible);
            window.KeyPressQwerty(PhysicalKey.L, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();
            Assert.True(legend.IsVisible);

            // Undoing the attribute's creation (three steps) goes back to plain provinces.
            session.Undo();
            session.Undo();
            session.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.ShownAttributeId);
            Assert.Equal("Provinces", legend.Shown!.Title);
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
            GroupPanelTests.ShowLargeMap(window);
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

    // On a map mode of regions, Shift+click takes the region of the province, not its county.
    [AvaloniaFact]
    public void Shift_click_with_Paint_picks_up_a_group_of_the_level_shown()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            GroupPanelTests.WaitForDemoMap(window);  // the example world: counties in regions
            EditingSession session = window.Session!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            window.ShowMapModeAt(MapModeList.PositionOf(window.MapModes, "at-lands", "lv-region"));
            window.PickTool(ToolChoice.Paint);
            session.Painter.Pressed(view.Viewport.ToScreen(ExampleWorld.Middle), true);
            Assert.True(session.Painter.ValueChosen);
            Assert.Equal("gr-west", session.Painter.Value?.ChoiceId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_long_legend_shows_its_first_lines_and_counts_the_rest()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeCategory("at-big", "Big", MakeChoices(1000)));
        List<string> ids = new List<string>();
        for (int i = 0; i < 1000; i++)
        {
            ids.Add("pv-" + i);
            book = book.WithValue("at-big", "pv-" + i, AttributeValue.FromChoice("ch-" + i));
        }

        ids.Add("pv-without");
        LegendBox box = new LegendBox();
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        box.Show(MapLegend.For(book, "at-big", null, ids));
        Assert.True(watch.ElapsedMilliseconds < 2000, $"the legend box took {watch.ElapsedMilliseconds} ms");

        List<string> texts = new List<string>();
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(box))
        {
            if (item is TextBlock text)
            {
                texts.Add(text.Text ?? "");
            }
        }

        Assert.Contains("Area 19", texts);
        Assert.DoesNotContain("Area 20", texts);
        Assert.Contains(MapLegend.NoValueLabel, texts);
        Assert.Contains("... and 980 more", texts);
    }

    // Step 10b bug: with the computer in dark mode, the legend's names were
    // white on the white box. Every text must be readable, whatever the theme.
    [AvaloniaFact]
    public void The_legend_text_can_be_read_in_dark_mode()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeCategory("at-c", "Culture", MakeChoices(2)));
        book = book.WithValue("at-c", "pv-1", AttributeValue.FromChoice("ch-0"));
        Window window = new Window { RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark };
        LegendBox box = new LegendBox();
        window.Content = box;
        window.Show();
        try
        {
            box.Show(MapLegend.For(book, "at-c", null, new List<string> { "pv-1", "pv-2" }));
            Dispatcher.UIThread.RunJobs();
            int checkedTexts = 0;
            foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(box))
            {
                if (item is TextBlock text)
                {
                    Avalonia.Media.ISolidColorBrush? brush = text.Foreground as Avalonia.Media.ISolidColorBrush;
                    Assert.NotNull(brush);
                    Assert.True(Contrast.Between(brush, ((Avalonia.Controls.Border)box.Content!).Background) >= Contrast.Readable, text.Text + " cannot be read on the legend");
                    checkedTexts++;
                }
            }

            Assert.True(checkedTexts >= 4, "the title, a name, its count and (no value) should all be there");
        }
        finally
        {
            window.Close();
        }
    }

    private static List<CategoryChoice> MakeChoices(int count)
    {
        List<CategoryChoice> choices = new List<CategoryChoice>();
        for (int i = 0; i < count; i++)
        {
            choices.Add(new CategoryChoice("ch-" + i, "Area " + i, Red));
        }

        return choices;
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
