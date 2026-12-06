// StylesAreKeptTests.cs
//
// WHAT: the project owner's rule of 0.17.2, "a border should not lose its
// style at all": after every kind of edit, every styled border (here: every
// border of more than a few positions, since the test map is made only of
// styled lines) still has a recipe; undo gives the old recipes back. Also
// the command that gives a style back to a border that lost it.
//
// WHY: before 0.17.2, several edits dropped recipes (a half of an island
// moved away alone, a pasted province, a split's softened or cut borders,
// a border edited node by node). A border without a recipe can only be
// stretched by the Scale tool.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class StylesAreKeptTests
{
    private const double Snap = 2;
    private static readonly Position WestPoint = new Position(200, 300);
    private static readonly Position EastPoint = new Position(500, 300);

    public static TheoryData<string> Edits()
    {
        return new TheoryData<string>
        {
            "merge", "move one half", "move both halves", "resize", "rotate", "paste", "delete", "cut again", "split",
            "islands", "edit nodes",
        };
    }

    [Theory]
    [MemberData(nameof(Edits))]
    public void Every_styled_border_keeps_a_recipe(string edit)
    {
        MapEditor editor = CutIsland();
        Dictionary<string, BorderRecipe> before = Recipes(editor);

        CommandResult result = Run(editor, edit);

        Assert.True(result.WasDone, result.RefusalReason);
        AssertEveryStyledBorderHasARecipe(editor, edit);
        editor.Undo();
        Assert.Equal(before, Recipes(editor));
    }

    [Fact]
    public void A_border_without_recipe_gets_its_style_back()
    {
        // A plain loop (drawn exactly: no recipe), as in a map whose island lost its style.
        MapEditor editor = new MapEditor();
        List<Position> ring = new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
        Assert.True(editor.Execute(new DrawLineCommand(ring, Snap)).WasDone);
        string border = editor.Map.Borders[0].Id;
        Assert.Null(editor.FindRecipe(border));

        BorderStyleChoice style = new BorderStyleChoice(StyleRegistry.FindNewest("noisy-fractured")!, 0.5, 4);
        RestyleBordersCommand command = new RestyleBordersCommand(new[] { border }, style, FineSnap.From(Snap));
        CommandResult result = editor.Execute(command);

        Assert.True(result.WasDone, result.RefusalReason);
        BorderRecipe? recipe = editor.FindRecipe(border);
        Assert.NotNull(recipe);
        Assert.Equal("noisy-fractured", recipe!.StyleName);
        Assert.True(editor.Map.FullLine(editor.Map.GetBorder(border)).Count > ring.Count, "the style added details");
        Assert.Equal(1, editor.Map.ProvinceCount);

        // A resize now keeps the details' size (the island was only stretched before).
        string id = editor.Map.Provinces[0].Id;
        ShapeTransform bigger = new ShapeTransform(new Position(0, 0), new Position(350, 300), 1.5, 0);
        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, bigger, 12, 8, BorderRestyler.For(editor))).WasDone);
        Assert.NotNull(editor.FindRecipe(editor.Map.Borders[0].Id));

        editor.Undo();
        editor.Undo();
        Assert.Null(editor.FindRecipe(border));
    }

    private static CommandResult Run(MapEditor editor, string edit)
    {
        string west = editor.Map.FindProvinceAt(WestPoint)!;
        string east = editor.Map.FindProvinceAt(EastPoint)!;
        BorderRestyler restyler = BorderRestyler.For(editor);
        ShapeTransform away = ShapeTransform.Move(new Position(-800, 0));
        switch (edit)
        {
            case "merge":
                return editor.Execute(new MergeProvincesCommand(west, new[] { east }));
            case "move one half":
                return editor.Execute(new TransformProvincesCommand(new[] { west }, away, 12, 8, restyler, false));
            case "move both halves":
                return editor.Execute(new TransformProvincesCommand(new[] { west, east }, away, 12, 8, restyler, false));
            case "resize":
                return editor.Execute(new TransformProvincesCommand(new[] { west, east },
                    new ShapeTransform(new Position(0, 0), new Position(350, 300), 1.5, 0), 12, 8, restyler));
            case "rotate":
                return editor.Execute(new TransformProvincesCommand(new[] { west, east },
                    new ShapeTransform(new Position(0, 0), new Position(350, 300), 1, 30), 12, 8, restyler));
            case "paste":
                return editor.Execute(new PasteProvincesCommand(new[] { CopiedProvince.From(editor.Map, west, editor.FindRecipe)! },
                    new Position(-900, 0), 12, 8));
            case "delete":
                return editor.Execute(new DeleteProvincesCommand(new[] { west }));
            case "cut again":
                return editor.Execute(new DrawLineCommand(new List<Position> { new Position(0, 300), new Position(700, 300) }, Snap));
            case "split":
                return editor.Execute(new SplitProvinceCommand(SplitPlanner.Plan(editor.Map, west,
                    new List<IReadOnlyList<Position>>(), new SplitSettings { Number = 3 })));
            case "islands":
                return editor.Execute(new AddIslandsCommand(IslandPlanner.Plan(editor.Map, new Position(1200, 300),
                    new IslandSettings { Radius = 150, Provinces = 3 }, Snap)));
            default:
                return EditNodes(editor);
        }
    }

    // Moves one inner node of the longest border by 3 map units (exact nodes, no route).
    private static CommandResult EditNodes(MapEditor editor)
    {
        Border longest = editor.Map.Borders[0];
        foreach (Border border in editor.Map.Borders)
        {
            if (border.InnerLine.Count > longest.InnerLine.Count)
            {
                longest = border;
            }
        }

        List<Position> inner = new List<Position>(longest.InnerLine);
        inner[10] = new Position(inner[10].X + 3, inner[10].Y + 3);
        return editor.Execute(new ReshapeBordersCommand(new Dictionary<string, Position>(),
            new Dictionary<string, List<Position>> { { longest.Id, inner } }, new Dictionary<string, List<Position>>(), null, 0.01));
    }

    // A styled island cut in two by a styled line: every border is styled.
    private static MapEditor CutIsland()
    {
        MapEditor editor = new MapEditor();
        List<Position> ring = new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
        Assert.True(editor.Execute(new DrawLineCommand(ring, Snap,
            new BorderStyleChoice(StyleRegistry.FindNewest("noisy-fractured")!, 0.5, 11))).WasDone);
        List<Position> cut = new List<Position> { new Position(350, 0), new Position(360, 300), new Position(350, 600) };
        Assert.True(editor.Execute(new DrawLineCommand(cut, Snap,
            new BorderStyleChoice(StyleRegistry.FindNewest("smooth-fractured")!, 0.5, 5))).WasDone);
        AssertEveryStyledBorderHasARecipe(editor, "the test map");
        return editor;
    }

    // Borders of 6 positions or more: a straight piece of 2 to 5 positions has no details to keep.
    private static void AssertEveryStyledBorderHasARecipe(MapEditor editor, string edit)
    {
        foreach (Border border in editor.Map.Borders)
        {
            int count = editor.Map.FullLine(border).Count;
            Assert.True(count < 6 || editor.FindRecipe(border.Id) != null,
                $"after {edit}: border {border.Id} of {count} positions has no recipe");
        }
    }

    private static Dictionary<string, BorderRecipe> Recipes(MapEditor editor)
    {
        Dictionary<string, BorderRecipe> found = new Dictionary<string, BorderRecipe>(StringComparer.Ordinal);
        foreach (Border border in editor.Map.Borders)
        {
            BorderRecipe? recipe = editor.FindRecipe(border.Id);
            if (recipe != null)
            {
                found[border.Id] = recipe;
            }
        }

        return found;
    }
}
