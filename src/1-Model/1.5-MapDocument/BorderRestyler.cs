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
// Borders without a recipe (drawn exactly) are simply resized, and so is
// a border whose new line would come too close to itself with six seeds.
// The new line comes with its new recipe (TransformProvincesCommand gives
// it to the placed border), so a second resize can generate it again: the
// fix of "the noise stretches when scaling, sometimes" (after 0.15.0).
// The new line's ends are set exactly on the resized junctions, so the
// outline stays closed.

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
    /// end, with the recipe that makes it; or null when the border has no
    /// recipe.
    /// </summary>
    /// <param name="map">The map, to read the border's present ends.</param>
    /// <param name="borderId">The border.</param>
    /// <param name="transform">The resize (and turn, and move).</param>
    /// <param name="gap">How close the new line may come to itself, in map units (as for a styled pen line:
    /// twice the fine snap distance).</param>
    /// <param name="regenerate">True: the style makes a brand new line from the transformed guide (a resize keeps
    /// details at their usual size). False: the present line is only transformed, and the recipe's guide with it.</param>
    /// <returns>The new line and its recipe (with the border's present ID), or null when the border has no recipe.
    /// With a style unknown here, the line is only transformed.</returns>
    public (List<Position> Line, BorderRecipe Recipe)? NewLine(ProvinceMap map, string borderId, ShapeTransform transform,
        double gap, bool regenerate = true)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(borderId);
        ArgumentNullException.ThrowIfNull(transform);
        BorderRecipe? recipe = recipeOf(borderId);
        if (recipe == null || recipe.Guide.Count < 2)
        {
            return null;
        }

        // A style unknown here (made by a newer app version) cannot generate
        // a line, but its recipe must still follow the border, not be lost.
        TerrainStyle? style = styleOf(recipe.StyleName, recipe.StyleVersion);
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
        List<Position> transformed = new List<Position>();
        foreach (Position p in present)
        {
            transformed.Add(transform.Apply(p));
        }

        if (regenerate && style != null)
        {
            // As for the pen (DrawLineCommand): a line touching itself would
            // be glued together when drawn, so up to five other seeds are
            // tried first. The seed that worked goes into the new recipe.
            // (Before, the first failure fell back to the stretched line:
            // one of the "noise stretches when scaling" cases.)
            double roughness = Math.Clamp(recipe.Roughness, BorderRecipe.MinimumRoughness, BorderRecipe.MaximumRoughness);
            for (int attempt = 0; attempt < 6; attempt++)
            {
                int seed = unchecked(recipe.Seed + attempt);
                List<Position> line = style.Generate(guide, roughness, seed);
                if (CrossingFinder.FindSelfCrossings(line, gap).Count == 0)
                {
                    BorderRecipe made = new BorderRecipe(borderId, guide, recipe.StyleName, recipe.StyleVersion,
                        recipe.Roughness, seed, recipe.Extras);
                    return (line, made);
                }
            }
        }

        // Not regenerated: the present line, transformed; its recipe's guide
        // is transformed too, so a later resize can still regenerate it.
        BorderRecipe kept = new BorderRecipe(borderId, guide, recipe.StyleName, recipe.StyleVersion, recipe.Roughness,
            recipe.Seed, recipe.Extras);
        return (transformed, kept);
    }
}
