// PlacedRecipes.cs
//
// WHAT: gives the borders of provinces that were just placed (moved,
// resized, turned, or pasted) the recipes of the styled lines they come
// from: a whole line, a piece of one, or pieces of several joined end to
// end (RecipePieceIndex, RecipePieceIndexJoins.cs).
//
// WHY: a styled border must keep its style through every edit (the project
// owner's rule, 0.17.2). Placing draws each outline again, so its borders
// are new borders: without this, they would lose their recipes, and the
// next resize could only stretch their details. Shared by
// TransformProvincesCommand and PasteProvincesCommand.
//
// Known limit: a style that puts land on one side (fjords) puts its bays
// on the other side when a border running the other way round is
// generated again; still far better than stretching.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Recipes for the borders of placed provinces (see the file header).</summary>
public static class PlacedRecipes
{
    /// <summary>
    /// The recipes of the borders of some provinces, found among styled
    /// lines. Example: after pasting a styled island, its coast gets the
    /// recipe of the copied coast, moved with it.
    /// </summary>
    /// <param name="map">The map, after placing.</param>
    /// <param name="provinceIds">The placed provinces (IDs no longer on the map are skipped).</param>
    /// <param name="styledLines">Each styled line at its new place, with its recipe (guide at the new place too).</param>
    /// <param name="tolerance">How far, in map units, a placed border may be from its styled line (fitting).</param>
    /// <returns>One recipe per border found, each border once.</returns>
    public static List<BorderRecipe> For(ProvinceMap map, IEnumerable<string> provinceIds,
        IEnumerable<(BorderRecipe Recipe, List<Position> Line)> styledLines, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(styledLines);
        List<BorderRecipe> made = new List<BorderRecipe>();
        RecipePieceIndex index = new RecipePieceIndex(styledLines, tolerance);
        if (index.IsEmpty)
        {
            return made;
        }

        HashSet<string> done = new HashSet<string>(StringComparer.Ordinal);
        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId))
            {
                continue;
            }

            foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    if (!done.Add(step.BorderId))
                    {
                        continue;
                    }

                    BorderRecipe? recipe = index.FindEitherWay(step.BorderId, map.FullLine(map.GetBorder(step.BorderId)));
                    if (recipe != null)
                    {
                        made.Add(recipe);
                    }
                }
            }
        }

        return made;
    }
}
