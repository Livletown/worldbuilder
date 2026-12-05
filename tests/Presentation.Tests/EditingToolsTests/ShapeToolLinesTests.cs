// ShapeToolLinesTests.cs
//
// WHAT: tests of editing lone lines and rivers with the Edit shape tool
// (after 0.15.0, the project owner's request "editing rivers and lone
// edges"): a click picks the line, its nodes move as one undo step, a
// river's ends move too, and a river always keeps 2 nodes.
//
// WHY: before, the tool could only edit provinces' borders.

using System.Collections.Generic;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class ShapeToolLinesTests
{
    [AvaloniaFact]
    public void A_lone_line_is_picked_by_a_click_and_its_node_moves_in_one_undo_step()
    {
        (MapEditor editor, ShapeTool tool, string riverId) = Scene();
        string lone = editor.Map.FindLoneBorderIds()[0];
        string before = editor.Map.FullLine(editor.Map.GetBorder(lone))[1].ToString();

        Click(tool, new Position(425, 160));
        Assert.Equal(new[] { lone }, tool.EditedLoneLines);
        Assert.Empty(tool.EditedProvinces);
        int steps = editor.History.UndoCount;

        Drag(tool, new Position(450, 170), new Position(450, 200));

        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Contains(new Position(450, 200), editor.Map.FullLine(editor.Map.GetBorder(lone)));
        editor.Undo();
        Assert.Equal(before, editor.Map.FullLine(editor.Map.GetBorder(lone))[1].ToString());
        Assert.NotNull(riverId);
    }

    [AvaloniaFact]
    public void A_river_end_moves_and_undo_puts_it_back()
    {
        (MapEditor editor, ShapeTool tool, string riverId) = Scene();
        Click(tool, new Position(610, 150));
        Assert.Equal(new[] { riverId }, tool.EditedRivers);

        Drag(tool, new Position(600, 100), new Position(580, 80));

        Assert.Equal(new Position(580, 80), editor.Features.FindRiver(riverId)!.Line[0]);
        Assert.Equal("Edit river", editor.History.NextUndoName);
        editor.Undo();
        Assert.Equal(new Position(600, 100), editor.Features.FindRiver(riverId)!.Line[0]);
    }

    [AvaloniaFact]
    public void A_river_keeps_at_least_two_nodes()
    {
        (MapEditor editor, ShapeTool tool, string riverId) = Scene();
        Click(tool, new Position(610, 150));
        tool.SelectInRectangle(new Position(0, 0), new Position(1000, 1000), false);

        Assert.Null(tool.DeleteSelectedNodes());
        Assert.Equal(3, editor.Features.FindRiver(riverId)!.Line.Count);

        tool.SelectInRectangle(new Position(615, 195), new Position(625, 205), false);
        Assert.True(tool.DeleteSelectedNodes()!.WasDone);
        Assert.Equal(2, editor.Features.FindRiver(riverId)!.Line.Count);
    }

    [AvaloniaFact]
    public void A_river_that_splits_provinces_splits_them_along_its_new_line()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300), new Position(100, 300), new Position(100, 100),
        }, 1));
        River river = new River(StableIds.NewRiverId(), "Split", new[] { new Position(150, 90), new Position(150, 200), new Position(150, 310) },
            null, new RiverEffects(false, true, false, 4));
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        Assert.Equal(2, editor.Map.ProvinceCount);
        ShapeTool tool = new ShapeTool(view, editor);
        tool.Edit(new string[0], new string[0], new[] { river.Id });

        Drag(tool, new Position(150, 200), new Position(250, 200));

        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.NotEqual(editor.Map.FindProvinceAt(new Position(200, 120)), editor.Map.FindProvinceAt(new Position(200, 200)));
        editor.Undo();
        Assert.Equal(editor.Map.FindProvinceAt(new Position(200, 120)), editor.Map.FindProvinceAt(new Position(200, 200)));
    }

    // A square province (100..300), a lone line (400,150)-(450,170)-(500,150)
    // and a river (600,100)-(620,200)-(600,300).
    private static (MapEditor Editor, ShapeTool Tool, string RiverId) Scene()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300), new Position(100, 300), new Position(100, 100),
        }, 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(400, 150), new Position(450, 170), new Position(500, 150) }, 1));
        River river = new River(StableIds.NewRiverId(), "Test river",
            new List<Position> { new Position(600, 100), new Position(620, 200), new Position(600, 300) }, null, RiverEffects.None);
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        Assert.Single(editor.Map.FindLoneBorderIds());
        ShapeTool tool = new ShapeTool(view, editor);
        view.Tool = tool;
        return (editor, tool, river.Id);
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
}
