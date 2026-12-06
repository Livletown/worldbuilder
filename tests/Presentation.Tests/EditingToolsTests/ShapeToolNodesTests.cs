// ShapeToolNodesTests.cs
//
// WHAT: adding and deleting nodes in the Edit shape tool as in Inkscape
// (0.18.0): "Add nodes" (Insert) halves each selected segment, the
// buttons of the tool bar and the Insert key reach the tool, and "Give the
// Draw tool's style" (moved from the Edit menu to the tool bar) acts on the
// borders of the selected nodes, or on every border shown.

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;
using Window = Worldbuilder.Presentation.Tests.EditingToolsTests.RiverAndCityToolTests;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class ShapeToolNodesTests
{
    private static readonly Position Left = new Position(150, 200);

    [AvaloniaFact]
    public void Add_nodes_halves_the_selected_segment_in_one_undo_step()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        Click(tool, Left);
        int before = tool.Nodes!.NodeCount;
        int steps = editor.History.UndoCount;

        // Clicking the left side (a segment) selects its two ends.
        Click(tool, new Position(100, 250));
        Assert.Equal(2, tool.SelectedNodes.Count);
        Assert.True(tool.InsertNodesInSelectedSegments()!.WasDone);

        Assert.Equal(before + 1, tool.Nodes!.NodeCount);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Contains(tool.Nodes.AllNodes(), entry => entry.Value == new Position(100, 200));
        ShapeNode added = Assert.Single(tool.SelectedNodes);
        Assert.False(added.IsJunction);

        editor.Undo();
        Assert.Equal(before, tool.Nodes!.NodeCount);
    }

    [AvaloniaFact]
    public void Add_nodes_without_two_neighbouring_nodes_changes_nothing()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        string? message = null;
        tool.StatusMessage += (sender, text) => message = text;
        Click(tool, Left);
        int steps = editor.History.UndoCount;

        Assert.Null(tool.InsertNodesInSelectedSegments());
        Assert.Equal(steps, editor.History.UndoCount);
        Assert.Contains("two neighbouring nodes", message);
    }

    [AvaloniaFact]
    public void Restyle_acts_on_the_borders_of_the_selected_nodes_or_on_all_shown()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        Click(tool, Left);
        int all = tool.BordersToRestyle().Count;
        Assert.True(all >= 2, "the left province has its own outline and the shared border");

        // The shared border (x = 200): clicking it selects its two junctions;
        // every border ending there is chosen, so here all borders shown.
        Click(tool, new Position(200, 250));
        Assert.Equal(all, tool.BordersToRestyle().Count);

        // An inner node of the left side only: that one border.
        Click(tool, new Position(100, 250));
        tool.InsertNodesInSelectedSegments();
        Assert.Single(tool.BordersToRestyle());
    }

    [AvaloniaFact]
    public void The_tool_bar_buttons_and_the_Insert_key_reach_the_tool_and_the_menu_item_is_gone()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            Assert.Null(window.FindControl<MenuItem>("RestyleMenuItem"));
            RadioButton shapeButton = window.FindControl<RadioButton>("ShapeToolButton")!;
            shapeButton.IsChecked = true;
            shapeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Window.Click(window, new Position(800, 500));
            Assert.NotNull(session.ShapeEditor.Nodes);
            Assert.True(window.FindControl<WrapPanel>("ShapeControls")!.IsVisible);

            // "Give the Draw tool's style": every border shown gets the style, one undo step.
            int steps = session.Editor.History.UndoCount;
            Button restyle = window.FindControl<Button>("RestyleButton")!;
            restyle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            if (session.Pen.Style != null)
            {
                Assert.Equal(steps + 1, session.Editor.History.UndoCount);
            }

            // Insert with nothing selected: nothing happens, and no crash.
            steps = session.Editor.History.UndoCount;
            window.KeyPressQwerty(PhysicalKey.Insert, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(steps, session.Editor.History.UndoCount);

            // "Add nodes" with a segment's two ends selected adds a node.
            ShapeLine line = session.ShapeEditor.Nodes!.Lines.First(candidate => candidate.Positions.Count >= 3);
            Position a = window.FindControl<MapView>("MapArea")!.Viewport.ToScreen(line.Positions[1]);
            Position b = window.FindControl<MapView>("MapArea")!.Viewport.ToScreen(line.Positions[2]);
            session.ShapeEditor.SelectInRectangle(new Position(a.X - 1, a.Y - 1), new Position(a.X + 1, a.Y + 1), extendOnly: false);
            session.ShapeEditor.SelectInRectangle(new Position(b.X - 1, b.Y - 1), new Position(b.X + 1, b.Y + 1), extendOnly: true);
            int nodes = session.ShapeEditor.Nodes.NodeCount;
            window.FindControl<Button>("AddNodesButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(session.ShapeEditor.Nodes!.NodeCount > nodes);

            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "edit-shape-buttons-0.18.0.png");

            // "Delete nodes" takes the new node away again.
            window.FindControl<Button>("DeleteNodesButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(nodes, session.ShapeEditor.Nodes!.NodeCount);
        }
        finally
        {
            window.Close();
        }
    }

    private static void Click(ShapeTool tool, Position where)
    {
        tool.Pressed(where, false);
        tool.Released(where);
    }

    // A square from (100, 100) to (300, 300) split down the middle (as in ShapeToolTests).
    private static (MapEditor Editor, ShapeTool Tool) TwoProvinces()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300), new Position(100, 300), new Position(100, 100),
        }, 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(200, 100), new Position(200, 300) }, 1));
        ShapeTool tool = new ShapeTool(view, editor);
        view.Tool = tool;
        return (editor, tool);
    }
}
