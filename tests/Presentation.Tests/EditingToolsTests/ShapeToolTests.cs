// ShapeToolTests.cs
//
// WHAT: tests of the Edit shape tool (step 10e, subset 3.2): clicking a
// province shows its nodes, dragging a junction or a segment moves the
// shared border for both neighbours, double-click adds a node, Delete
// removes selected nodes but never a junction, a box selects nodes, route
// mode edits a styled border's route, and the window's button and Delete
// key reach the tool.
//
// WHY: every gesture is one undo step on a map that must stay clean.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;
using Window = Worldbuilder.Presentation.Tests.EditingToolsTests.RiverAndCityToolTests;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class ShapeToolTests
{
    private static readonly Position Left = new Position(150, 200);
    private static readonly Position Right = new Position(250, 200);

    [AvaloniaFact]
    public void Clicking_a_province_shows_its_nodes()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        Click(tool, Left);

        Assert.Equal(new[] { editor.Map.FindProvinceAt(Left)! }, tool.EditedProvinces);
        Assert.NotNull(tool.Nodes);
        Assert.Contains(tool.Nodes!.AllNodes(), entry => entry.Value == new Position(100, 100));
        Assert.All(tool.Nodes.Lines, line => Assert.Equal(ShapeLineKind.Exact, line.Kind));
    }

    [AvaloniaFact]
    public void Dragging_a_shared_junction_moves_both_provinces_in_one_undo_step()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        string left = editor.Map.FindProvinceAt(Left)!;
        Click(tool, Left);
        int steps = editor.History.UndoCount;

        Drag(tool, new Position(200, 100), new Position(240, 100));

        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal("Edit shape", editor.History.NextUndoName);
        Assert.Equal(left, editor.Map.FindProvinceAt(new Position(215, 110)));
        Assert.Equal(2, editor.Map.ProvinceCount);
        editor.Undo();
        Assert.NotEqual(left, editor.Map.FindProvinceAt(new Position(215, 110)));
    }

    [AvaloniaFact]
    public void Dragging_a_segment_moves_its_two_nodes()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        string left = editor.Map.FindProvinceAt(Left)!;
        Click(tool, Left);

        // The shared border, from (200, 100) to (200, 300), dragged 30 to the right.
        Drag(tool, new Position(200, 200), new Position(230, 200));

        Assert.Equal(left, editor.Map.FindProvinceAt(new Position(220, 200)));
        Assert.Equal(2, tool.SelectedNodes.Count);
        Assert.All(tool.SelectedNodes, node => Assert.True(node.IsJunction));
    }

    [AvaloniaFact]
    public void Double_click_adds_a_node_and_Delete_takes_it_away_but_never_a_junction()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        Click(tool, Left);
        int before = tool.Nodes!.NodeCount;

        Click(tool, new Position(100, 200));
        Click(tool, new Position(100, 200));  // the second press of a double-click adds a node
        Assert.Equal(before + 1, tool.Nodes!.NodeCount);
        Assert.Single(tool.SelectedNodes);

        // The new node can be dragged out like any other.
        Drag(tool, new Position(100, 200), new Position(60, 200));
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(80, 200)));

        Assert.True(tool.DeleteSelectedNodes()!.WasDone);
        Assert.Equal(before, tool.Nodes!.NodeCount);
        Assert.Null(editor.Map.FindProvinceAt(new Position(80, 200)));

        // A junction alone: nothing is deleted, and the user is told why.
        List<string> messages = new List<string>();
        tool.StatusMessage += (sender, message) => messages.Add(message);
        tool.Pressed(new Position(100, 100), false);
        tool.Released(new Position(100, 100));
        Assert.Null(tool.DeleteSelectedNodes());
        Assert.Contains("cannot be deleted", messages.Last());
    }

    [AvaloniaFact]
    public void Undoing_an_added_node_unselects_it_and_at_most_50_provinces_are_edited()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        Click(tool, Left);
        Click(tool, new Position(100, 200));
        Click(tool, new Position(100, 200));
        Assert.Single(tool.SelectedNodes);
        editor.Undo();
        Assert.Empty(tool.SelectedNodes);

        tool.Edit(Enumerable.Repeat(editor.Map.FindProvinceAt(Left)!, ShapeTool.MostProvinces + 5));
        Assert.Equal(ShapeTool.MostProvinces, tool.EditedProvinces.Count);
    }

    [AvaloniaFact]
    public void A_box_selects_the_nodes_inside_it()
    {
        (MapEditor editor, ShapeTool tool) = TwoProvinces();
        Click(tool, Left);
        Drag(tool, new Position(90, 90), new Position(210, 110));

        Assert.Equal(2, tool.SelectedNodes.Count);  // (100, 100) and (200, 100)
        Assert.Equal(2, editor.Map.ProvinceCount);
    }

    [AvaloniaFact]
    public void Route_mode_edits_a_styled_border_s_route_and_the_style_makes_it_again()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        BorderStyleChoice choice = new BorderStyleChoice(StyleRegistry.FindNewest("smooth-coast")!, 0.5, 5);
        editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(500, 100), new Position(500, 400), new Position(100, 400), new Position(100, 100),
        }, 1, choice));
        string borderId = editor.Map.Borders.Single().Id;
        ShapeTool tool = new ShapeTool(view, editor);
        view.Tool = tool;
        tool.Edit(editor.Map.Provinces.Select(p => p.Id));

        ShapeLine route = tool.Nodes!.Lines.Single();
        Assert.Equal(ShapeLineKind.Route, route.Kind);
        Assert.Equal(5, route.Positions.Count);

        Drag(tool, new Position(500, 400), new Position(600, 450));
        BorderRecipe recipe = editor.FindRecipe(borderId)!;
        Assert.Equal(new Position(600, 450), recipe.Guide[2]);
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(560, 420)));

        tool.EditRoutes = false;
        Assert.Equal(ShapeLineKind.Exact, tool.Nodes!.Lines.Single().Kind);
        Assert.True(tool.Nodes.NodeCount > 20, "the exact styled line has many nodes");
    }

    [AvaloniaFact]
    public void The_window_button_starts_the_tool_and_Delete_reaches_it()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            EditingSession session = window.Session!;
            RadioButton button = window.FindControl<RadioButton>("ShapeToolButton")!;
            button.IsChecked = true;
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(ToolChoice.Shape, session.CurrentTool);

            Window.Click(window, new Position(800, 500));
            Assert.NotNull(session.ShapeEditor.Nodes);
            int steps = session.Editor.History.UndoCount;

            // The island's junction is where its stroke began.
            Window.Stroke(window, new Position(400, 300), new Position(360, 260));
            Assert.Equal(steps + 1, session.Editor.History.UndoCount);
            Assert.Equal("Edit shape", session.Editor.History.NextUndoName);
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "edit-shape-step-10e.png");

            // Delete with only a junction selected changes nothing.
            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(steps + 1, session.Editor.History.UndoCount);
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

    private static void Drag(ShapeTool tool, Position from, Position to)
    {
        tool.Pressed(from, false);
        for (int step = 1; step <= 10; step++)
        {
            double t = step / 10.0;
            tool.Moved(new Position(from.X + ((to.X - from.X) * t), from.Y + ((to.Y - from.Y) * t)), true);
        }

        tool.Released(to);
    }

    // A square from (100, 100) to (300, 300) split down the middle (as in SelectToolTests).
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
