// MapEditorRecipes.cs
//
// WHAT: another part of the MapEditor class ("partial class": one class
// written in several files): the border recipes (how a border was made
// from a rough line, step 5): finding one, keeping those a command made,
// and setting aside those of borders a command changed or removed.
//
// WHY A SEPARATE FILE: MapEditor.cs stays under the 300-line limit.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Border recipes of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>Finds the recipe of a border (how its line was generated).</summary>
    /// <param name="borderId">The border's ID.</param>
    /// <returns>The recipe, or null when the border has none (drawn exactly, or cut by a later line).</returns>
    public BorderRecipe? FindRecipe(string borderId)
    {
        ArgumentNullException.ThrowIfNull(borderId);
        return recipes.TryGetValue(borderId, out BorderRecipe? recipe) ? recipe : null;
    }

    // Stores the recipes a command made, for borders that exist now. A
    // recipe it replaces is added to the set-aside list, so undo puts it
    // back (step 10e: a styled border made again with the same inner line
    // counts as unchanged, so its old recipe was not set aside before).
    private List<BorderRecipe> KeepMadeRecipes(IMapCommand? command, List<BorderRecipe> setAside)
    {
        List<BorderRecipe> kept = new List<BorderRecipe>();
        if (command is IMakesRecipes maker)
        {
            foreach (BorderRecipe recipe in maker.MadeRecipes)
            {
                if (Map.HasBorder(recipe.BorderId))
                {
                    if (recipes.TryGetValue(recipe.BorderId, out BorderRecipe? replaced))
                    {
                        setAside.Add(replaced);
                    }

                    recipes[recipe.BorderId] = recipe;
                    kept.Add(recipe);
                }
            }
        }

        return kept;
    }

    // Takes out the recipes of borders that the command changed or removed.
    private List<BorderRecipe> SetAsideRecipes(ElementStates before, ElementStates after)
    {
        List<BorderRecipe> setAside = new List<BorderRecipe>();
        foreach (KeyValuePair<string, Border?> entry in before.Borders)
        {
            Border? now = after.Borders[entry.Key];
            bool same = entry.Value != null && now != null && ElementStates.SameBorder(entry.Value, now);
            if (!same && recipes.TryGetValue(entry.Key, out BorderRecipe? recipe))
            {
                setAside.Add(recipe);
                recipes.Remove(entry.Key);
            }
        }

        return setAside;
    }
}
