// IMakesRecipes.cs
//
// WHAT: an extra promise a command can make: "after Apply, here are the
// recipes of the borders I generated".
//
// WHY: decision 8b: a generated border keeps its recipe (guide, style,
// roughness, seed) so it can be adjusted later. Commands change only the
// ProvinceMap (1.1), which knows nothing of recipes, so MapEditor collects
// them here and keeps them in the undo step (removed on undo, back on redo).

using System.Collections.Generic;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A command that generates borders from recipes (see the file header).</summary>
public interface IMakesRecipes
{
    /// <summary>The recipes made by the last Apply (empty before it, or when none could be kept).</summary>
    IReadOnlyList<BorderRecipe> MadeRecipes { get; }
}
