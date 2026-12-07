// RiverEditingToolTests.cs
//
// WHAT: the River tool's editing in the real main window (December 2026):
// a river drawn a little beside a province border sticks exactly to it
// ("Stick to borders", on by default) and not when the box is off; the
// selected river's square handle moves it (one undo step); the panel's
// "Edit shape" button opens the Edit shape tool on that river.
//
// WHY: the project owner asked to "edit rivers, select them, rework the
// magnet (rivers don't really stick to provinces nodes), move rivers".

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;
using Avalonia.Headless.XUnit;
using static Worldbuilder.Presentation.Tests.EditingToolsTests.RiverAndCityToolTests;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class RiverEditingToolTests
{
    [AvaloniaFact]
    public void A_river_drawn_beside_a_border_sticks_to_it_unless_the_box_is_off()
    {
        MainWindow window = OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            window.PickTool(ToolChoice.River);

            // The island's top border is at y = 300: drawn at y = 305, with
            // the end turning down into the land.
            Stroke(window, new Position(500, 305), new Position(700, 305), new Position(700, 500));
            River river = Assert.Single(session.Editor.Features.Rivers);
            Assert.Equal(300, river.Line[0].Y, 6);
            Assert.Contains(new Position(700, 300), river.Line);

            // With the box off, the stroke is kept as drawn (beside the border).
            window.FindControl<CheckBox>("RiverStickCheck")!.IsChecked = false;
            window.FindControl<CheckBox>("RiverStickCheck")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.False(session.Rivers.StickToBorders);
            Stroke(window, new Position(500, 695), new Position(700, 695), new Position(700, 600));
            River loose = session.Editor.Features.Rivers[1];
            Assert.Equal(695, loose.Line[0].Y, 0);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_handle_moves_the_selected_river_and_edit_shape_opens_its_nodes()
    {
        MainWindow window = OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            window.PickTool(ToolChoice.River);
            Stroke(window, new Position(600, 400), new Position(800, 450), new Position(1000, 400));
            River river = Assert.Single(session.Editor.Features.Rivers);
            Assert.Equal(river.Id, session.Features.SelectedId);

            // Dragging the square handle (halfway along) moves the river by the drag.
            Position handle = session.Rivers.HandlePosition!.Value;
            Stroke(window, handle, new Position(handle.X + 50, handle.Y + 100));
            River moved = Assert.Single(session.Editor.Features.Rivers);
            Assert.Equal(river.Id, moved.Id);
            Assert.True(SegmentMath.Distance(moved.Line[0], new Position(river.Line[0].X + 50, river.Line[0].Y + 100)) < 2,
                moved.Line[0].ToString());

            // One undo step puts it back.
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(river.Line[0], session.Editor.Features.Rivers[0].Line[0]);

            // The panel's Edit shape button: the Edit shape tool, on this river.
            FeaturePanel panel = window.FindControl<FeaturePanel>("FeatureSidePanel")!;
            Button? editShape = null;
            foreach (Control child in ((StackPanel)panel.Content!).Children)
            {
                if (child is Button button && (button.Content as string)?.StartsWith("Edit shape") == true)
                {
                    editShape = button;
                }
            }

            Assert.NotNull(editShape);
            editShape!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ToolChoice.Shape, session.CurrentTool);
            Assert.Equal(new[] { river.Id }, session.ShapeEditor.EditedRivers);
        }
        finally
        {
            window.Close();
        }
    }
}
