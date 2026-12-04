// HistoryEntry.cs
//
// WHAT: one step of the undo history: the command's name, the touched
// elements before and after, and the border recipes the command set aside.
//
// WHY: undo puts "Before" back, redo puts "After" back (ProvinceMap.RestoreStates).
// Only touched elements are kept, so a step is small whatever the map's size.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Model.MapDocument;

/// <summary>One undoable step (see the file header).</summary>
public sealed class HistoryEntry
{
    /// <summary>Creates a step.</summary>
    /// <param name="name">The command's name, for example "Draw line".</param>
    /// <param name="before">The touched elements before the command.</param>
    /// <param name="after">The same elements after it.</param>
    /// <param name="removedRecipes">Recipes of borders the command changed or removed (set aside, put back on undo).</param>
    public HistoryEntry(string name, ElementStates before, ElementStates after, IReadOnlyList<BorderRecipe> removedRecipes)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(removedRecipes);
        Name = name;
        Before = before;
        After = after;
        RemovedRecipes = new List<BorderRecipe>(removedRecipes);
    }

    /// <summary>The command's name.</summary>
    public string Name { get; }

    /// <summary>The touched elements before the command.</summary>
    public ElementStates Before { get; }

    /// <summary>The same elements after the command.</summary>
    public ElementStates After { get; }

    /// <summary>Recipes set aside because their border changed or disappeared.</summary>
    public IReadOnlyList<BorderRecipe> RemovedRecipes { get; }
}
