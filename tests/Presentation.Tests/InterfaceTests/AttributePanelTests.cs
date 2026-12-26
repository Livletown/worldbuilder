// AttributePanelTests.cs
//
// WHAT: the attribute panel and map modes in the real main window (step 7):
// creating an attribute shows its map mode at once; setting a value for
// the selected province colours it on screen; Ctrl+Z takes it back;
// renaming works; deleting the shown attribute goes back to plain provinces.
//
// WHY: the project owner's rule (5 December 2026): "the user creates an attribute and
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
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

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
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, PixelAtCentre(window, view)));

            Assert.True(panel.SetValueForSelection(draft.Id, AttributeValue.FromChoice(breton.Id))!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(Color.FromRgb(0xC8, 0x1E, 0x1E), PixelAtCentre(window, view)));

            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.Session!.Editor.Attributes.ValueOf(draft.Id, window.Session.Selection.Selected[0]));
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, PixelAtCentre(window, view)));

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
    public void Typed_values_are_applied_on_enter_checked_and_undone_with_ctrl_z()
    {
        MainWindow window = OpenWithOneSelectedProvince();
        try
        {
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            AttributeDraft draft = new AttributeDraft { Name = "Population", Kind = AttributeKind.Number };
            panel.CreateAttribute(draft);
            string province = window.Session!.Selection.Selected[0];

            TypeIntoValueBox(window, panel, "1 500,5");
            Assert.Equal(1500.5, window.Session.Editor.Attributes.ValueOf(draft.Id, province)!.Number);
            Assert.Equal("1500.5", ValueBox(panel).Text); // shown as stored

            // A refused text puts the old value back in the box.
            TypeIntoValueBox(window, panel, "lots");
            Assert.Equal(1500.5, window.Session.Editor.Attributes.ValueOf(draft.Id, province)!.Number);
            Assert.Equal("1500.5", ValueBox(panel).Text);

            // Ctrl+Z in a box with no new typing undoes the map's last change.
            ValueBox(panel).Focus();
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(window.Session.Editor.Attributes.ValueOf(draft.Id, province));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Typing_left_unapplied_never_goes_to_another_selection()
    {
        MainWindow window = OpenWithOneSelectedProvince();
        try
        {
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            AttributeDraft draft = new AttributeDraft { Name = "Notes", Kind = AttributeKind.Text };
            panel.CreateAttribute(draft);
            EditingSession session = window.Session!;
            Position[] second = { new(1300, 300), new(1500, 300), new(1500, 700), new(1300, 700), new(1300, 300) };
            Assert.True(session.Editor.Execute(new DrawLineCommand(second, 1)).WasDone);
            Dispatcher.UIThread.RunJobs();
            int steps = session.Editor.History.UndoCount;

            TextBox box = ValueBox(panel);
            box.Focus();
            window.KeyTextInput("half-typed");
            Dispatcher.UIThread.RunJobs();

            // The selection changes to the other province while the box
            // still has the focus (as a keyboard shortcut could do).
            MapView view = window.FindControl<MapView>("MapArea")!;
            session.Selection.Pressed(view.Viewport.ToScreen(new Position(1400, 500)), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(session.Selection.Selected);
            Assert.Equal(steps, session.Editor.History.UndoCount);
            Assert.Empty(session.Editor.Attributes.ValuesOf(draft.Id));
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
    internal static MainWindow OpenWithOneSelectedProvince()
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

    // The panel's only value box (a number or text attribute), not the name box.
    private static TextBox ValueBox(AttributePanel panel)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(panel))
        {
            if (item is TextBox box && box.PlaceholderText != "Name" && box.PlaceholderText?.StartsWith("Search") != true)
            {
                return box;
            }
        }

        throw new Xunit.Sdk.XunitException("No value box in the panel.");
    }

    private static void TypeIntoValueBox(Window window, AttributePanel panel, string text)
    {
        TextBox box = ValueBox(panel);
        box.Focus();
        box.SelectAll();
        window.KeyTextInput(text);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    internal static Color PixelAtCentre(Window window, MapView view)
    {
        Avalonia.Media.Imaging.WriteableBitmap frame = window.CaptureRenderedFrame()!;
        Position screen = view.Viewport.ToScreen(Centre);
        Point inWindow = view.TranslatePoint(new Point(screen.X, screen.Y), window)!.Value;
        return MapImages.PixelAt(frame, (int)inWindow.X, (int)inWindow.Y);
    }
}
