// VoterRuleEditing.cs
//
// WHAT: what the user does with the blocks of "who can vote": put one in,
// drag it elsewhere, change it, take it out; and drop the blocks of a trait or
// value that was removed. Each gives a new tree; the old one stays as it was
// (for undo).
//
// HOW MOVING WORKS: the tree is written again from top to bottom, once. The
// moved block is left out where it was, and written where it is dropped. Doing
// both in one pass avoids a classic mistake: after taking the block out, the
// numbers of the places below it would no longer be right.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Changes a tree of blocks (see the file header).</summary>
public static class VoterRuleEditing
{
    /// <summary>
    /// The most groups inside one another, the outermost one included. More
    /// would not fit in the window, nor in what JSON readers accept.
    /// </summary>
    public const int MostLevels = 8;

    /// <summary>Puts a block in a group: a new one, or one of the tree that moves there.</summary>
    /// <param name="root">The whole rule.</param>
    /// <param name="block">The block.</param>
    /// <param name="into">The group that receives it (a group of this tree).</param>
    /// <param name="index">Its place among the blocks now in that group: 0 before the first one.</param>
    /// <returns>The new rule; the same one when a group would be put inside itself, or too deep.</returns>
    public static RuleGroup Put(RuleGroup root, VoterRule block, RuleGroup into, int index)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(into);
        if (ReferenceEquals(block, root) || Holds(block, into))
        {
            return root;
        }

        RuleGroup changed = WriteAgain(root, block, into, index);
        return Levels(changed) > MostLevels ? root : changed;
    }

    /// <summary>Takes a block out, with everything inside it.</summary>
    /// <param name="root">The whole rule.</param>
    /// <param name="block">The block.</param>
    /// <returns>The new rule.</returns>
    public static RuleGroup Without(RuleGroup root, VoterRule block)
    {
        ArgumentNullException.ThrowIfNull(root);
        return WriteAgain(root, block, null, 0);
    }

    /// <summary>Puts a changed block in the place of the old one.</summary>
    /// <param name="root">The whole rule.</param>
    /// <param name="old">The block to replace; may be the root itself.</param>
    /// <param name="changed">Its new form (a group when the root is replaced).</param>
    /// <returns>The new rule.</returns>
    public static RuleGroup Replace(RuleGroup root, VoterRule old, VoterRule changed)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(changed);
        if (ReferenceEquals(root, old))
        {
            return (RuleGroup)changed;
        }

        List<VoterRule> blocks = new List<VoterRule>();
        foreach (VoterRule block in root.Blocks)
        {
            if (ReferenceEquals(block, old))
            {
                blocks.Add(changed);
            }
            else
            {
                blocks.Add(block is RuleGroup group ? Replace(group, old, changed) : block);
            }
        }

        return new RuleGroup(root.Kind, blocks);
    }

    /// <summary>Drops the blocks of a removed trait, or a removed value from every block.</summary>
    /// <param name="root">The whole rule.</param>
    /// <param name="removedId">The ID of the trait or of the value.</param>
    /// <returns>The new rule. A block left without any value goes too.</returns>
    public static RuleGroup Forget(RuleGroup root, string removedId)
    {
        ArgumentNullException.ThrowIfNull(root);
        List<VoterRule> blocks = new List<VoterRule>();
        foreach (VoterRule block in root.Blocks)
        {
            if (block is RuleGroup group)
            {
                blocks.Add(Forget(group, removedId));
            }
            else if (block is RuleIs question && question.TraitId != removedId)
            {
                List<string> values = new List<string>(question.ValueIds);
                bool named = values.Remove(removedId);
                if (!named || values.Count > 0)
                {
                    blocks.Add(new RuleIs(question.TraitId, values, question.IsNot));
                }
            }
        }

        return new RuleGroup(root.Kind, blocks);
    }

    /// <summary>Whether a block is another one, or holds it at any depth.</summary>
    /// <param name="block">The outer block.</param>
    /// <param name="searched">The block looked for.</param>
    /// <returns>True when it is there.</returns>
    public static bool Holds(VoterRule block, VoterRule searched)
    {
        if (ReferenceEquals(block, searched))
        {
            return true;
        }

        if (block is RuleGroup group)
        {
            foreach (VoterRule inside in group.Blocks)
            {
                if (Holds(inside, searched))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // How many groups are inside one another; 0 for a question.
    private static int Levels(VoterRule block)
    {
        int deepest = 0;
        if (block is RuleGroup group)
        {
            foreach (VoterRule inside in group.Blocks)
            {
                deepest = Math.Max(deepest, Levels(inside));
            }

            deepest++;
        }

        return deepest;
    }

    // The tree without "moved" where it was, and with it in "into" (null: nowhere).
    private static RuleGroup WriteAgain(RuleGroup group, VoterRule moved, RuleGroup? into, int index)
    {
        List<VoterRule> blocks = new List<VoterRule>();
        for (int i = 0; i <= group.Blocks.Count; i++)
        {
            if (ReferenceEquals(group, into) && i == Math.Clamp(index, 0, group.Blocks.Count))
            {
                blocks.Add(moved);
            }

            if (i < group.Blocks.Count && !ReferenceEquals(group.Blocks[i], moved))
            {
                VoterRule block = group.Blocks[i];
                blocks.Add(block is RuleGroup inside ? WriteAgain(inside, moved, into, index) : block);
            }
        }

        return new RuleGroup(group.Kind, blocks);
    }
}
