// GestureUndoTests.cs
//
// WHAT: tests of Ctrl+Z and Ctrl+Y inside an unfinished gesture (the
// project owner's request after 0.15.0, IUndoesOwnSteps.cs):
//   - Draw straight: Ctrl+Z takes back the last node clicked, Ctrl+Y puts
//     it back; the map's history is not touched while nodes remain;
//   - Move image: Ctrl+Z puts the image back where it was, Ctrl+Y again;
//   - Edit shape: Ctrl+Z while a drag goes on drops the drag only; after
//     the drag, Ctrl+Z undoes the "Edit shape" step as usual.
//
// WHY: before, Ctrl+Z always undid the map's last step, even in the middle
// of a line being built node by node, and never undid a move of the image.

using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class GestureUndoTests
{
    [AvaloniaFact]
    public void Ctrl_Z_takes_back_the_last_node_of_Draw_straight_and_Ctrl_Y_puts_it_back()
    {
        MainWindow window = OpenWithOneProvince();
        try
        {
            EditingSession session = window.Session!;
            window.PickTool(ToolChoice.DrawStraight);
            int steps = session.Editor.History.UndoCount;
            PenTool pen = session.Pen;
            pen.Pressed(Screen(window, 1300, 100), false);
            pen.Pressed(Screen(window, 1500, 100), false);
            pen.Pressed(Screen(window, 1500, 300), false);
            Assert.Equal(3, pen.Nodes.Count);

            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(2, pen.Nodes.Count);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Single(pen.Nodes);
            Assert.Equal(steps, session.Editor.History.UndoCount);
            Assert.Equal(1, session.Editor.Map.ProvinceCount);

            window.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Assert.Equal(2, pen.Nodes.Count);
            Assert.Equal(1500, pen.Nodes[1].X, 6);
            Assert.Equal(100, pen.Nodes[1].Y, 6);

            // With no node left, Ctrl+Z undoes the map's last step (the square).
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Empty(pen.Nodes);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(0, session.Editor.Map.ProvinceCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void After_Ctrl_Z_goes_past_the_nodes_Ctrl_Y_redoes_the_map_step_not_the_node()
    {
        MainWindow window = OpenWithOneProvince();
        try
        {
            EditingSession session = window.Session!;
            window.PickTool(ToolChoice.DrawStraight);
            PenTool pen = session.Pen;
            pen.Pressed(Screen(window, 1300, 100), false);
            pen.Pressed(Screen(window, 1500, 100), false);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);  // takes back the second node
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);  // takes back the first node
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);  // undoes the square
            Assert.Equal(0, session.Editor.Map.ProvinceCount);

            window.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Assert.Equal(1, session.Editor.Map.ProvinceCount);
            Assert.Empty(pen.Nodes);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Ctrl_Z_puts_the_background_image_back_and_Ctrl_Y_moves_it_again()
    {
        MainWindow window = OpenWithOneProvince();
        try
        {
            EditingSession session = window.Session!;
            BoundingBox start = new BoundingBox(100, 100, 300, 200);
            session.Editor.SetBackground(new BackgroundImage("old map.png", start));
            window.PickTool(ToolChoice.Background);
            BackgroundTool tool = session.BackgroundMover;
            tool.Pressed(Screen(window, 200, 150), false);
            tool.Moved(Screen(window, 250, 170), true);
            tool.Released(Screen(window, 250, 170));
            BoundingBox moved = session.Editor.Background!.Area;
            Assert.NotEqual(start, moved);

            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(start, session.Editor.Background!.Area);
            Assert.Equal(1, session.Editor.Map.ProvinceCount);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Shift | RawInputModifiers.Control);
            Assert.Equal(moved, session.Editor.Background!.Area);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Ctrl_Z_during_an_Edit_shape_drag_drops_the_drag_only()
    {
        MainWindow window = OpenWithOneProvince();
        try
        {
            EditingSession session = window.Session!;
            string id = session.Editor.Map.Provinces[0].Id;
            session.Selection.SelectOnly(new[] { id });
            window.PickTool(ToolChoice.Shape);
            ShapeTool tool = session.ShapeEditor;
            int steps = session.Editor.History.UndoCount;

            // Press on the corner (100, 300), drag it, Ctrl+Z before releasing.
            tool.Pressed(Screen(window, 100, 300), false);
            tool.Moved(Screen(window, 150, 250), true);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            tool.Released(Screen(window, 150, 250));
            Assert.Equal(steps, session.Editor.History.UndoCount);
            Assert.Equal(1, session.Editor.Map.ProvinceCount);

            // A finished drag is a map step: Ctrl+Z undoes it.
            tool.Pressed(Screen(window, 100, 300), false);
            tool.Moved(Screen(window, 150, 250), true);
            tool.Released(Screen(window, 150, 250));
            Assert.Equal(steps + 1, session.Editor.History.UndoCount);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(steps, session.Editor.History.UndoCount);
        }
        finally
        {
            window.Close();
        }
    }

    private static Position Screen(MainWindow window, double x, double y)
    {
        return window.FindControl<MapView>("MapArea")!.Viewport.ToScreen(new Position(x, y));
    }

    private static MainWindow OpenWithOneProvince()
    {
        MainWindow window = new MainWindow();
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        window.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        EditingSession session = window.Session!;
        Position[] square = { new(100, 300), new(500, 300), new(500, 700), new(100, 700), new(100, 300) };
        Assert.True(session.Editor.Execute(new DrawLineCommand(square, 1)).WasDone);
        return window;
    }
}
