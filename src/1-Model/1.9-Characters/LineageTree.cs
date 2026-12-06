// LineageTree.cs
//
// WHAT: the result of LineageTreeLayout, the "house view" (spec 4): one box
// per lineage (which one, where, and why it is there) and the lines from
// older lineages down to younger ones. Positions are in "slots", as in
// FamilyTree.cs: X counts box widths, Row counts steps of descent (0 is the
// lineage in the middle, negative above, positive below). The window turns
// slots into pixels.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Why a lineage is in the house view.</summary>
public enum LineageRole
{
    /// <summary>The lineage the view is drawn around.</summary>
    Focus,

    /// <summary>An older lineage it comes from (at any depth).</summary>
    Older,

    /// <summary>A younger lineage that comes from it (a branch, at any depth).</summary>
    Younger,

    /// <summary>The other older lineage of a younger house born of two lineages.</summary>
    Partner,
}

/// <summary>One box of the house view. Example: <c>new LineageBox("ln-1", 0, 0, LineageRole.Focus)</c>.</summary>
/// <param name="LineageId">Which lineage is in the box.</param>
/// <param name="X">Where across, in box widths (can be a half).</param>
/// <param name="Row">Which step of descent: 0 = the middle lineage's, negative above, positive below.</param>
/// <param name="Role">Why the lineage is in the view.</param>
public sealed record LineageBox(string LineageId, double X, int Row, LineageRole Role);

/// <summary>One line of the house view, from an older lineage (above) to a younger one (below).</summary>
/// <param name="OlderId">The older lineage.</param>
/// <param name="YoungerId">The younger lineage.</param>
/// <param name="FromTwo">True when the younger lineage comes from two older ones (drawn differently).</param>
public sealed record LineageLine(string OlderId, string YoungerId, bool FromTwo);

/// <summary>A laid-out house view (see the file header).</summary>
public sealed class LineageTree
{
    /// <summary>An empty view (no lineage).</summary>
    public static readonly LineageTree Empty = new LineageTree(new List<LineageBox>(), new List<LineageLine>(), false);

    /// <summary>Creates a view from its parts (the lists are copied).</summary>
    /// <param name="boxes">The boxes, the middle lineage first; each lineage at most once.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="cutShort">True when some lineages were left out because the view reached its size limit.</param>
    public LineageTree(IEnumerable<LineageBox> boxes, IEnumerable<LineageLine> lines, bool cutShort)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        ArgumentNullException.ThrowIfNull(lines);
        Boxes = new List<LineageBox>(boxes);
        Lines = new List<LineageLine>(lines);
        CutShort = cutShort;
    }

    /// <summary>The boxes, the middle lineage first.</summary>
    public IReadOnlyList<LineageBox> Boxes { get; }

    /// <summary>The lines.</summary>
    public IReadOnlyList<LineageLine> Lines { get; }

    /// <summary>True when the view reached its size limit and some lineages were left out.</summary>
    public bool CutShort { get; }
}
