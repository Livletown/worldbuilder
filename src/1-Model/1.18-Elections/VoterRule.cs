// VoterRule.cs
//
// WHAT: the rule that says who can vote, as a tree of blocks (the project
// owner's idea: like the blocks of Scratch). Two kinds of blocks:
//   - RuleIs: "Sex is Man", "Generation is not Child or Young";
//   - RuleGroup: holds other blocks: ALL of them must be true, ANY one of
//     them, or NONE.
// Example, "men who are over 25 or own land":
//   ALL [ Sex is Man, ANY [ Generation is not Under 25, Land is Owner ] ]
//
// BLOCKS NOT FINISHED YET: an empty group, or a "Sex is ..." with nothing
// chosen, says nothing: it is left out, instead of forbidding everybody to
// vote while the user is still building. A rule that says nothing lets
// everybody vote.
//
// WHY CLASSES AND NOT RECORDS: two blocks "Sex is Man" at two places of the
// tree are two different things to drag, so a block is told from another by
// being that very object, not by its content. No block is ever changed: a
// changed tree is a new one (VoterRuleEditing.cs).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>How a group reads the blocks inside it.</summary>
public enum RuleGroupKind
{
    /// <summary>Every block inside must be true.</summary>
    All,

    /// <summary>One block inside is enough.</summary>
    Any,

    /// <summary>No block inside may be true.</summary>
    None,
}

/// <summary>One block of the rule (see the file header).</summary>
public abstract class VoterRule
{
    /// <summary>Whether people fit the block.</summary>
    /// <param name="valueOf">Gives the ID of the people's value for a trait's ID, or null when there is no such trait.</param>
    /// <returns>True or false; null when the block is not finished and says nothing.</returns>
    public abstract bool? Fits(Func<string, string?> valueOf);
}

/// <summary>"This trait is one of these values", or is none of them.</summary>
public sealed class RuleIs : VoterRule
{
    /// <summary>Creates the block.</summary>
    /// <param name="traitId">The trait.</param>
    /// <param name="valueIds">The values chosen (the list is copied); may be empty: not finished.</param>
    /// <param name="isNot">True for "is not".</param>
    public RuleIs(string traitId, IEnumerable<string> valueIds, bool isNot = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(traitId);
        ArgumentNullException.ThrowIfNull(valueIds);
        TraitId = traitId;
        ValueIds = new List<string>(valueIds);
        IsNot = isNot;
    }

    /// <summary>The trait's ID.</summary>
    public string TraitId { get; }

    /// <summary>The IDs of the values chosen.</summary>
    public IReadOnlyList<string> ValueIds { get; }

    /// <summary>True for "is not".</summary>
    public bool IsNot { get; }

    /// <inheritdoc />
    public override bool? Fits(Func<string, string?> valueOf)
    {
        ArgumentNullException.ThrowIfNull(valueOf);
        string? value = valueOf(TraitId);
        if (value == null || ValueIds.Count == 0)
        {
            return null;
        }

        bool isOneOfThem = false;
        foreach (string chosen in ValueIds)
        {
            isOneOfThem = isOneOfThem || chosen == value;
        }

        return isOneOfThem != IsNot;
    }
}

/// <summary>A block that holds other blocks.</summary>
public sealed class RuleGroup : VoterRule
{
    /// <summary>The rule of a country where everybody votes.</summary>
    public static readonly RuleGroup Everybody = new RuleGroup(RuleGroupKind.All, new List<VoterRule>());

    /// <summary>Creates the block.</summary>
    /// <param name="kind">All, any or none.</param>
    /// <param name="blocks">The blocks inside, from top to bottom (the list is copied).</param>
    public RuleGroup(RuleGroupKind kind, IEnumerable<VoterRule> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        Kind = kind;
        Blocks = new List<VoterRule>(blocks);
    }

    /// <summary>All, any or none.</summary>
    public RuleGroupKind Kind { get; }

    /// <summary>The blocks inside, from top to bottom.</summary>
    public IReadOnlyList<VoterRule> Blocks { get; }

    /// <inheritdoc />
    public override bool? Fits(Func<string, string?> valueOf)
    {
        bool saysSomething = false;
        bool allTrue = true;
        bool oneTrue = false;
        foreach (VoterRule block in Blocks)
        {
            bool? fits = block.Fits(valueOf);
            if (fits != null)
            {
                saysSomething = true;
                allTrue = allTrue && fits.Value;
                oneTrue = oneTrue || fits.Value;
            }
        }

        if (!saysSomething)
        {
            return null;
        }

        return Kind switch
        {
            RuleGroupKind.All => allTrue,
            RuleGroupKind.Any => oneTrue,
            _ => !oneTrue,
        };
    }
}
