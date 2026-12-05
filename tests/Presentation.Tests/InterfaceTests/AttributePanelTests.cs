// AttributePanelTests.cs
//
// WHAT: the attribute panel and map modes in the real main window (step 7):
// creating an attribute shows its map mode at once; setting a value for
// the selected province colours it on screen; Ctrl+Z takes it back;
// renaming works; deleting the shown attribute goes back to plain provinces.
//
// WHY: Alban's rule (5 December 2026): "the user creates an attribute and
// the map view renders it automatically". This checks the whole chain:
// panel -> command -> editor -> map mode -> pixels.

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;
using FantasyMap.Presentation.Interface;
using FantasyMap.Presentation.Rendering;
using FantasyMap.Presentation.Tests.RenderingTests;
using Xunit;

namespace FantasyMap.Presentation.Tests.InterfaceTests;

public sealed class AttributePanelTests
{
    private static readonly Position Centre = new Position(800, 500);

    [AvaloniaFact]
    public void A_new_attribute_is_shown_at_once_and_values_colour_the_map()
    {
        MainWindow window = OpenWithOneSelectedProvince();
        try
        {
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDraft draft = new AttributeDraft { Name = "Culture" };
            ChoiceDraft breton = draft.AddChoice();
            breton.Name = "Breton";
            breton.ColourText = "#c81e1e";

            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(draft.Id, window.ShownAttributeId);
            Assert.IsType<AttributeColouring>(view.Painter.Colouring);
            Assert.Equal(1, window.FindControl<ComboBox>("MapModeBox")!.SelectedIndex);
            Assert.Single(panel.ListedAttributes);

            // No value yet: the neutral grey.
            Assert.True(MapImages.Near(AttributeColouring.NoValueColour, PixelAtCentre(window, view)));

            Assert.True(panel.SetValueForSelection(draft.Id, AttributeValue.FromChoice(breton.Id))!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(Color.FromRgb(0xC8, 0x1E, 0x1E), PixelAtCentre(window, view)));

            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.Session!.Editor.Attributes.ValueOf(draft.Id, window.Session.Selection.Selected[0]));
            Assert.True(MapImages.Near(AttributeColouring.NoValueColour, PixelAtCentre(window, view)));

            Assert.True(panel.RenameSelected("Westmarch")!.WasDone);
            Assert.Equal("Westmarch", window.Session.Editor.Map.GetProvince(window.Session.Selection.Selected[0]).Name);

            Assert.True(panel.DeleteAttribute(draft.Id)!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.ShownAttributeId);
            Assert.IsType<DistinctColouring>(view.Painter.Colouring);
            Assert.Empty(panel.ListedAttributes);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Opening_another_map_resets_the_map_mode_and_the_panel()
    {
        MainWindow window = OpenWithOneSelectedProvince();
        try
        {
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            AttributeDraft draft = new AttributeDraft { Name = "Coastal", Kind = AttributeKind.YesNo };
            panel.CreateAttribute(draft);
            Assert.NotNull(window.ShownAttributeId);

            window.StartEmptyMap();
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.ShownAttributeId);
            Assert.Empty(panel.ListedAttributes);
            Assert.Null(panel.SetValueForSelection(draft.Id, AttributeValue.FromYesNo(true)));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Picture_of_the_demo_map_coloured_by_a_number_attribute()
    {
        // Not a check of colours (the test above does that): a picture for
        // people, saved to artifacts/visual-tests/attribute-map-mode.png.
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (!window.DemoMapShown.IsCompleted && watch.Elapsed.TotalSeconds < 60)
            {
                Dispatcher.UIThread.RunJobs();
            }

            EditingSession session = window.Session!;
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            AttributeDraft draft = new AttributeDraft { Name = "Population", Kind = AttributeKind.Number, LowText = "0", HighText = "1000" };
            panel.CreateAttribute(draft);
            panel.CreateAttribute(new AttributeDraft { Name = "Coastal", Kind = AttributeKind.YesNo });
            window.ShowMapMode(draft.Id);
            int i = 0;
            foreach (Province province in session.Editor.Map.Provinces)
            {
                // A smooth pattern: more people towards the middle of each band of 37 provinces.
                double people = 1000 - System.Math.Abs((i % 37) - 18) * 55;
                session.Editor.Execute(new SetAttributeValueCommand(draft.Id, new[] { province.Id }, AttributeValue.FromNumber(people)));
                i++;
            }

            MapView view = window.FindControl<MapView>("MapArea")!;
            session.UseTool(ToolChoice.Select);
            session.Selection.Pressed(new Position(view.Bounds.Width / 2, view.Bounds.Height / 2), false);
            Dispatcher.UIThread.RunJobs();
            Avalonia.Media.Imaging.WriteableBitmap frame = window.CaptureRenderedFrame()!;
            MapImages.Save(frame, "attribute-map-mode.png");
        }
        finally
        {
            window.Close();
        }
    }

    // An empty map with one square province, selected with the Select tool.
    private static MainWindow OpenWithOneSelectedProvince()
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
        EditingSession session = window.Session!;
        Position[] square = { new(400, 300), new(1200, 300), new(1200, 700), new(400, 700), new(400, 300) };
        Assert.True(session.Editor.Execute(new DrawLineCommand(square, 1)).WasDone);
        session.UseTool(ToolChoice.Select);
        MapView view = window.FindControl<MapView>("MapArea")!;
        session.Selection.Pressed(view.Viewport.ToScreen(Centre), false);
        Dispatcher.UIThread.RunJobs();
        Assert.Single(session.Selection.Selected);
        return window;
    }

    private static Color PixelAtCentre(Window window, MapView view)
    {
        Avalonia.Media.Imaging.WriteableBitmap frame = window.CaptureRenderedFrame()!;
        Position screen = view.Viewport.ToScreen(Centre);
        Point inWindow = view.TranslatePoint(new Point(screen.X, screen.Y), window)!.Value;
        return MapImages.PixelAt(frame, (int)inWindow.X, (int)inWindow.Y);
    }
}
