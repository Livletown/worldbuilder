// StyledDrawingTests.cs
//
// WHAT: tests of drawing with a terrain style (step 5): the stroke becomes
// a generated border, the border keeps its recipe, undo and redo take the
// recipe out and put it back, the recipe rebuilds exactly the same line,
// and a styled line cut into pieces keeps no recipe.
//
// WHY: decision 8b (recipe and final line both kept) and CLAUDE.md rule 6
// (every change undoable).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public class StyledDrawingTests
{
    private static BorderStyleChoice Choice(string style, int seed)
    {
        return new BorderStyleChoice(StyleRegistry.FindNewest(style)!, 0.5, seed);
    }

    private static List<Position> Ring()
    {
        // A closed rough "island" coast, drawn clockwise on screen.
        return new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
    }

    [Fact]
    public void A_styled_closed_line_makes_one_province_with_a_recipe()
    {
        MapEditor editor = new MapEditor();
        DrawLineCommand command = new DrawLineCommand(Ring(), 2, Choice("smooth-coast", 11));
        Assert.True(editor.Execute(command).WasDone);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal("Draw smooth coast", command.Name);

        Border border = editor.Map.Borders[0];
        BorderRecipe recipe = editor.FindRecipe(border.Id)!;
        Assert.Equal("smooth-coast", recipe.StyleName);
        Assert.Equal(1, recipe.StyleVersion);
        Assert.Equal(11, recipe.Seed);
        Assert.Equal(0.5, recipe.Roughness);

        // The recipe rebuilds exactly the border's line.
        List<Position> rebuilt = StyleRegistry.Find(recipe.StyleName, recipe.StyleVersion)!
            .Generate(recipe.Guide, recipe.Roughness, recipe.Seed);
        Assert.Equal(rebuilt, editor.Map.FullLine(border));
        Assert.True(rebuilt.Count > Ring().Count * 5, "the line should be far more detailed than the stroke");

        // The saved picture of the map carries the recipe.
        Assert.Single(editor.ToDocument().Recipes);
    }

    [Fact]
    public void Undo_and_redo_take_the_recipe_out_and_put_it_back()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Ring(), 2, Choice("mountain", 3)));
        string borderId = editor.Map.Borders[0].Id;

        editor.Undo();
        Assert.Null(editor.FindRecipe(borderId));
        Assert.Empty(editor.ToDocument().Recipes);

        editor.Redo();
        Assert.NotNull(editor.FindRecipe(borderId));
        Assert.Single(editor.ToDocument().Recipes);
    }

    [Fact]
    public void A_later_line_across_a_styled_border_sets_its_recipe_aside()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Ring(), 2, Choice("fragmented-political", 5)));
        string borderId = editor.Map.Borders[0].Id;
        BorderRecipe whole = editor.FindRecipe(borderId)!;

        // A plain line straight across the island cuts the styled border.
        // The whole recipe is set aside; each piece gets its part of the
        // guide (RecipePieces.cs), with the piece's ends as its ends.
        Assert.True(editor.Execute(new DrawLineCommand(new List<Position> { new Position(0, 300), new Position(800, 300) }, 2)).WasDone);
        Assert.NotSame(whole, editor.FindRecipe(borderId));
        foreach (BorderRecipe piece in editor.ToDocument().Recipes)
        {
            List<Position> line = editor.Map.FullLine(editor.Map.GetBorder(piece.BorderId));
            Assert.Equal(line[0], piece.Guide[0]);
            Assert.Equal(line[line.Count - 1], piece.Guide[piece.Guide.Count - 1]);
            Assert.Equal(whole.Seed, piece.Seed);
        }

        editor.Undo();
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(borderId, editor.Map.Borders[0].Id);
        Assert.Single(editor.Map.Borders);
        Assert.NotNull(editor.FindRecipe(borderId));
    }

    [Fact]
    public void A_styled_line_cut_into_pieces_gives_each_piece_its_part_of_the_recipe()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Ring(), 2));

        // A river drawn right across the island is cut where it meets the
        // coast. No piece is the whole line, but each piece with a bend
        // gets the part of the guide between its ends (RecipePieces.cs).
        DrawLineCommand river = new DrawLineCommand(
            new List<Position> { new Position(0, 290), new Position(400, 310), new Position(800, 290) }, 2, Choice("river", 8));
        Assert.True(editor.Execute(river).WasDone);
        Assert.NotEmpty(river.MadeRecipes);
        foreach (BorderRecipe piece in river.MadeRecipes)
        {
            List<Position> line = editor.Map.FullLine(editor.Map.GetBorder(piece.BorderId));
            Assert.True(line.Count > 2);
            Assert.Equal(line[0], piece.Guide[0]);
            Assert.Equal(line[line.Count - 1], piece.Guide[piece.Guide.Count - 1]);
        }

        Assert.True(editor.Map.ProvinceCount >= 2);
    }

    [Fact]
    public void A_styled_line_between_two_junctions_ends_exactly_on_them()
    {
        MapEditor editor = new MapEditor();
        List<Position> square = new List<Position>
        {
            new Position(0, 0), new Position(1000, 0), new Position(1000, 1000), new Position(0, 1000), new Position(0, 0),
        };
        editor.Execute(new DrawLineCommand(square, 2));

        // From near the top edge's middle to near the bottom edge's middle:
        // the ends snap onto the edges, the middle is styled.
        DrawLineCommand mountains = new DrawLineCommand(
            new List<Position> { new Position(500, 1), new Position(520, 500), new Position(500, 999) }, 3, Choice("mountain", 2));
        Assert.True(editor.Execute(mountains).WasDone);
        Assert.Single(mountains.MadeRecipes);
        Assert.Equal(2, editor.Map.ProvinceCount);
        Border border = editor.Map.GetBorder(mountains.MadeRecipes[0].BorderId);
        List<Position> line = editor.Map.FullLine(border);
        Assert.Equal(new Position(500, 0), line[0]);
        Assert.Equal(new Position(500, 1000), line[line.Count - 1]);
    }

    [Fact]
    public void A_styled_line_does_not_cut_through_borders_its_stroke_did_not_cross()
    {
        // Heavy test: waits until no speed test runs, so it never slows one
        // down (a speed test failed on macOS CI while this ran beside it).
        using IDisposable speedLock = SpeedTestLock.Take();
        // Review finding: deep fjords used to break through the far side of
        // a province and create extra slivers. Now the style is calmed instead.
        for (int seed = 1; seed <= 20; seed++)
        {
            MapEditor editor = new MapEditor();
            List<Position> square = new List<Position>
            {
                new Position(0, 0), new Position(1000, 0), new Position(1000, 1000), new Position(0, 1000), new Position(0, 0),
            };
            editor.Execute(new DrawLineCommand(square, 2));
            DrawLineCommand coast = new DrawLineCommand(
                new List<Position> { new Position(1, 500), new Position(999, 500) }, 3, new BorderStyleChoice(StyleRegistry.FindNewest("fjord-coast")!, 1.0, seed));
            Assert.True(editor.Execute(coast).WasDone);
            Assert.Equal(2, editor.Map.ProvinceCount);
            Assert.Single(coast.MadeRecipes);
            Assert.Equal(coast.UsedRoughness, coast.MadeRecipes[0].Roughness);
        }
    }

    [Fact]
    public void A_styled_stroke_whose_ends_snap_together_makes_a_closed_province()
    {
        MapEditor editor = new MapEditor();
        DrawLineCommand island = new DrawLineCommand(
            new List<Position> { new Position(100, 100), new Position(500, 120), new Position(400, 450), new Position(101, 102) }, 3,
            Choice("smooth-coast", 4));
        Assert.True(editor.Execute(island).WasDone);
        Assert.Equal(1, editor.Map.ProvinceCount);
    }
}
