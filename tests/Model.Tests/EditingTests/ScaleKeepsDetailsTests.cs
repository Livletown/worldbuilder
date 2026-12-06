// ScaleKeepsDetailsTests.cs
//
// WHAT: tests of the fix "sometimes, when scaling provinces, their noise
// is stretching" (the project owner's bug report after 0.15.0). Resizing a
// province with "Regenerate border styles" must give its styled borders
// details of the usual size, also when:
//   - the styled border was cut by a later line (piece recipes);
//   - the province was already resized or moved once (recipes follow);
//   - "Fit to neighbours" is on (the tools' default; 0.17.1 fix: fitting
//     added positions to the borders, so their recipes were lost after the
//     first resize and the next resizes only stretched the details).
//
// WHY: before the fix, a recipe was kept only for a styled border never
// cut and never moved, so in a real map most borders were just stretched.
// The measure used here: the average length of a line's segments. A line
// three times bigger with regenerated details keeps segments of about the
// same length; a stretched one has segments three times longer.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class ScaleKeepsDetailsTests
{
    private const double Snap = 2;

    [Fact]
    public void Both_pieces_of_a_cut_styled_coast_keep_a_recipe()
    {
        MapEditor editor = StyledIsland("noisy-fractured");

        CutInTwo(editor);

        // The rough coast can cross the cut more than twice: 2 or more provinces.
        Assert.True(editor.Map.ProvinceCount >= 2);
        foreach (Border border in editor.Map.Borders)
        {
            List<Position> line = editor.Map.FullLine(border);
            if (line.Count > 2)
            {
                BorderRecipe? recipe = editor.FindRecipe(border.Id);
                Assert.NotNull(recipe);
                Assert.Equal(line[0], recipe!.Guide[0]);
                Assert.Equal(line[line.Count - 1], recipe.Guide[recipe.Guide.Count - 1]);
            }
        }
    }

    [Fact]
    public void Undoing_the_cut_brings_back_the_whole_recipe_only()
    {
        MapEditor editor = StyledIsland("noisy-fractured");
        string coast = editor.Map.Borders[0].Id;
        BorderRecipe whole = editor.FindRecipe(coast)!;

        CutInTwo(editor);
        editor.Undo();

        Assert.Single(editor.Map.Borders);
        Assert.Same(whole, editor.FindRecipe(editor.Map.Borders[0].Id));
    }

    [Fact]
    public void A_half_of_a_cut_island_resized_three_times_keeps_small_details()
    {
        MapEditor editor = StyledIsland("noisy-fractured");
        CutInTwo(editor);
        string half = editor.Map.FindProvinceAt(new Position(200, 300))!;
        double before = MeanSegment(editor, half);

        ShapeTransform bigger = new ShapeTransform(new Position(-900, 0), new Position(200, 300), 3, 0);
        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { half }, bigger, 0, Snap, BorderRestyler.For(editor)));

        Assert.True(result.WasDone, result.RefusalReason);
        double after = MeanSegment(editor, half);
        Assert.True(after < before * 1.8, $"details stretched: mean segment {before:0.00} -> {after:0.00}");
        ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(Snap), true);
    }

    [Fact]
    public void A_second_resize_still_regenerates_the_details()
    {
        MapEditor editor = StyledIsland("noisy-fractured");
        string id = editor.Map.Provinces[0].Id;
        double start = MeanSegment(editor, id);
        ShapeTransform bigger = new ShapeTransform(new Position(0, 0), new Position(350, 300), 1.8, 0);

        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, bigger, 0, Snap, BorderRestyler.For(editor))).WasDone);
        Assert.NotNull(editor.FindRecipe(editor.Map.Borders[0].Id));
        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, bigger, 0, Snap, BorderRestyler.For(editor))).WasDone);

        double after = MeanSegment(editor, id);
        Assert.True(after < start * 1.8, $"details stretched after two resizes: {start:0.00} -> {after:0.00}");
    }

    [Fact]
    public void Three_resizes_with_fit_to_neighbours_keep_regenerating_the_details()
    {
        // As the Scale tool does it: fitting on (12 screen pixels), snap 8
        // pixels, at a close zoom (1 pixel = 1 map unit) and a far one.
        foreach (double unitsPerPixel in new[] { 1.0, 10.0 })
        {
            MapEditor editor = StyledIsland("noisy-fractured");
            string id = editor.Map.Provinces[0].Id;
            double start = MeanSegment(editor, id);
            for (int resize = 0; resize < 3; resize++)
            {
                ShapeTransform bigger = new ShapeTransform(new Position(0, 0), new Position(350, 300), 1.5, 0);
                CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { id }, bigger,
                    12 * unitsPerPixel, 8 * unitsPerPixel, BorderRestyler.For(editor)));

                Assert.True(result.WasDone, result.RefusalReason);
                Assert.NotNull(editor.FindRecipe(editor.Map.Borders[0].Id));
            }

            double after = MeanSegment(editor, id);
            Assert.True(after < start * 1.5, $"details stretched after three fitted resizes: {start:0.00} -> {after:0.00}");
            Assert.True(after > start / 1.5, $"positions were added: mean segment {start:0.00} -> {after:0.00}");
        }
    }

    [Fact]
    public void Moving_with_fit_to_neighbours_in_empty_space_adds_no_positions()
    {
        MapEditor editor = StyledIsland("smooth");
        string id = editor.Map.Provinces[0].Id;
        int before = editor.Map.FullLine(editor.Map.Borders[0]).Count;

        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, ShapeTransform.Move(new Position(1000, 0)), 12,
            8, BorderRestyler.For(editor), false)).WasDone);

        Assert.Equal(before, editor.Map.FullLine(editor.Map.Borders[0]).Count);
        Assert.NotNull(editor.FindRecipe(editor.Map.Borders[0].Id));
    }

    [Fact]
    public void A_province_resized_next_to_a_neighbour_keeps_recipes_on_its_free_coast()
    {
        // A plain square neighbour on the left, a little away from the
        // island; the island is resized a little with fitting on, so its
        // outline is pulled onto the square's side (the coast's ends move by
        // up to the fit distance), and its coast must keep a recipe, twice.
        MapEditor editor = StyledIsland("noisy-fractured");
        string id = editor.Map.Provinces[0].Id;
        List<Position> square = new List<Position>
        {
            new Position(-400, 100), new Position(70, 100), new Position(70, 480), new Position(-400, 480), new Position(-400, 100),
        };
        Assert.True(editor.Execute(new DrawLineCommand(square, Snap)).WasDone);

        for (int resize = 0; resize < 2; resize++)
        {
            ShapeTransform bigger = new ShapeTransform(new Position(0, 0), new Position(350, 300), 1.05, 0);
            CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { id }, bigger, 20, Snap, BorderRestyler.For(editor)));
            Assert.True(result.WasDone, result.RefusalReason);
            int styledPositions = 0;
            int allPositions = 0;
            foreach (ProvinceRing ring in editor.Map.GetProvince(id).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    int count = editor.Map.FullLine(editor.Map.GetBorder(step.BorderId)).Count;
                    allPositions += count;
                    styledPositions += editor.FindRecipe(step.BorderId) != null ? count : 0;
                }
            }

            Assert.True(styledPositions > allPositions / 2, $"only {styledPositions} of {allPositions} positions keep a recipe");
        }
    }

    [Fact]
    public void A_moved_province_can_still_be_resized_with_new_details()
    {
        MapEditor editor = StyledIsland("noisy-fractured");
        string id = editor.Map.Provinces[0].Id;
        double start = MeanSegment(editor, id);

        // The Select tool's move gives the restyler but does not regenerate.
        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, ShapeTransform.Move(new Position(300, 0)), 0,
            Snap, BorderRestyler.For(editor), false)).WasDone);
        Assert.NotNull(editor.FindRecipe(editor.Map.Borders[0].Id));
        ShapeTransform bigger = new ShapeTransform(new Position(0, 0), new Position(650, 300), 3, 0);
        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, bigger, 0, Snap, BorderRestyler.For(editor))).WasDone);

        double after = MeanSegment(editor, id);
        Assert.True(after < start * 1.8, $"details stretched after move + resize: {start:0.00} -> {after:0.00}");
    }

    [Fact]
    public void Undo_of_a_resize_gives_back_the_old_recipe()
    {
        MapEditor editor = StyledIsland("noisy-fractured");
        string id = editor.Map.Provinces[0].Id;
        BorderRecipe original = editor.FindRecipe(editor.Map.Borders[0].Id)!;
        string fingerprint = MapFingerprint.Of(editor.Map);
        ShapeTransform bigger = new ShapeTransform(new Position(0, 0), new Position(350, 300), 2, 0);

        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, bigger, 0, Snap, BorderRestyler.For(editor))).WasDone);
        editor.Undo();

        Assert.Equal(fingerprint, MapFingerprint.Of(editor.Map));
        Assert.Same(original, editor.FindRecipe(editor.Map.Borders[0].Id));
    }

    [Fact]
    public void A_recipe_of_a_style_unknown_here_follows_a_moved_province()
    {
        // A recipe from a newer app version (a style this app does not know)
        // must not be lost when the province moves (CLAUDE.md: never delete
        // old data silently).
        MapEditor drawing = new MapEditor();
        List<Position> square = new List<Position>
        {
            new Position(0, 0), new Position(100, 0), new Position(100, 100), new Position(0, 100), new Position(0, 0),
        };
        Assert.True(drawing.Execute(new DrawLineCommand(square, Snap)).WasDone);
        Map plain = drawing.ToDocument();
        BorderRecipe future = new BorderRecipe(plain.Borders[0].Id, square, "future-style", 9, 0.5, 3);
        MapEditor editor = new MapEditor(new Map(plain.Points, plain.Borders, new[] { future }, plain.Provinces));
        string id = editor.Map.Provinces[0].Id;

        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, ShapeTransform.Move(new Position(500, 0)), 0,
            Snap, BorderRestyler.For(editor), false)).WasDone);

        BorderRecipe? moved = editor.FindRecipe(editor.Map.Borders[0].Id);
        Assert.NotNull(moved);
        Assert.Equal("future-style", moved!.StyleName);
        Assert.Equal(500, moved.Guide[0].X, 6);
    }

    [Fact]
    public void A_piece_gets_the_part_of_the_guide_between_its_ends()
    {
        BorderRecipe whole = new BorderRecipe("b-1", new[] { new Position(0, 0), new Position(50, 0), new Position(100, 0) },
            "mountain", 1, 0.5, 7);
        List<Position> line = new List<Position>
        {
            new Position(0, 0), new Position(20, 3), new Position(40, -3), new Position(60, 3), new Position(80, -3), new Position(100, 0),
        };
        // Cut at x = 30 (on the segment 20..40) and at x = 70 (on 60..80).
        List<Position> piece = new List<Position> { new Position(30, 0), new Position(40, -3), new Position(60, 3), new Position(70, 0) };

        BorderRecipe? made = RecipePieces.PieceOf(whole, line, "b-2", piece);

        Assert.NotNull(made);
        Assert.Equal("b-2", made!.BorderId);
        Assert.Equal(new[] { new Position(30, 0), new Position(50, 0), new Position(70, 0) }, made.Guide);
        Assert.Equal(7, made.Seed);
        Assert.Null(RecipePieces.PieceOf(whole, line, "b-3", new List<Position> { new Position(30, 0), new Position(41, -3), new Position(70, 0) }));
    }

    private static MapEditor StyledIsland(string styleName)
    {
        List<Position> ring = new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
        MapEditor editor = new MapEditor();
        BorderStyleChoice style = new BorderStyleChoice(StyleRegistry.FindNewest(styleName)!, 0.5, 11);
        Assert.True(editor.Execute(new DrawLineCommand(ring, Snap, style)).WasDone);
        Assert.NotNull(editor.FindRecipe(editor.Map.Borders[0].Id));
        return editor;
    }

    // A straight plain line across the island, from sea to sea.
    private static void CutInTwo(MapEditor editor)
    {
        List<Position> cut = new List<Position> { new Position(350, 0), new Position(350, 600) };
        Assert.True(editor.Execute(new DrawLineCommand(cut, Snap)).WasDone);
    }

    // The average segment length of a province's outline.
    private static double MeanSegment(MapEditor editor, string provinceId)
    {
        double length = 0;
        int count = 0;
        foreach (ProvinceRing ring in editor.Map.GetProvince(provinceId).Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                List<Position> line = editor.Map.FullLine(editor.Map.GetBorder(step.BorderId));
                for (int i = 0; i < line.Count - 1; i++)
                {
                    length += SegmentMath.Distance(line[i], line[i + 1]);
                    count++;
                }
            }
        }

        return length / count;
    }
}
