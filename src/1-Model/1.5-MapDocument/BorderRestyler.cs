// BorderRestyler.cs
//
// WHAT: generates a border's style again at a new size (step 10c, the
// "Regenerate border styles" option of the Scale tool). For a border that
// still has its recipe (the rough guide, style, roughness and seed, step
// 5), the guide is resized and turned like the province, and the style
// makes a brand new line from it.
//
// WHY: a styled border has details of a certain size (small bays, crests).
// Simply resizing a province 3 times makes those details 3 times bigger,
// which looks wrong next to the borders around it. Generating the line
// again from the resized guide keeps details at their usual size. With the
// same seed, the new line keeps the "personality" of the old one.
//
// Borders without a recipe (drawn exactly, or cut by a later line) are
// simply resized, and so is a border whose new line would come too close
// to itself. Known limit: the new borders get no recipe of their own (the
// whole outline is drawn as one line and cut), so a second resize cannot
// generate them again. The new line's ends are set exactly on the resized
// junctions, so the outline stays closed.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Generates border styles again after a resize (see the file header).</summary>
public sealed class BorderRestyler
{
    private readonly Func<string, BorderRecipe?> recipeOf;
    private readonly Func<string, int, TerrainStyle?> styleOf;

    /// <summary>Creates a restyler from two look-ups.</summary>
    /// <param name="recipeOf">A border ID -> its recipe, or null.</param>
    /// <param name="styleOf">A style name and version -> the style, or null when unknown.</param>
    public BorderRestyler(Func<string, BorderRecipe?> recipeOf, Func<string, int, TerrainStyle?> styleOf)
    {
        ArgumentNullException.ThrowIfNull(recipeOf);
        ArgumentNullException.ThrowIfNull(styleOf);
        this.recipeOf = recipeOf;
        this.styleOf = styleOf;
    }

    /// <summary>A restyler reading an editor's recipes, built-in styles and the map's own styles.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The restyler.</returns>
    public static BorderRestyler For(MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return new BorderRestyler(editor.FindRecipe,
            (name, version) => StyleRegistry.Find(name, version) ?? editor.Features.FindCustomStyle(name, version));
    }

    /// <summary>The recipe of a border, or null when it has none (step 10e: the Edit shape tool's route mode).</summary>
    /// <param name="borderId">The border.</param>
    /// <returns>The recipe, or null.</returns>
    public BorderRecipe? RecipeOf(string borderId)
    {
        ArgumentNullException.ThrowIfNull(borderId);
        return recipeOf(borderId);
    }

    /// <summary>
    /// Generates a border's line again from a new guide, with the style,
    /// roughness and seed of its recipe (step 10e: a route edited with the
    /// Edit shape tool). The line starts and ends exactly on the guide's ends.
    /// </summary>
    /// <param name="recipe">The border's recipe.</param>
    /// <param name="guide">The new guide, at least 2 positions, from the border's start to its end.</param>
    /// <param name="gap">How close the new line may come to itself (as in <see cref="NewLine"/>).</param>
    /// <returns>The new line and its new recipe, or null when the style is unknown here or the line would touch itself.</returns>
    public (List<Position> Line, BorderRecipe Recipe)? FromGuide(BorderRecipe recipe, IReadOnlyList<Position> guide, double gap)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(guide);
        TerrainStyle? style = styleOf(recipe.StyleName, recipe.StyleVersion);
        if (style == null || guide.Count < 2)
        {
            return null;
        }

        double roughness = Math.Clamp(recipe.Roughness, BorderRecipe.MinimumRoughness, BorderRecipe.MaximumRoughness);
        List<Position> line = style.Generate(guide, roughness, recipe.Seed);
        if (CrossingFinder.FindSelfCrossings(line, gap).Count != 0)
        {
            return null;
        }

        BorderRecipe newRecipe = new BorderRecipe(recipe.BorderId, guide, recipe.StyleName, recipe.StyleVersion,
            recipe.Roughness, recipe.Seed, recipe.Extras);
        return (line, newRecipe);
    }

    /// <summary>
    /// The new line of one border after a transform, from its start to its
    /// end, or null when it has no recipe (or its style is unknown here).
    /// </summary>
    /// <param name="map">The map, to read the border's present ends.</param>
    /// <param name="borderId">The border.</param>
    /// <param name="transform">The resize (and turn, and move).</param>
    /// <param name="gap">How close the new line may come to itself, in map units (as for a styled pen line:
    /// twice the fine snap distance). A line coming closer is not used: the border is then only resized.</param>
    /// <returns>The new line, or null.</returns>
    public List<Position>? NewLine(ProvinceMap map, string borderId, ShapeTransform transform, double gap)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(borderId);
        ArgumentNullException.ThrowIfNull(transform);
        BorderRecipe? recipe = recipeOf(borderId);
        TerrainStyle? style = recipe == null ? null : styleOf(recipe.StyleName, recipe.StyleVersion);
        if (recipe == null || style == null || recipe.Guide.Count < 2)
        {
            return null;
        }

        List<Position> guide = new List<Position>();
        foreach (Position p in recipe.Guide)
        {
            guide.Add(transform.Apply(p));
        }

        // The ends exactly on the resized junctions (the guide's ends are
        // the junctions as they were drawn, within rounding).
        List<Position> present = map.FullLine(map.GetBorder(borderId));
        guide[0] = transform.Apply(present[0]);
        guide[guide.Count - 1] = transform.Apply(present[present.Count - 1]);
        double roughness = Math.Clamp(recipe.Roughness, BorderRecipe.MinimumRoughness, BorderRecipe.MaximumRoughness);
        List<Position> line = style.Generate(guide, roughness, recipe.Seed);

        // As for the pen (DrawLineCommand): a line touching itself would be
        // glued together when drawn; the plain resized line is used instead.
        return CrossingFinder.FindSelfCrossings(line, gap).Count == 0 ? line : null;
    }
}
