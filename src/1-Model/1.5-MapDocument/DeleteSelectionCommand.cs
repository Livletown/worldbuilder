// DeleteSelectionCommand.cs
//
// WHAT: the command "delete everything selected": provinces, lone lines
// (borders with no province on either side), rivers and cities, all in ONE
// undo step. The Select tool runs it for the Delete key, and the Eraser's
// Rectangle and Lasso modes run it for everything inside the area.
//
// WHY ONE COMMAND: the project owner asked for an easy way to erase many
// provinces and lone lines at once, "and don't forget cities and rivers".
// Clearing a corner of the map is one gesture for the user, so one Undo
// must bring everything back. A feature command (IFeatureCommand.cs) is
// the one kind that may change shapes AND rivers and cities together.
//
// ORDER OF THE WORK, and why:
//   1. rivers with a water CHANNEL: they give their land back first
//      (RiverShaper.Unshape), while the provinces around them still stand,
//      exactly as DeleteRiverCommand does;
//   2. provinces: their area becomes empty space (ProvinceMap.DeleteProvinces);
//      borders only they used go with them;
//   3. lone lines: erased (ProvinceMap.EraseBorders). Only borders that are
//      STILL lone at that moment are erased, so a border that became a
//      province's border in the meantime is never touched;
//   4. rivers that SPLIT provinces: taken back only now, and only where
//      they still run between two provinces (RiverShaper.UnsplitBetweenProvinces).
//      Taking one back joins the two halves it cut, and the larger half
//      keeps its ID; done before step 2, a selected half could vanish into
//      (or swallow) the half the user did not select (found by the review).
//      Where a selected half is gone, the river's border is now a coast
//      of the other half, and stays;
//   5. cities: taken out of the list.
// IDs that no longer exist are skipped, so a selection that is a little
// out of date never fails the whole command; only "nothing at all exists
// any more" is refused. A river whose shape cannot be taken back (the land
// round it was edited since) still goes; its water or its border stays,
// and KeptShape says why, for the status line.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Deletes provinces, lone lines, rivers and cities in one undo step.
/// Example: <c>editor.Execute(new DeleteSelectionCommand(new[] { "pv-a" }, new[] { "bd-7" }, new string[0], new[] { "ct-2" }))</c>.
/// </summary>
public sealed class DeleteSelectionCommand : IFeatureCommand
{
    private readonly List<string> provinceIds;
    private readonly List<string> loneBorderIds;
    private readonly List<string> riverIds;
    private readonly List<string> cityIds;

    /// <summary>Prepares the command. Any of the lists may be empty, but not all four.</summary>
    /// <param name="provinceIds">Provinces to delete.</param>
    /// <param name="loneBorderIds">Lone lines (borders with no province on either side) to erase.</param>
    /// <param name="riverIds">Rivers to delete.</param>
    /// <param name="cityIds">Cities to delete.</param>
    /// <exception cref="ArgumentException">When all four lists are empty.</exception>
    public DeleteSelectionCommand(IEnumerable<string> provinceIds, IEnumerable<string> loneBorderIds,
        IEnumerable<string> riverIds, IEnumerable<string> cityIds)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(loneBorderIds);
        ArgumentNullException.ThrowIfNull(riverIds);
        ArgumentNullException.ThrowIfNull(cityIds);
        this.provinceIds = new List<string>(provinceIds);
        this.loneBorderIds = new List<string>(loneBorderIds);
        this.riverIds = new List<string>(riverIds);
        this.cityIds = new List<string>(cityIds);
        if (this.provinceIds.Count + this.loneBorderIds.Count + this.riverIds.Count + this.cityIds.Count == 0)
        {
            throw new ArgumentException("Give at least one thing to delete.");
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Delete selection"; }
    }

    /// <summary>
    /// After Apply: why a deleted river's water channel or split border had
    /// to stay (the land round it was edited since), or null. The tool adds
    /// it to the status line, as for DeleteRiverCommand's LeftWater.
    /// </summary>
    public string? KeptShape { get; private set; }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(map);
        KeptShape = null;
        bool anything = false;
        MapFeatures result = DeleteRivers(features, map, RiverShaping.Channel, ref anything);

        // Provinces.
        List<string> existing = provinceIds.FindAll(map.HasProvince);
        if (existing.Count > 0)
        {
            ProvinceChanges changes = map.DeleteProvinces(existing);
            if (changes.WasRefused)
            {
                return FeatureEdit.Refused(changes.RefusalReason!);
            }

            anything = true;
        }

        // Lone lines that are still lone now.
        HashSet<string> stillLone = new HashSet<string>(map.FindLoneBorderIds(), StringComparer.Ordinal);
        List<string> lines = loneBorderIds.FindAll(stillLone.Contains);
        if (lines.Count > 0)
        {
            ProvinceChanges changes = map.EraseBorders(lines);
            if (changes.WasRefused)
            {
                return FeatureEdit.Refused(changes.RefusalReason!);
            }

            anything = true;
        }

        // The other rivers (Split and None), then the cities.
        result = DeleteRivers(result, map, null, ref anything);
        foreach (string cityId in cityIds)
        {
            if (result.FindCity(cityId) != null)
            {
                result = result.WithoutCity(cityId);
                anything = true;
            }
        }

        return anything ? FeatureEdit.Done(result) : FeatureEdit.Refused("None of the selected things exists any more.");
    }

    // Deletes the selected rivers with the given shaping (null: every one
    // still there), taking their shape back first when it can be.
    private MapFeatures DeleteRivers(MapFeatures features, ProvinceMap map, RiverShaping? only, ref bool anything)
    {
        MapFeatures result = features;
        foreach (string riverId in riverIds)
        {
            River? river = result.FindRiver(riverId);
            if (river == null || (only != null && river.Effects.Shaping != only))
            {
                continue;
            }

            // A refusal changes nothing (Unshape puts back what it touched),
            // so the water or the border simply stays where it is.
            string? refusal = river.Effects.Shaping == RiverShaping.Split
                ? RiverShaper.UnsplitBetweenProvinces(map, river)
                : RiverShaper.Unshape(map, river);
            if (refusal != null)
            {
                KeptShape = RiverCommandRules.Capitalised(refusal);
            }

            result = result.WithoutRiver(riverId);
            anything = true;
        }

        return result;
    }
}
