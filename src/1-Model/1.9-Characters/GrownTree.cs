// GrownTree.cs
//
// WHAT: what FamilyTreeGrowth.Build gives: the boxes and lines of the tree,
// and for each person shown how many direct relatives are still hidden (the
// window then offers "+") and how many people were reached through them (the
// window then offers "−").

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>A family tree after its growth (see the file header).</summary>
public sealed class GrownTree
{
    private readonly Dictionary<string, int> hidden;
    private readonly Dictionary<string, int> through;

    /// <summary>Creates the result.</summary>
    /// <param name="tree">The boxes and lines.</param>
    /// <param name="hidden">Person shown to the number of their direct relatives not shown.</param>
    /// <param name="through">Person shown to the number of people reached through them.</param>
    public GrownTree(FamilyTree tree, Dictionary<string, int> hidden, Dictionary<string, int> through)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(hidden);
        ArgumentNullException.ThrowIfNull(through);
        Tree = tree;
        this.hidden = hidden;
        this.through = through;
    }

    /// <summary>A tree with nobody.</summary>
    public static GrownTree Empty { get; } = new GrownTree(
        new FamilyTree(new List<TreeBox>(), new List<TreeLine>(), false), new Dictionary<string, int>(), new Dictionary<string, int>());

    /// <summary>The boxes and lines.</summary>
    public FamilyTree Tree { get; }

    /// <summary>True when a person has a box in the tree.</summary>
    /// <param name="characterId">The person.</param>
    /// <returns>True or false.</returns>
    public bool Shows(string characterId)
    {
        return hidden.ContainsKey(characterId);
    }

    /// <summary>How many direct relatives of a person are not shown.</summary>
    /// <param name="characterId">The person.</param>
    /// <returns>The number; 0 when all are shown (or the person is not).</returns>
    public int HiddenRelatives(string characterId)
    {
        return hidden.GetValueOrDefault(characterId);
    }

    /// <summary>How many people folding a person would hide.</summary>
    /// <param name="characterId">The person.</param>
    /// <returns>The number; 0 when nobody was reached through them.</returns>
    public int ReachedThrough(string characterId)
    {
        return through.GetValueOrDefault(characterId);
    }
}
