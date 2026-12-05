// MoveSelectionCommandTests.cs
//
// WHAT: tests of MoveSelectionCommand (after 0.15.0): a river that splits
// provinces is taken back and made again at its new place; a styled lone
// line keeps its recipe; undo puts everything back exactly.
//
// WHY: moving rivers and lone lines changes the shapes of the provinces
// they touch, so the command must leave a clean map and one undo step.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class MoveSelectionCommandTests
{
    [Fact]
    public void A_splitting_river_moved_splits_the_province_at_its_new_place()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new DrawLineCommand(Square(), 1)).WasDone);
        River river = new River(StableIds.NewRiverId(), "Split", new[] { new Position(150, 90), new Position(150, 310) },
            null, new RiverEffects(false, true, false, 4));
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        string before = MapFingerprint.Of(editor.Map);
        Assert.Equal(2, editor.Map.ProvinceCount);

        CommandResult result = editor.Execute(new MoveSelectionCommand(new string[0], new string[0], new[] { river.Id },
            new string[0], new Position(100, 0), 0, 1, BorderRestyler.For(editor)));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal(editor.Map.FindProvinceAt(new Position(120, 200)), editor.Map.FindProvinceAt(new Position(200, 200)));
        Assert.NotEqual(editor.Map.FindProvinceAt(new Position(200, 200)), editor.Map.FindProvinceAt(new Position(280, 200)));
        ProvinceChecks.AssertConsistent(editor.Map, 1, true);
        editor.Undo();
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void A_styled_lone_line_keeps_its_recipe_when_moved()
    {
        MapEditor editor = new MapEditor();
        List<Position> line = new List<Position> { new Position(0, 0), new Position(200, 30), new Position(400, 0) };
        BorderStyleChoice style = new BorderStyleChoice(StyleRegistry.FindNewest("noisy-fractured")!, 0.5, 4);
        Assert.True(editor.Execute(new DrawLineCommand(line, 1, style)).WasDone);
        string lone = editor.Map.FindLoneBorderIds()[0];
        Assert.NotNull(editor.FindRecipe(lone));

        CommandResult result = editor.Execute(new MoveSelectionCommand(new string[0], new[] { lone }, new string[0],
            new string[0], new Position(0, 500), 0, 1, BorderRestyler.For(editor)));

        Assert.True(result.WasDone, result.RefusalReason);
        string moved = Assert.Single(editor.Map.FindLoneBorderIds());
        BorderRecipe? recipe = editor.FindRecipe(moved);
        Assert.NotNull(recipe);
        Assert.Equal(500, recipe!.Guide[0].Y, 6);
        editor.Undo();
        Assert.NotNull(editor.FindRecipe(lone));
    }

    private static List<Position> Square()
    {
        return new List<Position>
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300), new Position(100, 300), new Position(100, 100),
        };
    }
}
