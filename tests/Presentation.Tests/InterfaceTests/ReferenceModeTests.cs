// ReferenceModeTests.cs
//
// WHAT: the "Also show" controls of the main window (0.45.0,
// MainWindowReferenceMode.cs): the list holds "(nothing)" then every map
// mode; picking one gives the painter a second map mode; the check box and
// the slider set how it is shown; a deleted attribute and a new map fall
// back to "(nothing)". Also writes artifacts/visual-tests/also-show-window.png.
// WHY: the project owner's request of 8 December 2026: paint some
// attributes while looking at others that are already fixed.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class ReferenceModeTests
{
    [AvaloniaFact]
    public void Also_show_gives_the_painter_a_second_map_mode()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            GroupPanelTests.WaitForDemoMap(window);
            window.StartEmptyMap();
            Dispatcher.UIThread.RunJobs();
            EditingSession session = window.Session!;
            Position[] square = { new(100, 300), new(500, 300), new(500, 700), new(100, 700), new(100, 300) };
            Assert.True(session.Editor.Execute(new DrawLineCommand(square, 1)).WasDone);
            MapView view = window.FindControl<MapView>("MapArea")!;
            ComboBox list = window.FindControl<ComboBox>("ReferenceModeBox")!;
            CheckBox borders = window.FindControl<CheckBox>("ReferenceBordersCheck")!;
            Slider blend = window.FindControl<Slider>("ReferenceBlendSlider")!;

            // Nothing chosen at first.
            Assert.Equal(new[] { MainWindow.NoReferenceLabel, "Provinces" }, (IList<string>)list.ItemsSource!);
            Assert.Equal(0, list.SelectedIndex);
            Assert.Null(view.Painter.Reference);

            // A new attribute appears in the list; picking it gives the painter its colouring.
            AttributeDefinition terrain = AttributeDefinition.MakeCategory(StableIds.NewAttributeId(), "Terrain",
                new[] { new CategoryChoice("ch-hills", "Hills", new MapColour(200, 0, 0)) });
            Assert.True(session.Editor.Execute(new CreateAttributeCommand(terrain)).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { MainWindow.NoReferenceLabel, "Provinces", "Terrain" }, (IList<string>)list.ItemsSource!);
            list.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.HasReferenceMode);
            Assert.Equal(terrain.Id, window.ReferenceAttributeId);
            AttributeColouring reference = Assert.IsType<AttributeColouring>(view.Painter.Reference);
            Assert.Equal(terrain.Id, reference.AttributeId);
            Assert.True(view.Painter.ReferenceBorders);
            Assert.Equal(0, view.Painter.ReferenceOpacity);

            // The shown map mode is not changed by it.
            Assert.Null(window.ShownAttributeId);
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "also-show-window.png");  // to look at the status bar

            // The check box and the slider.
            borders.IsChecked = false;
            blend.Value = 40;
            Dispatcher.UIThread.RunJobs();
            Assert.False(view.Painter.ReferenceBorders);
            Assert.Equal(0.4, view.Painter.ReferenceOpacity, 6);
            Assert.Same(reference, view.Painter.Reference);  // not made again, so its names are not placed again

            // Another edit keeps the choice.
            window.ShowMapMode(terrain.Id);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, list.SelectedIndex);
            Assert.NotNull(view.Painter.Reference);

            // Undoing the attribute's creation: back to "(nothing)".
            session.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.HasReferenceMode);
            Assert.Equal(0, list.SelectedIndex);
            Assert.Null(view.Painter.Reference);

            // Plain provinces as the second mode, then a new map: nothing again.
            list.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.IsType<DistinctColouring>(view.Painter.Reference);
            window.StartEmptyMap();
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.HasReferenceMode);
            Assert.Null(window.FindControl<MapView>("MapArea")!.Painter.Reference);
        }
        finally
        {
            window.Close();
        }
    }
}
