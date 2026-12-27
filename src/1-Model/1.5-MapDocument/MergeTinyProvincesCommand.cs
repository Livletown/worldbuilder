// MergeTinyProvincesCommand.cs
//
// WHAT: the command "merge tiny provinces" (0.81.0): each of the given
// provinces is merged with one of its neighbours, all in one undo step.
// TinyProvinces.cs finds them; TinyProvinceMerge.cs chooses the neighbours.
//
// WHICH PROVINCE REMAINS: the largest of those that join keeps its ID, its
// name and its values (BorderEraser.cs in 1.1), so the tiny ones disappear.
//
// WHY A FEATURE COMMAND, although no river changes: the choice of the
// neighbour needs to know where the rivers run, and only a feature command
// (IFeatureCommand.cs) is given them.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Merges small provinces with their neighbours. Example:
/// <c>editor.Execute(new MergeTinyProvincesCommand(TinyProvinces.Find(editor.Map, 2)))</c>.
/// </summary>
public sealed class MergeTinyProvincesCommand : IFeatureCommand
{
    /// <summary>The name of every such command, as the undo list shows it.</summary>
    public const string CommandName = "Merge tiny provinces";

    private readonly List<string> provinceIds;

    /// <summary>Prepares the command.</summary>
    /// <param name="provinceIds">The provinces to merge away, at least one. Those that no longer exist are skipped.</param>
    /// <exception cref="ArgumentException">When the list is empty.</exception>
    public MergeTinyProvincesCommand(IEnumerable<string> provinceIds)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        this.provinceIds = new List<string>(new HashSet<string>(provinceIds, StringComparer.Ordinal));
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province to merge.", nameof(provinceIds));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return CommandName; }
    }

    /// <summary>After Apply: how many provinces the map has less.</summary>
    public int MergedCount { get; private set; }

    /// <summary>After Apply: how many of the given provinces touch no other province, and so stay.</summary>
    public int AloneCount { get; private set; }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(map);
        MergedCount = 0;
        List<string> existing = provinceIds.FindAll(map.HasProvince);
        TinyProvinces.SortBySize(map, existing);
        TinyProvinceMerge merge = new TinyProvinceMerge(map, features, existing);
        AloneCount = merge.WithoutNeighbour.Count;
        if (existing.Count == 0)
        {
            return FeatureEdit.Refused("None of these provinces exists any more.");
        }

        if (merge.BordersToErase.Count == 0)
        {
            return FeatureEdit.Refused("None of these provinces touches another one.");
        }

        int before = map.ProvinceCount;
        ProvinceChanges changes = map.EraseBorders(merge.BordersToErase);
        if (changes.WasRefused)
        {
            return FeatureEdit.Refused(changes.RefusalReason!);
        }

        MergedCount = before - map.ProvinceCount;
        return FeatureEdit.Done(features);
    }
}
