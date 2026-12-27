// LookWindowTests.cs
//
// WHAT: the map's look in the real window (0.19.0): the K key shows and
// hides the names of regions, the View > Borders items change which
// borders are drawn, the menu's ticks follow, and the "Names and borders"
// window changes the look at once. Also pictures for people: the demo map
// by regions with names and only the borders between regions
// (artifacts/visual-tests/names-window-0.19.0.png) and the look window
// (artifacts/visual-tests/look-window-0.19.0.png).

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Labels;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.LookTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class LookWindowTests
{
    [AvaloniaFact]
    public void Shift_N_and_the_View_menu_change_the_maps_look()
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
            window.ShowMapModeAt(MapModeList.PositionOf(window.MapModes, family.Id, family.Levels[1].Id));
            Dispatcher.UIThread.RunJobs();
            long changes = session.Editor.ChangeCount;

            window.KeyPressQwerty(PhysicalKey.N, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();
            Assert.True(session.Editor.Look.ShowNames);
            Assert.True(view.Painter.Look.ShowNames);
            Assert.True(window.FindControl<CheckBox>("NamesMenuCheck")!.IsChecked);
            Assert.True(session.Editor.ChangeCount > changes, "the look is saved with the map: a change is unsaved");

            MenuItem valuesOnly = window.FindControl<MenuItem>("ValueBordersMenuItem")!;
            valuesOnly.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(BorderDisplay.ValuesOnly, session.Editor.Look.Borders);
            Assert.True(window.FindControl<CheckBox>("ValueBordersMenuCheck")!.IsChecked);
            Assert.False(window.FindControl<CheckBox>("AllBordersMenuCheck")!.IsChecked);

            MapImages.Save(window.CaptureRenderedFrame()!, "names-window-0.19.0.png");
            Assert.True(view.Painter.Names.LastDrawnCount > 0, "the regions are named");

            // K again hides the names; Ctrl+K does nothing.
            window.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.Control);
            Assert.True(session.Editor.Look.ShowNames);
            window.KeyPressQwerty(PhysicalKey.N, RawInputModifiers.Shift);
            Assert.False(session.Editor.Look.ShowNames);
        }
        finally
        {
            window.Close();
        }
    }

    // The project owner's addition: with the smaller level shown, the larger
    // groups' borders are drawn thicker (picture: larger-group-borders-0.19.0.png).
    [AvaloniaFact]
    public void Larger_groups_get_thicker_borders_in_a_smaller_levels_map_mode()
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
            window.ShowMapModeAt(MapModeList.PositionOf(window.MapModes, family.Id, family.Levels[0].Id));
            Dispatcher.UIThread.RunJobs();
            AttributeColouring areas = Assert.IsType<AttributeColouring>(view.Painter.Colouring);

            // Two provinces of different regions are one level apart; of one area, none.
            string? apart = null;
            string? near = null;
            string first = session.Editor.Map.Provinces[0].Id;
            string? firstRegion = family.GroupAtLevel(session.Editor.Attributes.ValueOf(family.Id, first)!.ChoiceId!, family.Levels[1].Id)?.Id;
            foreach (Model.Geometry.Province province in session.Editor.Map.Provinces)
            {
                string group = session.Editor.Attributes.ValueOf(family.Id, province.Id)!.ChoiceId!;
                string? region = family.GroupAtLevel(group, family.Levels[1].Id)?.Id;
                if (region != firstRegion)
                {
                    apart ??= province.Id;
                }
                else if (province.Id != first)
                {
                    near ??= province.Id;
                }
            }

            Assert.Equal(1, areas.LargerGroupsApart(first, apart!));
            Assert.Equal(0, areas.LargerGroupsApart(first, near!));

            window.SetLook(session.Editor.Look with { ShowNames = true, Borders = BorderDisplay.ValuesOnly, LargerGroupBorders = true });
            Dispatcher.UIThread.RunJobs();
            MapImages.Save(window.CaptureRenderedFrame()!, "larger-group-borders-0.19.0.png");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_look_window_changes_the_look_at_once()
    {
        List<MapLook> applied = new List<MapLook>();
        List<MapModeEntry> modes = new List<MapModeEntry>
        {
            new MapModeEntry(null, null, "Provinces", "1"),
            new MapModeEntry("at-religion", null, "Religion", "2"),
        };
        MapLook start = (MapLook.Default with { ShowNames = true, ShowStatePanel = false, Substates = new SubstateLook { Shown = true }, StateNames = new StateNameStyle { Own = StateNameForm.Long } }).WithStatePanelAttribute("at-faith", true);
        LookWindow look = new LookWindow(start, () => modes, applied.Add);
        look.Show();
        try
        {
            List<CheckBox> boxes = new List<CheckBox>();
            foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(look))
            {
                if (item is CheckBox box)
                {
                    boxes.Add(box);
                }
            }

            CheckBox religion = boxes.Find(box => (string?)box.Content == "Religion")!;
            Assert.True(religion.IsChecked);
            religion.IsChecked = false;
            Assert.Equal(new[] { "at-religion" }, applied[^1].HiddenModes);
            Assert.False(applied[^1].ShowsNamesIn("at-religion"));

            CheckBox bold = boxes.Find(box => (string?)box.Content == "Bold")!;
            bold.IsChecked = false;
            Assert.False(applied[^1].Bold);
            Assert.Equal(new[] { "at-religion" }, applied[^1].HiddenModes);

            MapImages.Save(look.CaptureRenderedFrame()!, "look-window-0.19.0.png");

            // "Reset" keeps the state panel's settings, which this window does not show (format 1.22).
            Button reset = null!;
            foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(look))
            {
                if (item is Button button && ButtonWords.Of(button) == "Reset")
                {
                    reset = button;
                }
            }

            reset.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.True(applied[^1].Bold);
            Assert.False(applied[^1].ShowStatePanel);
            Assert.Equal(new[] { "at-faith" }, applied[^1].StatePanelAttributes);
            Assert.True(applied[^1].Substates.Shown);  // nor the substates' (format 1.28)
        }
        finally
        {
            look.Close();
        }
    }
}
