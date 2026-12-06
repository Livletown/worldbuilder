// FreezeRoutesCommandTests.cs
//
// WHAT: "Freeze routes" (the project owner's request after 0.18.0): a
// styled border's route becomes exactly its present line, the line itself
// does not move, the style stays, and Ctrl+Z gives the old route back.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class FreezeRoutesCommandTests
{
    private static MapEditor StyledIsland(out string borderId)
    {
        MapEditor editor = new MapEditor();
        BorderStyleChoice choice = new BorderStyleChoice(StyleRegistry.FindNewest("smooth-coast")!, 0.5, 11);
        List<Position> ring = new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
        Assert.True(editor.Execute(new DrawLineCommand(ring, 2, choice)).WasDone);
        borderId = editor.Map.Borders.Single().Id;
        return editor;
    }

    [Fact]
    public void Freezing_makes_the_route_the_line_and_undo_gives_the_old_route_back()
    {
        MapEditor editor = StyledIsland(out string borderId);
        BorderRecipe before = editor.FindRecipe(borderId)!;
        List<Position> line = editor.Map.FullLine(editor.Map.GetBorder(borderId));
        Assert.NotEqual(line.Count, before.Guide.Count);

        FreezeRoutesCommand command = new FreezeRoutesCommand(new[] { borderId }, editor.FindRecipe);
        CommandResult result = editor.Execute(command);
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(1, command.FrozenCount);
        BorderRecipe after = editor.FindRecipe(borderId)!;
        Assert.Equal(line, after.Guide);
        Assert.Equal(before.StyleName, after.StyleName);
        Assert.Equal(before.Seed, after.Seed);
        Assert.Equal(line, editor.Map.FullLine(editor.Map.GetBorder(borderId)));  // the line did not move

        // Freezing again changes nothing: refused, no new step.
        int steps = editor.History.UndoCount;
        Assert.False(editor.Execute(new FreezeRoutesCommand(new[] { borderId }, editor.FindRecipe)).WasDone);
        Assert.Equal(steps, editor.History.UndoCount);

        editor.Undo();
        Assert.Equal(before.Guide, editor.FindRecipe(borderId)!.Guide);
        editor.Redo();
        Assert.Equal(line, editor.FindRecipe(borderId)!.Guide);
    }

    [Fact]
    public void A_border_drawn_exactly_has_no_route_to_freeze()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new[] { new Position(0, 0), new Position(100, 0), new Position(100, 100), new Position(0, 0) }, 1));
        string borderId = editor.Map.Borders.Single().Id;
        Assert.False(editor.Execute(new FreezeRoutesCommand(new[] { borderId }, editor.FindRecipe)).WasDone);
    }
}
