// IslandPlan.cs
//
// WHAT: the result of planning islands (IslandPlanner.cs): the outline of
// each island that will be added, and how many wished islands had to be
// left out because they would have crossed or swallowed existing borders.
//
// WHY A SEPARATE PLAN: the window draws the plan as a preview, and only
// "Apply" turns it into a command (AddIslandsCommand), exactly like the
// split tool (1.6). Nothing on the map changes while planning.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Islands;

/// <summary>Planned islands, ready to preview or add. Made by <see cref="IslandPlanner.Plan"/>.</summary>
public sealed class IslandPlan
{
    /// <summary>Makes a plan (used by the planner and by tests).</summary>
    /// <param name="outlines">The closed outline of each island, clockwise on screen, main island first.</param>
    /// <param name="provinceCounts">How many provinces each island gets (1 = it stays one province), same order.</param>
    /// <param name="leftOut">How many wished islands were left out.</param>
    /// <param name="settings">The settings used.</param>
    /// <param name="snapDistance">The pen's snap distance at the zoom of the plan, above 0.</param>
    public IslandPlan(IReadOnlyList<IReadOnlyList<Position>> outlines, IReadOnlyList<int> provinceCounts, int leftOut, IslandSettings settings, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        ArgumentNullException.ThrowIfNull(provinceCounts);
        ArgumentNullException.ThrowIfNull(settings);
        if (outlines.Count != provinceCounts.Count)
        {
            throw new ArgumentException("Each island needs its number of provinces.", nameof(provinceCounts));
        }

        Outlines = outlines;
        ProvinceCounts = provinceCounts;
        LeftOut = leftOut;
        Settings = settings;
        SnapDistance = snapDistance;
    }

    /// <summary>The outline of each island (closed: the last position equals the first), main island first.</summary>
    public IReadOnlyList<IReadOnlyList<Position>> Outlines { get; }

    /// <summary>How many provinces each island gets, in the order of <see cref="Outlines"/>.</summary>
    public IReadOnlyList<int> ProvinceCounts { get; }

    /// <summary>How many wished islands were left out (they would have crossed or swallowed existing borders).</summary>
    public int LeftOut { get; }

    /// <summary>The settings the plan was made with.</summary>
    public IslandSettings Settings { get; }

    /// <summary>The pen's snap distance, in map units, used when the coasts are drawn.</summary>
    public double SnapDistance { get; }

    /// <summary>
    /// The random draw of one island's coast style: each island its own, so
    /// the islands of a group do not share the same bays. The preview and
    /// the command both use it, so they show the same coasts.
    /// </summary>
    /// <param name="island">The island's place in <see cref="Outlines"/>, from 0.</param>
    /// <returns>A seed. Example: island 0 with settings seed 5 gives 85.</returns>
    public int CoastSeed(int island)
    {
        return unchecked(Settings.Seed * 17 + island);
    }
}
