// MapEditorRecipes.cs
//
// WHAT: another part of the MapEditor class ("partial class": one class
// written in several files): the border recipes (how a border was made
// from a rough line, step 5): finding one, keeping those a command made,
// giving pieces of a cut styled border their part of its recipe
// (RecipePieces.cs), and setting aside those of borders a command changed
// or removed.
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
    /// <returns>The recipe, or null when the border has none (drawn exactly, edited node by node, or too short).</returns>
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

    // Gives a recipe to every piece of a styled border that the command cut
    // (RecipePieces.cs explains why: without it, the Scale tool stretches
    // the details of most borders). Runs after KeepMadeRecipes, so a recipe
    // a command made itself always wins; only borders without any recipe
    // get a piece recipe.
    private List<BorderRecipe> KeepPieceRecipes(ElementStates before, ElementStates after, List<BorderRecipe> setAside)
    {
        List<BorderRecipe> kept = new List<BorderRecipe>();
        List<(BorderRecipe Recipe, List<Position> Line)> wholes = new List<(BorderRecipe Recipe, List<Position> Line)>();
        foreach (BorderRecipe whole in setAside)
        {
            List<Position>? wholeLine = LineBefore(before, whole.BorderId);
            if (wholeLine != null)
            {
                wholes.Add((whole, wholeLine));
            }
        }

        RecipePieceIndex index = new RecipePieceIndex(wholes);
        if (index.IsEmpty)
        {
            return kept;
        }

        foreach (KeyValuePair<string, Border?> entry in after.Borders)
        {
            if (entry.Value == null || recipes.ContainsKey(entry.Key) || !Map.HasBorder(entry.Key))
            {
                continue;
            }

            BorderRecipe? pieceRecipe = index.Find(entry.Key, Map.FullLine(Map.GetBorder(entry.Key)));
            if (pieceRecipe != null)
            {
                recipes[entry.Key] = pieceRecipe;
                kept.Add(pieceRecipe);
            }
        }

        return kept;
    }

    // A border's whole line as it was before the command, or null when one
    // of its junctions can no longer be found.
    private List<Position>? LineBefore(ElementStates before, string borderId)
    {
        if (!before.Borders.TryGetValue(borderId, out Border? border) || border == null)
        {
            return null;
        }

        Position? start = PointBefore(before, border.StartPointId);
        Position? end = PointBefore(before, border.EndPointId);
        if (start == null || end == null)
        {
            return null;
        }

        List<Position> line = new List<Position> { start.Value };
        line.AddRange(border.InnerLine);
        line.Add(end.Value);
        return line;
    }

    // A junction's position before the command: from the recorded states
    // when the command touched it, otherwise from the map (untouched).
    private Position? PointBefore(ElementStates before, string pointId)
    {
        if (before.Points.TryGetValue(pointId, out MapPoint? point))
        {
            return point?.Position;
        }

        return Map.HasPoint(pointId) ? Map.GetPoint(pointId).Position : null;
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
