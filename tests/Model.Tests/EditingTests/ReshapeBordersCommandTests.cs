// ReshapeBordersCommandTests.cs
//
// WHAT: tests of step 10e's "Edit shape" command (ReshapeBordersCommand):
// exact nodes, route nodes of a styled border (the style generates the
// border again and the recipe follows), undo and redo, and what the
// screen is told to redraw.
//
// WHY: the project owner chose "both, with a Route/Nodes switch"
// (5 December 2026); both kinds of editing must be undoable (CLAUDE.md rule 6).

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class ReshapeBordersCommandTests
{
    private const double Touch = 0.01;

    private static readonly Dictionary<string, Position> NoMoves = new Dictionary<string, Position>();
    private static readonly Dictionary<string, List<Position>> NoLines = new Dictionary<string, List<Position>>();

    private static List<Position> Ring()
    {
        return new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
    }

    // A styled island (one loop border with a recipe).
    private static MapEditor StyledIsland(out string borderId)
    {
        MapEditor editor = new MapEditor();
        BorderStyleChoice choice = new BorderStyleChoice(StyleRegistry.FindNewest("smooth-coast")!, 0.5, 11);
        Assert.True(editor.Execute(new DrawLineCommand(Ring(), 2, choice)).WasDone);
        borderId = editor.Map.Borders.Single().Id;
        Assert.NotNull(editor.FindRecipe(borderId));
        return editor;
    }

    private static double AreaOf(MapEditor editor)
    {
        Province province = editor.Map.Provinces.Single();
        return Math.Abs(PolygonMath.TwiceSignedArea(editor.Map.OutlinesOf(province.Id)[0])) / 2;
    }

    [Fact]
    public void Moving_a_route_node_generates_the_border_again_and_keeps_a_recipe()
    {
        MapEditor editor = StyledIsland(out string borderId);
        BorderRecipe before = editor.FindRecipe(borderId)!;
        double areaBefore = AreaOf(editor);

        List<Position> guide = new List<Position>(before.Guide);
        guide[2] = new Position(720, 300);  // pull the east cape out by 100
        Dictionary<string, List<Position>> guides = new Dictionary<string, List<Position>> { { borderId, guide } };
        CommandResult result = editor.Execute(new ReshapeBordersCommand(NoMoves, NoLines, guides, BorderRestyler.For(editor), Touch));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal("Edit shape", result.CommandName);
        BorderRecipe after = editor.FindRecipe(borderId)!;
        Assert.Equal(new Position(720, 300), after.Guide[2]);
        Assert.Equal(before.Seed, after.Seed);
        Assert.Equal(before.StyleName, after.StyleName);
        Assert.True(AreaOf(editor) > areaBefore + 10000, "the island should have grown eastwards");

        // The new recipe rebuilds the border's line.
        List<Position> rebuilt = StyleRegistry.Find(after.StyleName, after.StyleVersion)!
            .Generate(after.Guide, after.Roughness, after.Seed);
        Assert.Equal(rebuilt.Count, editor.Map.FullLine(editor.Map.GetBorder(borderId)).Count);

        editor.Undo();
        Assert.Same(before, editor.FindRecipe(borderId));
        Assert.Equal(areaBefore, AreaOf(editor), 6);
        editor.Redo();
        Assert.Equal(new Position(720, 300), editor.FindRecipe(borderId)!.Guide[2]);
    }

    [Fact]
    public void Moving_exact_nodes_of_a_styled_border_keeps_its_style_and_undo_gives_back_the_old_recipe()
    {
        MapEditor editor = StyledIsland(out string borderId);
        BorderRecipe old = editor.FindRecipe(borderId)!;
        Border border = editor.Map.GetBorder(borderId);
        List<Position> inner = new List<Position>(border.InnerLine);
        inner.RemoveAt(inner.Count / 2);  // delete one node
        Dictionary<string, List<Position>> lines = new Dictionary<string, List<Position>> { { borderId, inner } };

        CommandResult result = editor.Execute(new ReshapeBordersCommand(NoMoves, lines, NoLines, null, Touch));

        // Since 0.17.2 the border keeps its style (the project owner's rule).
        Assert.True(result.WasDone, result.RefusalReason);
        BorderRecipe? kept = editor.FindRecipe(borderId);
        Assert.NotNull(kept);
        Assert.Equal(old.StyleName, kept!.StyleName);
        Assert.Equal(inner.Count, editor.Map.GetBorder(borderId).InnerLine.Count);
        Assert.Contains(editor.Map.Provinces.Single().Id, result.Changes!.ChangedProvinceIds);
        editor.Undo();
        Assert.Same(old, editor.FindRecipe(borderId));
        Assert.Equal(border.InnerLine.Count, editor.Map.GetBorder(borderId).InnerLine.Count);
    }

    [Fact]
    public void A_moved_junction_is_reported_with_its_borders_and_provinces_and_undone()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new[] { new Position(0, 0), new Position(20, 0), new Position(20, 10), new Position(0, 10), new Position(0, 0) }, 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(10, 0), new Position(10, 10) }, 1));
        Assert.Equal(2, editor.Map.ProvinceCount);
        string pointId = editor.Map.Points.Single(p => p.Position == new Position(10, 0)).Id;
        List<ProvinceChanges> told = new List<ProvinceChanges>();
        editor.Changed += (sender, changes) => told.Add(changes);

        Dictionary<string, Position> moves = new Dictionary<string, Position> { { pointId, new Position(12, 0) } };
        CommandResult result = editor.Execute(new ReshapeBordersCommand(moves, NoLines, NoLines, null, Touch));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(2, told.Single().ChangedProvinceIds.Count);
        Assert.Equal(3, told.Single().Borders.ChangedBorderIds.Count);
        Assert.Equal(new Position(12, 0), editor.Map.GetPoint(pointId).Position);

        editor.Undo();
        Assert.Equal(new Position(10, 0), editor.Map.GetPoint(pointId).Position);
        Assert.Equal(2, told[1].ChangedProvinceIds.Count);
        Assert.Empty(ProvinceMap.FindProblems(editor.Map.Points, editor.Map.Borders, editor.Map.Provinces));
    }

    [Fact]
    public void A_refused_edit_changes_nothing_and_adds_no_undo_step()
    {
        MapEditor editor = StyledIsland(out string borderId);
        int steps = editor.History.UndoCount;
        List<Position> inner = new List<Position> { new Position(0, 0), new Position(2000, 2000), new Position(0, 2000), new Position(2000, 0) };
        Dictionary<string, List<Position>> lines = new Dictionary<string, List<Position>> { { borderId, inner } };

        CommandResult result = editor.Execute(new ReshapeBordersCommand(NoMoves, lines, NoLines, null, Touch));

        Assert.False(result.WasDone);
        Assert.Equal(steps, editor.History.UndoCount);
        Assert.NotNull(editor.FindRecipe(borderId));
    }

    // Review finding (step 10e): a styled border made again with the same
    // inner line (roughness 0: the line is the guide) counts as unchanged,
    // so its old recipe was not set aside; undo then lost the recipe.
    [Fact]
    public void Undo_gives_back_the_recipe_of_a_border_made_again_with_the_same_inner_line()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new[] { new Position(0, 0), new Position(20, 0), new Position(20, 10), new Position(0, 10), new Position(0, 0) }, 1));
        BorderStyleChoice flat = new BorderStyleChoice(StyleRegistry.FindNewest("smooth-coast")!, 0, 3);
        editor.Execute(new DrawLineCommand(new[] { new Position(10, 0), new Position(11, 5), new Position(10, 10) }, 1, flat));
        string borderId = editor.Map.Borders.Single(b => b.InnerLine.Count == 1 && b.InnerLine[0] == new Position(11, 5)).Id;
        BorderRecipe before = editor.FindRecipe(borderId)!;
        string pointId = editor.Map.Points.Single(p => p.Position == new Position(10, 0)).Id;

        Dictionary<string, Position> moves = new Dictionary<string, Position> { { pointId, new Position(12, 0) } };
        Assert.True(editor.Execute(new ReshapeBordersCommand(moves, NoLines, NoLines, BorderRestyler.For(editor), Touch)).WasDone);
        Assert.Equal(new Position(12, 0), editor.FindRecipe(borderId)!.Guide[0]);

        editor.Undo();
        Assert.Same(before, editor.FindRecipe(borderId));
        editor.Redo();
        Assert.Equal(new Position(12, 0), editor.FindRecipe(borderId)!.Guide[0]);
    }
}
