// ShortcutTests.cs
//
// WHAT: tests of step 10c's keyboard shortcuts in the real main window:
// Ctrl+A selects every province, Ctrl+Shift+A none; one letter picks a
// tool (S, B, T, N); Delete deletes the selected provinces with Select /
// move; letters typed into a text box never pick a tool. A last test takes
// the picture of the Scale and rotate tool on the demo map for the step
// report.
//
// WHY: the project owner asked for the usual shortcuts; a shortcut that
// fires while a name is being typed would be a nasty surprise.

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class ShortcutTests
{
    [AvaloniaFact]
    public void Ctrl_A_letters_and_Delete_do_what_the_help_line_says()
    {
        MainWindow window = OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            window.FindControl<MapView>("MapArea")!.Focus();
            window.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ToolChoice.Select, session.CurrentTool);
            Assert.True(window.FindControl<RadioButton>("SelectToolButton")!.IsChecked);

            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
            Assert.Equal(2, session.Selection.Selected.Count);
            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control | RawInputModifiers.Shift);
            Assert.Empty(session.Selection.Selected);

            window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.None);
            Assert.Equal(ToolChoice.Paint, session.CurrentTool);
            window.KeyPressQwerty(PhysicalKey.N, RawInputModifiers.None);
            Assert.Equal(ToolChoice.DrawStraight, session.CurrentTool);
            Assert.True(session.Pen.StraightSegments);
            window.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            Assert.Equal(ToolChoice.Transform, session.CurrentTool);

            // Delete with Scale and rotate (or Select / move) deletes the selection, one undo step.
            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
            Assert.Equal(0, session.Editor.Map.ProvinceCount);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(2, session.Editor.Map.ProvinceCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Letters_typed_in_a_box_never_pick_a_tool()
    {
        MainWindow window = OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            // The box is in the Paint tool's controls, shown only with that tool (step 13).
            window.PickTool(ToolChoice.Paint);
            TextBox box = window.FindControl<TextBox>("PaintTextBox")!;
            box.IsVisible = true;
            box.Focus();
            window.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ToolChoice.Paint, session.CurrentTool);
            Assert.Empty(session.Selection.Selected);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Picture_of_the_scale_and_rotate_tool_on_the_demo_map()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            GroupPanelTests.WaitForDemoMap(window);
            EditingSession session = window.Session!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            double w = view.Bounds.Width;
            double h = view.Bounds.Height;
            session.UseTool(ToolChoice.Select);
            session.Selection.Pressed(new Position(w * 0.40, h * 0.40), false);
            session.Selection.Moved(new Position(w * 0.50, h * 0.50), true);
            session.Selection.Moved(new Position(w * 0.55, h * 0.58), true);
            session.Selection.Released(new Position(w * 0.55, h * 0.58));
            Assert.True(session.Selection.Selected.Count > 3);
            window.FindControl<RadioButton>("TransformToolButton")!.IsChecked = true;
            session.UseTool(ToolChoice.Transform);
            Dispatcher.UIThread.RunJobs();
            MapImages.Save(window.CaptureRenderedFrame()!, "editing-tools-step-10c.png");
        }
        finally
        {
            window.Close();
        }
    }

    private static MainWindow OpenWithTwoProvinces()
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
        window.FindControl<RadioButton>("SelectToolButton")!.IsChecked = true;
        session.UseTool(ToolChoice.Select);
        return window;
    }
}
