// AddIslandsCommandRecipes.cs
//
// WHAT: the part of AddIslandsCommand ("partial class") that keeps the
// recipes of the borders it made (decision 8b): whole coasts keep theirs;
// a coast cut by the island's inland borders gives each piece its part
// (RecipePieces.cs, subset 1.5).
//
// WHY A SEPARATE FILE: AddIslandsCommand.cs stays under the 300-line limit.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Islands;

/// <summary>The recipes of the islands' borders (see the file header).</summary>
public sealed partial class AddIslandsCommand
{
    // Keeps the recipes, with the line each border had when it was made.
    private void AddRecipes(ProvinceMap map, IReadOnlyList<BorderRecipe> recipes)
    {
        foreach (BorderRecipe recipe in recipes)
        {
            madeRecipes.Add(recipe);
            recipeLines[recipe.BorderId] = map.FullLine(map.GetBorder(recipe.BorderId));
        }
    }

    // A recipe whose border a later line cut or changed (a coast is cut
    // where the island's inland borders meet it) would rebuild the whole
    // coast, not the piece that is left: it is replaced by one recipe per
    // piece (RecipePieces.cs), found among the new provinces' borders.
    private void KeepWholeRecipes(ProvinceMap map)
    {
        List<(BorderRecipe Recipe, List<Position> Line)> cut = new List<(BorderRecipe Recipe, List<Position> Line)>();
        foreach (BorderRecipe recipe in madeRecipes)
        {
            if (!map.HasBorder(recipe.BorderId) || !SameLine(map.FullLine(map.GetBorder(recipe.BorderId)), recipeLines[recipe.BorderId]))
            {
                cut.Add((recipe, recipeLines[recipe.BorderId]));
            }
        }

        if (cut.Count == 0)
        {
            return;
        }

        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        madeRecipes.RemoveAll(recipe => cut.Exists(entry => ReferenceEquals(entry.Recipe, recipe)));
        foreach (BorderRecipe recipe in madeRecipes)
        {
            kept.Add(recipe.BorderId);
        }

        RecipePieceIndex index = new RecipePieceIndex(cut);
        foreach (string provinceId in MadeProvinceIds)
        {
            foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    BorderRecipe? piece = kept.Add(step.BorderId)
                        ? index.FindEitherWay(step.BorderId, map.FullLine(map.GetBorder(step.BorderId)))
                        : null;
                    if (piece != null)
                    {
                        madeRecipes.Add(piece);
                    }
                }
            }
        }
    }

    private static bool SameLine(List<Position> first, List<Position> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (first[i] != second[i])
            {
                return false;
            }
        }

        return true;
    }
}
