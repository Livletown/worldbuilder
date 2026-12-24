// SubstateLook.cs
//
// WHAT: the user's choices for writing SUBSTATES on the map (format 1.28,
// 0.50.0): whether the names of vassals and other lower states are written
// over the map while the provinces keep the colour of the state above them,
// which lower states (the next level down, or the lowest ones), and which
// state attributes are written under each name. Example: France is all blue,
// and "Burgundy" with "Monarchy" under it is written over its part.
//
// WHY: the project owner's request (24 December 2026): "still see the names
// of a vassal or other substates as well as their attributes in different
// map mode even though keeping the colour of the top state".
//
// WHY A RECORD OF ITS OWN INSIDE MapLook: the window can replace these
// choices alone, for a reader in view mode, without touching the map's look.
// Which state is written where is decided in subset 1.9 (SubstateNames.cs).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Labels;

/// <summary>Which lower states are written over the colour of the state shown.</summary>
public enum SubstateDepth
{
    /// <summary>The states directly under the state shown (the default).</summary>
    NextLevel,

    /// <summary>The lowest states: each province's own state.</summary>
    Lowest,
}

/// <summary>How substates are written on the map (see the file header).</summary>
public sealed record SubstateLook
{
    /// <summary>The choices of a new map: substates are not written.</summary>
    public static readonly SubstateLook Default = new SubstateLook();

    /// <summary>True to write the substates' names.</summary>
    public bool Shown { get; init; }

    /// <summary>Which lower states are written.</summary>
    public SubstateDepth Depth { get; init; } = SubstateDepth.NextLevel;

    /// <summary>
    /// The IDs of the state attributes written under each name, in no
    /// particular order: they are written in the order of the attributes
    /// themselves. An ID of an attribute that is gone is simply skipped.
    /// </summary>
    public IReadOnlyList<string> Attributes { get; init; } = new List<string>();

    /// <summary>True when an attribute is written under the names.</summary>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <returns>True when its ID is in <see cref="Attributes"/>.</returns>
    public bool Writes(string attributeId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        foreach (string id in Attributes)
        {
            if (string.Equals(id, attributeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The same choices with an attribute added or taken out. Example: <c>look.WithAttribute("at-system", true)</c>.</summary>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <param name="written">True to write it, false to leave it out.</param>
    /// <returns>The new choices (this object when nothing changes).</returns>
    public SubstateLook WithAttribute(string attributeId, bool written)
    {
        if (Writes(attributeId) == written)
        {
            return this;
        }

        List<string> ids = new List<string>();
        foreach (string id in Attributes)
        {
            if (!string.Equals(id, attributeId, StringComparison.Ordinal))
            {
                ids.Add(id);
            }
        }

        if (written)
        {
            ids.Add(attributeId);
        }

        return this with { Attributes = ids };
    }

    /// <summary>True when two sets of choices are the same (the attributes compared one by one, in order).</summary>
    /// <param name="other">The other choices.</param>
    /// <returns>True when equal.</returns>
    public bool SameAs(SubstateLook other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Shown != other.Shown || Depth != other.Depth || Attributes.Count != other.Attributes.Count)
        {
            return false;
        }

        for (int i = 0; i < Attributes.Count; i++)
        {
            if (!string.Equals(Attributes[i], other.Attributes[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
