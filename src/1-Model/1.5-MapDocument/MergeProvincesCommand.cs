// MergeProvincesCommand.cs
//
// WHAT: the command "merge provinces": several selected provinces become
// one. The first keeps its ID and name; the others are absorbed one by one.
//
// WHY ONE COMMAND FOR SEVERAL MERGES: the user selects, say, four
// provinces and presses "Merge" once, so one "Undo" must bring all four
// back. MapEditor records everything one command touches as one undo step.
//
// Order: provinces that do not (yet) share a border with the growing
// province are tried again after the others, because absorbing a middle
// province can make a far one a neighbour. Those never reached are left
// alone, and the message says how many.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Merges provinces into the first one. Example:
/// <c>new MergeProvincesCommand("pv-a", new[] { "pv-b", "pv-c" })</c>.
/// </summary>
public sealed class MergeProvincesCommand : IMapCommand
{
    private readonly string keptId;
    private readonly List<string> absorbedIds;

    /// <summary>Prepares the command.</summary>
    /// <param name="keptId">The province that stays (keeps ID and name).</param>
    /// <param name="absorbedIds">The provinces to absorb, at least one, none equal to keptId.</param>
    /// <exception cref="ArgumentException">No province to absorb, or keptId among them.</exception>
    public MergeProvincesCommand(string keptId, IEnumerable<string> absorbedIds)
    {
        ArgumentNullException.ThrowIfNull(keptId);
        ArgumentNullException.ThrowIfNull(absorbedIds);
        this.keptId = keptId;
        this.absorbedIds = new List<string>();
        foreach (string id in absorbedIds)
        {
            if (id == keptId)
            {
                throw new ArgumentException("A province cannot absorb itself.", nameof(absorbedIds));
            }

            if (!this.absorbedIds.Contains(id))
            {
                this.absorbedIds.Add(id);
            }
        }

        if (this.absorbedIds.Count == 0)
        {
            throw new ArgumentException("Select at least two provinces to merge.", nameof(absorbedIds));
        }
    }

    /// <summary>The provinces that could not be merged in the last Apply (no shared border), or empty.</summary>
    public IReadOnlyList<string> NotMergedIds { get; private set; } = new List<string>();

    /// <inheritdoc/>
    public string Name
    {
        get { return "Merge provinces"; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (!map.HasProvince(keptId))
        {
            return "The province to keep no longer exists.";
        }

        List<string> waiting = new List<string>();
        foreach (string id in absorbedIds)
        {
            if (map.HasProvince(id))
            {
                waiting.Add(id);
            }
        }

        // Keep going round the waiting list while each round merges something.
        int merged = 0;
        bool progress = true;
        while (progress && waiting.Count > 0)
        {
            progress = false;
            for (int i = 0; i < waiting.Count; i++)
            {
                ProvinceChanges changes = map.MergeProvinces(keptId, waiting[i]);
                if (!changes.WasRefused)
                {
                    merged++;
                    waiting.RemoveAt(i);
                    i--;
                    progress = true;
                }
            }
        }

        NotMergedIds = waiting;
        if (merged == 0)
        {
            return "These provinces do not share a border, so they cannot be merged.";
        }

        return null;
    }
}
