// GroupPanelTests.cs
//
// WHAT: group families in the real main window (step 7 part B): creating a
// family shows its largest level as a map mode; the panel places selected
// provinces in a new or existing group (colouring the map); in a level's
// map mode a RIGHT click with the Select tool selects the whole group (a
// left click one province, since 0.35.0); in other map modes a right click
// selects one province. Also a picture of the demo map
// coloured by regions, for people (artifacts/visual-tests/group-map-mode.png).

using System.Collections.Generic;
using Avalonia;
using System.Diagnostics;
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
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class GroupPanelTests
{
    private static readonly Position West = new Position(300, 500);
    private static readonly Position East = new Position(900, 500);

    [AvaloniaFact]
    public void Provinces_are_placed_in_groups_and_a_right_click_selects_the_whole_group()
    {
        MainWindow window = OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDraft draft = new AttributeDraft { Name = "Geography", Kind = AttributeKind.Groups };
            draft.AddLevel(true).Name = "Area";
            draft.AddLevel(true).Name = "Region";
            string region = draft.Levels[1].Id;

            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(draft.Id, window.ShownAttributeId);
            Assert.Equal(region, window.ShownLevelId); // the largest level first
            ComboBox modes = window.FindControl<ComboBox>("MapModeBox")!;
            Assert.Equal("2  Geography: Region", ((IList<string>)modes.ItemsSource!)[modes.SelectedIndex]);
            Assert.Equal("3  Geography: Area", ((IList<string>)modes.ItemsSource!)[modes.SelectedIndex + 1]);

            // West alone: a new region "Brittany" (the first palette colour).
            Click(session, view, West, false);
            Assert.True(panel.PlaceSelectionInNewGroup(draft.Id, region, "Brittany")!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(Color.FromRgb(0x3A, 0x7B, 0xD5), PixelAt(window, view, West)));
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, PixelAt(window, view, East)));
            string brittany = session.Editor.Attributes.Find(draft.Id)!.Groups[0].Id;

            // In the region map mode, clicking West selects West only (East is in no region yet).
            Click(session, view, East, false);
            Assert.True(panel.PlaceSelectionInGroup(draft.Id, region, brittany)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(Color.FromRgb(0x3A, 0x7B, 0xD5), PixelAt(window, view, East)));

            // Now both are in Brittany: a left click selects one, a right click both.
            Click(session, view, West, false);
            Assert.Single(session.Selection.Selected);
            RightClick(session, view, West, false);
            Assert.Equal(2, session.Selection.Selected.Count);
            Assert.Equal(session.Editor.Map.FindProvinceAt(West), session.Selection.Selected[0]);

            // Shift+right click takes the whole group out again.
            RightClick(session, view, East, true);
            Assert.Empty(session.Selection.Selected);

            // In the plain map mode, a right click selects one province.
            window.ShowMapMode(null);
            RightClick(session, view, West, false);
            Assert.Single(session.Selection.Selected);

            // Ctrl+Z (through the editor) takes East back out of Brittany.
            session.Undo();
            Assert.Single(session.Editor.Attributes.ProvincesInGroup(draft.Id, brittany));

            // Removing the shown level (Region) falls back to the largest level left (Area).
            window.ShowMapMode(draft.Id, region);
            AttributeDraft edited = AttributeDraft.From(session.Editor.Attributes.Find(draft.Id)!);
            edited.RemoveLevel(edited.Levels[1]);
            Assert.True(panel.ChangeAttribute(edited)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(draft.Id, window.ShownAttributeId);
            Assert.Equal(draft.Levels[0].Id, window.ShownLevelId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Picture_of_the_demo_map_coloured_by_regions()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            ShowLargeMap(window);
            EditingSession session = window.Session!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDefinition family = DemoFamily(session, view);
            window.ShowMapMode(family.Id, family.Levels[1].Id);
            session.UseTool(ToolChoice.Select);
            session.Selection.RightClicked(new Position(view.Bounds.Width / 2, view.Bounds.Height / 2), KeyModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(session.Selection.Selected.Count > 1);
            MapImages.Save(window.CaptureRenderedFrame()!, "group-map-mode.png");
        }
        finally
        {
            window.Close();
        }
    }

    // Regions are a 4 x 3 grid over the screen, areas a 12 x 9 grid inside
    // them; each province joins the area of the first screen point found in it.
    internal static AttributeDefinition DemoFamily(EditingSession session, MapView view)
    {
        GroupLevel areaLevel = new GroupLevel(StableIds.NewLevelId(), "Area");
        GroupLevel regionLevel = new GroupLevel(StableIds.NewLevelId(), "Region");
        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        for (int r = 0; r < 12; r++)
        {
            MapColour.TryParse(AttributeDraft.PaletteColour(r), out MapColour colour);
            groups.Add(new ProvinceGroup("gr-region" + r, "Region " + (r + 1), colour, regionLevel.Id, null));
        }

        for (int a = 0; a < 108; a++)
        {
            int column = a % 12;
            int row = a / 12;
            MapColour.TryParse(AttributeDraft.PaletteColour(a * 5), out MapColour colour);
            groups.Add(new ProvinceGroup("gr-area" + a, "Area " + (a + 1), colour, areaLevel.Id, "gr-region" + ((row / 3 * 4) + (column / 3))));
        }

        AttributeDefinition family = AttributeDefinition.MakeGroups(StableIds.NewAttributeId(), "Geography", new[] { areaLevel, regionLevel }, groups);
        Assert.True(session.Editor.Execute(new CreateAttributeCommand(family)).WasDone);

        Dictionary<string, List<string>> members = new Dictionary<string, List<string>>();
        HashSet<string> placed = new HashSet<string>();
        for (double y = 0; y < view.Bounds.Height; y += 4)
        {
            for (double x = 0; x < view.Bounds.Width; x += 4)
            {
                string? province = session.Editor.Map.FindProvinceAt(view.Viewport.ToMap(new Position(x, y)));
                if (province != null && placed.Add(province))
                {
                    string area = "gr-area" + (((int)(y * 9 / view.Bounds.Height) * 12) + (int)(x * 12 / view.Bounds.Width));
                    if (!members.ContainsKey(area))
                    {
                        members[area] = new List<string>();
                    }

                    members[area].Add(province);
                }
            }
        }

        // Provinces the 4-pixel grid missed (too small, or outside the view:
        // the toolbar's height changes the view's size) join the area of
        // their label, so that every province is placed.
        foreach (Province province in session.Editor.Map.Provinces)
        {
            Position? label = PolygonMath.InnerPosition(session.Editor.Map.OutlinesOf(province.Id));
            if (label == null || !placed.Add(province.Id))
            {
                continue;
            }

            Position screen = view.Viewport.ToScreen(label.Value);
            double x = System.Math.Clamp(screen.X, 0, view.Bounds.Width - 1);
            double y = System.Math.Clamp(screen.Y, 0, view.Bounds.Height - 1);
            string area = "gr-area" + (((int)(y * 9 / view.Bounds.Height) * 12) + (int)(x * 12 / view.Bounds.Width));
            if (!members.ContainsKey(area))
            {
                members[area] = new List<string>();
            }

            members[area].Add(province.Id);
        }

        foreach (KeyValuePair<string, List<string>> area in members)
        {
            session.Editor.Execute(new SetAttributeValueCommand(family.Id, area.Value, AttributeValue.FromGroup(area.Key)));
        }

        return family;
    }

    // An empty map with two square provinces, the Select tool on, nothing selected.
    internal static MainWindow OpenWithTwoProvinces()
    {
        MainWindow window = new MainWindow();
        window.Show();
        WaitForDemoMap(window);
        window.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        EditingSession session = window.Session!;
        Position[] west = { new(100, 300), new(500, 300), new(500, 700), new(100, 700), new(100, 300) };
        Position[] east = { new(700, 300), new(1100, 300), new(1100, 700), new(700, 700), new(700, 300) };
        Assert.True(session.Editor.Execute(new DrawLineCommand(west, 1)).WasDone);
        Assert.True(session.Editor.Execute(new DrawLineCommand(east, 1)).WasDone);
        session.UseTool(ToolChoice.Select);
        return window;
    }

    // Shows a grid of 5,000 provinces: a map of the size planned for the app.
    internal static void ShowLargeMap(MainWindow window)
    {
        WaitForDemoMap(window);
        window.StartSession(new MapEditor(GridMap.Build(100, 50)), null);
        Dispatcher.UIThread.RunJobs();
    }

    internal static void WaitForDemoMap(MainWindow window)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (!window.DemoMapShown.IsCompleted && watch.Elapsed.TotalSeconds < 60)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static void Click(EditingSession session, MapView view, Position mapPoint, bool shift)
    {
        session.Selection.Pressed(view.Viewport.ToScreen(mapPoint), shift);
        Dispatcher.UIThread.RunJobs();
    }

    private static void RightClick(EditingSession session, MapView view, Position mapPoint, bool shift)
    {
        session.Selection.RightClicked(view.Viewport.ToScreen(mapPoint), shift ? KeyModifiers.Shift : KeyModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    internal static Color PixelAt(Avalonia.Controls.Window window, MapView view, Position mapPoint)
    {
        Avalonia.Media.Imaging.WriteableBitmap frame = window.CaptureRenderedFrame()!;
        Position screen = view.Viewport.ToScreen(mapPoint);
        Avalonia.Point inWindow = view.TranslatePoint(new Avalonia.Point(screen.X, screen.Y), window)!.Value;
        return MapImages.PixelAt(frame, (int)inWindow.X, (int)inWindow.Y);
    }
}
