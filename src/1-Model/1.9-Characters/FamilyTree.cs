// FamilyTree.cs
//
// WHAT: the result of FamilyTreeLayout: the boxes of a family tree (who,
// where, and why they are there) and the lines between them. Positions are
// in "slots": X counts box widths (0 is the person in the middle, negative
// is left), Row counts generations (0 is the person's generation, -1 the
// parents, 1 the children). The window turns slots into pixels.
//
// WHY SLOTS AND NOT PIXELS: the model knows nothing about the screen
// (subset 1.9 README). Slots keep the layout testable with plain numbers.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Why a person is in the tree.</summary>
public enum TreeRole
{
    /// <summary>The person the tree is drawn around.</summary>
    Focus,

    /// <summary>A parent, grandparent... (birth parents).</summary>
    Ancestor,

    /// <summary>An adoptive parent of the person in the middle.</summary>
    AdoptiveParent,

    /// <summary>A husband or wife of the person in the middle.</summary>
    Spouse,

    /// <summary>A brother or sister (half-siblings included).</summary>
    Sibling,

    /// <summary>A child, grandchild... (adopted children included).</summary>
    Descendant,
}

/// <summary>What a line between two boxes means.</summary>
public enum TreeLineKind
{
    /// <summary>Parent to child (a plain line).</summary>
    Birth,

    /// <summary>Adoptive parent to adopted child (a dashed line).</summary>
    Adoptive,

    /// <summary>Between two spouses.</summary>
    Marriage,
}

/// <summary>
/// One box of the tree. Example: <c>new TreeBox("ch-1", 0, 0, TreeRole.Focus)</c>.
/// </summary>
/// <param name="CharacterId">Who is in the box.</param>
/// <param name="X">Where across, in box widths (0 = the middle, can be a half).</param>
/// <param name="Row">Which generation: 0 = the person's, negative above (parents), positive below (children).</param>
/// <param name="Role">Why the person is in the tree.</param>
public sealed record TreeBox(string CharacterId, double X, int Row, TreeRole Role);

/// <summary>
/// One line of the tree. For Birth and Adoptive, From is the parent (above) and To the child.
/// </summary>
/// <param name="FromId">The parent (or the first spouse).</param>
/// <param name="ToId">The child (or the second spouse).</param>
/// <param name="Kind">What the line means.</param>
public sealed record TreeLine(string FromId, string ToId, TreeLineKind Kind);

/// <summary>A laid-out family tree (see the file header).</summary>
public sealed class FamilyTree
{
    /// <summary>Creates a tree from its parts (the lists are copied).</summary>
    /// <param name="boxes">The boxes; each character at most once.</param>
    /// <param name="lines">The lines between boxes.</param>
    /// <param name="cutShort">True when some people were left out because the tree reached its size limit.</param>
    public FamilyTree(IEnumerable<TreeBox> boxes, IEnumerable<TreeLine> lines, bool cutShort)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        ArgumentNullException.ThrowIfNull(lines);
        Boxes = new List<TreeBox>(boxes);
        Lines = new List<TreeLine>(lines);
        CutShort = cutShort;
    }

    /// <summary>The boxes, the person in the middle first.</summary>
    public IReadOnlyList<TreeBox> Boxes { get; }

    /// <summary>The lines.</summary>
    public IReadOnlyList<TreeLine> Lines { get; }

    /// <summary>True when the tree reached its size limit and some people were left out.</summary>
    public bool CutShort { get; }
}
