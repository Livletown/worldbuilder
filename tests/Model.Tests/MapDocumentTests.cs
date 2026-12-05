// MapDocumentTests.cs
//
// WHAT: checks the map document: an empty map, recipe lookup, and refusal of
// recipes that belong to no border.

using System;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

// "MapDocument" is both the subset's namespace and the class name; this alias
// says we mean the class.
using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests;

public sealed class MapDocumentTests
{
    private static readonly Position[] Guide = { new Position(0, 0), new Position(10, 0) };

    [Fact]
    public void An_empty_map_has_nothing_in_it()
    {
        Map map = Map.CreateEmpty();
        Assert.Empty(map.Points);
        Assert.Empty(map.Borders);
        Assert.Empty(map.Recipes);
        Assert.Empty(map.Provinces);
    }

    [Fact]
    public void A_recipe_is_found_by_its_border_id()
    {
        Border border = new Border("bd-1", "pt-a", "pt-b", new Position[0]);
        BorderRecipe recipe = new BorderRecipe("bd-1", Guide, "river", 1, 0.5, 3);
        Map map = new Map(new MapPoint[0], new[] { border }, new[] { recipe }, new Province[0]);
        Assert.Same(recipe, map.FindRecipe("bd-1"));
        Assert.Null(map.FindRecipe("bd-other"));
    }

    [Fact]
    public void A_recipe_for_a_missing_border_is_refused()
    {
        BorderRecipe recipe = new BorderRecipe("bd-missing", Guide, "river", 1, 0.5, 3);
        Assert.Throws<ArgumentException>(() => new Map(new MapPoint[0], new Border[0], new[] { recipe }, new Province[0]));
    }

    [Fact]
    public void Two_recipes_for_one_border_are_refused()
    {
        Border border = new Border("bd-1", "pt-a", "pt-b", new Position[0]);
        BorderRecipe first = new BorderRecipe("bd-1", Guide, "river", 1, 0.5, 3);
        BorderRecipe second = new BorderRecipe("bd-1", Guide, "mountain", 1, 0.5, 4);
        Assert.Throws<ArgumentException>(() => new Map(new MapPoint[0], new[] { border }, new[] { first, second }, new Province[0]));
    }
}
