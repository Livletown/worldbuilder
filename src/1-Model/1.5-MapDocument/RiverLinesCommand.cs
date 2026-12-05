// RiverLinesCommand.cs
//
// WHAT: the command that gives one or more rivers a new line (after
// 0.15.0, the project owner's requests "editing rivers" and "moving
// rivers"): the Edit shape tool moves, adds or deletes a river's nodes,
// and the Select tool moves rivers. Each river's old shape change (a cut
// along it, or its water channel) is taken back first, the river gets its
// new line, then its effects are made again along the new line, exactly
// as ChangeRiverEffectsCommand does (RiverShaper.cs). One undo step.
//
// WHY THE NEW LINES ARE GIVEN READY: the tool already knows them (the
// moved nodes, or the route the style made again with
// BorderRestyler.FromGuide); the command only has to put them on the map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A river's new line and its recipe (null when the line is exact).</summary>
/// <param name="Line">The new final line, at least 2 positions.</param>
/// <param name="Recipe">Its recipe, whose BorderId is the river's ID, or null.</param>
public sealed record RiverLine(IReadOnlyList<Position> Line, BorderRecipe? Recipe);

/// <summary>
/// Gives rivers new lines. Example:
/// <c>editor.Execute(new RiverLinesCommand("Edit river", lines, 2.0))</c>.
/// </summary>
public sealed class RiverLinesCommand : IFeatureCommand
{
    private readonly string name;
    private readonly Dictionary<string, RiverLine> newLines;
    private readonly double snapDistance;

    /// <summary>Prepares the command.</summary>
    /// <param name="name">The name shown in the history, for example "Edit river" or "Move river".</param>
    /// <param name="newLines">River ID -> its new line, at least one.</param>
    /// <param name="snapDistance">The pen's snap distance in map units, above 0 (for a river that cuts provinces).</param>
    /// <exception cref="ArgumentException">No river, a line of fewer than 2 positions, or a recipe of another ID.</exception>
    public RiverLinesCommand(string name, IReadOnlyDictionary<string, RiverLine> newLines, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(newLines);
        RiverCommandRules.CheckSnapDistance(snapDistance);
        if (newLines.Count == 0)
        {
            throw new ArgumentException("Give at least one river.", nameof(newLines));
        }

        foreach (KeyValuePair<string, RiverLine> entry in newLines)
        {
            if (entry.Value.Line.Count < 2 || (entry.Value.Recipe != null && entry.Value.Recipe.BorderId != entry.Key))
            {
                throw new ArgumentException("Each river needs at least 2 positions and a recipe with its own ID.", nameof(newLines));
            }
        }

        this.name = name;
        this.newLines = new Dictionary<string, RiverLine>(newLines, StringComparer.Ordinal);
        this.snapDistance = snapDistance;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return name; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(map);
        List<string> ids = new List<string>(newLines.Keys);
        ids.Sort(string.CompareOrdinal);

        // 1. Every old shape change is taken back first, so a river's new
        //    cut never meets the old cut of another river being changed.
        foreach (string id in ids)
        {
            River? river = features.FindRiver(id);
            if (river == null)
            {
                return FeatureEdit.Refused("A river being changed no longer exists.");
            }

            string? refusal = RiverShaper.Unshape(map, river);
            if (refusal != null)
            {
                return FeatureEdit.Refused(RiverCommandRules.Capitalised(refusal));
            }
        }

        // 2. Each river gets its new line, and its effects are made again.
        MapFeatures result = features;
        foreach (string id in ids)
        {
            River moved = features.FindRiver(id)!.WithLine(newLines[id].Line, newLines[id].Recipe);
            string? refusal = RiverShaper.Shape(map, moved, snapDistance, out River shaped);
            if (refusal != null)
            {
                return FeatureEdit.Refused(RiverCommandRules.Capitalised(refusal));
            }

            result = result.WithRiver(shaped);
        }

        return FeatureEdit.Done(result);
    }
}
