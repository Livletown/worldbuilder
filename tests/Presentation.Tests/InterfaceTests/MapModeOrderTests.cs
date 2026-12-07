// MapModeOrderTests.cs
//
// WHAT: the user's own order of the map modes (format 1.21): the rules
// (MapModeOrder.Apply and Moved, without a window), and the real window:
// "Order of map modes" moves a mode, the "Map mode" list and its keys
// follow, Ctrl+click goes to the next mode of the new order, the order is
// in the map's look (so it is saved), and "Usual order" goes back.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class MapModeOrderTests
{
    private static readonly List<MapModeEntry> Usual = new List<MapModeEntry>
    {
        new MapModeEntry(null, null, "Provinces", "1"),
        new MapModeEntry("at-culture", null, "Culture", "2"),
        new MapModeEntry("at-geo", "lv-region", "Geography: Region", "3"),
        new MapModeEntry("at-geo", "lv-area", "Geography: Area", "4"),
    };

    [Fact]
    public void Named_modes_come_first_and_keys_follow_the_new_order()
    {
        List<MapModeEntry> ordered = MapModeOrder.Apply(Usual, new[] { "at-geo/lv-area", "at-gone", "at-culture" });
        Assert.Equal(new[] { "Geography: Area", "Culture", "Provinces", "Geography: Region" }, Names(ordered));
        Assert.Equal(new[] { "1", "2", "3", "4" }, ordered.ConvertAll(mode => mode.KeyLabel));

        // An empty order is the usual one.
        Assert.Equal(Names(Usual), Names(MapModeOrder.Apply(Usual, new List<string>())));
    }

    [Fact]
    public void Moving_jumps_over_the_shown_neighbour_and_others_keep_their_places()
    {
        // No order yet: Culture goes up over Provinces.
        List<string>? order = MapModeOrder.Moved(Usual, 1, true, Usual, new List<string>());
        Assert.Equal(new[] { "at-culture", "provinces", "at-geo/lv-region", "at-geo/lv-area" }, order);
        Assert.Null(MapModeOrder.Moved(Usual, 0, true, Usual, new List<string>()));   // already first
        Assert.Null(MapModeOrder.Moved(Usual, 3, false, Usual, new List<string>()));  // already last

        // Culture hidden by a filter and a removed attribute in the order keep their places.
        List<string> saved = new List<string> { "provinces", "at-culture", "at-gone", "at-geo/lv-region" };
        List<MapModeEntry> shown = MapModeOrder.Apply(new List<MapModeEntry> { Usual[0], Usual[2], Usual[3] }, saved);
        Assert.Equal(new[] { "Provinces", "Geography: Region", "Geography: Area" }, Names(shown));
        order = MapModeOrder.Moved(shown, 1, true, Usual, saved);  // Region up, over Provinces
        Assert.Equal(new[] { "at-geo/lv-region", "provinces", "at-culture", "at-gone", "at-geo/lv-area" }, order);
        order = MapModeOrder.Moved(shown, 0, false, Usual, saved);  // Provinces down, just after Region
        Assert.Equal(new[] { "at-culture", "at-gone", "at-geo/lv-region", "provinces", "at-geo/lv-area" }, order);
    }

    [Fact]
    public void A_key_named_twice_places_its_mode_once()
    {
        List<MapModeEntry> ordered = MapModeOrder.Apply(Usual, new[] { "at-culture", "at-culture" });
        Assert.Equal(new[] { "Culture", "Provinces", "Geography: Region", "Geography: Area" }, Names(ordered));
    }

    [AvaloniaFact]
    public void The_window_moves_a_mode_and_the_list_keys_and_ctrl_click_follow()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            AttributeDraft culture = new AttributeDraft { Name = "Culture", Kind = AttributeKind.Category };
            culture.AddChoice().Name = "Breton";
            Assert.True(panel.CreateAttribute(culture)!.WasDone);
            AttributeDraft religion = new AttributeDraft { Name = "Religion", Kind = AttributeKind.Category };
            religion.AddChoice().Name = "Sun";
            Assert.True(panel.CreateAttribute(religion)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Provinces", "Culture", "Religion" }, Names(window.MapModes));

            // Religion two places up: first, with key 1.
            MapModeOrderWindow orderWindow = window.OpenModeOrderWindow()!;
            orderWindow.List.SelectedIndex = 2;
            Assert.True(orderWindow.Move(true));
            Assert.True(orderWindow.Move(true));
            Assert.False(orderWindow.Move(true));  // already first
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Religion", "Provinces", "Culture" }, Names(window.MapModes));
            Assert.Equal("1", window.MapModes[0].KeyLabel);
            Assert.Equal("1  Religion", ((IList<string>)orderWindow.List.ItemsSource!)[0]);
            Assert.Equal(0, orderWindow.List.SelectedIndex);  // the moved mode stays chosen

            // Saved in the look, so in the file; the map counts as changed.
            Assert.Equal(new[] { religion.Id, "provinces", culture.Id }, window.Session!.Editor.Look.ModeOrder);

            // Key 1 and Ctrl+click follow the new order.
            window.ShowMapModeAt(0);
            Assert.Equal(religion.Id, window.ShownAttributeId);
            Assert.True(window.StepMapMode(false));
            Assert.Null(window.ShownAttributeId);  // Provinces comes next now

            // A new attribute goes at the end.
            AttributeDraft notes = new AttributeDraft { Name = "Notes", Kind = AttributeKind.Text };
            Assert.True(panel.CreateAttribute(notes)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Notes", window.MapModes[3].Name);

            // "Usual order" goes back.
            orderWindow.UseUsualOrder();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Provinces", "Culture", "Religion", "Notes" }, Names(window.MapModes));
            Assert.Empty(window.Session.Editor.Look.ModeOrder);
            orderWindow.Close();
        }
        finally
        {
            window.Close();
        }
    }

    private static List<string> Names(IReadOnlyList<MapModeEntry> modes)
    {
        List<string> names = new List<string>();
        foreach (MapModeEntry mode in modes)
        {
            names.Add(mode.Name);
        }

        return names;
    }
}
