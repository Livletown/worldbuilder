// FreezeRoutesCommand.cs
//
// WHAT: the command "Freeze routes": each chosen styled border gets a new
// route (the guide its style works from, BorderRecipe.Guide) that is
// exactly its line as it is now. The line itself does not move; its style,
// roughness and seed stay. Borders without a route (drawn exactly, or
// edited node by node) are left alone.
//
// WHY: the project owner's request after 0.18.0. A styled border's route is
// the rough line once drawn; after the border was reshaped, re-styled or
// cut, the route can be far from what is on screen, and editing the route
// (Edit shape, "Edit routes") then jumps back to an old shape. Freezing
// makes what is seen the new starting point.
//
// HOW: a map command only changes shapes (IMapCommand), and recipes are
// kept by MapEditor; like the drawing commands, this one hands its new
// recipes over through IMakesRecipes. It changes no shape, so MapEditor
// accepts it as a step because it made recipes (MapEditor.Run).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Gives styled borders a route that is exactly their present line (see the file header).
/// Example: <c>editor.Execute(new FreezeRoutesCommand(borderIds, editor.FindRecipe))</c>.
/// </summary>
public sealed class FreezeRoutesCommand : IMapCommand, IMakesRecipes
{
    private readonly List<string> borderIds;
    private readonly Func<string, BorderRecipe?> recipeOf;
    private readonly List<BorderRecipe> made = new List<BorderRecipe>();

    /// <summary>Prepares the command.</summary>
    /// <param name="borderIds">The borders to freeze; those without a route are skipped.</param>
    /// <param name="recipeOf">Finds a border's recipe as it is now (MapEditor.FindRecipe).</param>
    public FreezeRoutesCommand(IEnumerable<string> borderIds, Func<string, BorderRecipe?> recipeOf)
    {
        ArgumentNullException.ThrowIfNull(borderIds);
        ArgumentNullException.ThrowIfNull(recipeOf);
        this.borderIds = new List<string>(borderIds);
        this.recipeOf = recipeOf;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Freeze routes"; }
    }

    /// <inheritdoc/>
    public IReadOnlyList<BorderRecipe> MadeRecipes
    {
        get { return made; }
    }

    /// <summary>How many borders got a new route in the last Apply.</summary>
    public int FrozenCount
    {
        get { return made.Count; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        made.Clear();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string borderId in borderIds)
        {
            BorderRecipe? old = map.HasBorder(borderId) && seen.Add(borderId) ? recipeOf(borderId) : null;
            if (old == null)
            {
                continue;
            }

            List<Position> line = map.FullLine(map.GetBorder(borderId));
            if (SameLine(old.Guide, line))
            {
                continue;  // already frozen: nothing to change
            }

            made.Add(new BorderRecipe(borderId, line, old.StyleName, old.StyleVersion, old.Roughness, old.Seed, old.Extras));
        }

        return made.Count == 0 ? "No route to freeze: these borders have none, or theirs is already their line." : null;
    }

    private static bool SameLine(IReadOnlyList<Position> first, List<Position> second)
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
