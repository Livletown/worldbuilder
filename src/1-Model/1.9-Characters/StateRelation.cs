// StateRelation.cs
//
// WHAT: one RELATION between two states (format 1.19, spec 2.5 "Pairs: a
// dated relation between two states, kind created by the user"), such as
// "Runios and Westmarch are allied from 1200 to 1250":
//   - Id: its own ID ("rl-..."), so the same two states can have several
//     relations (an alliance, then a war);
//   - KindId: the kind (RelationKind.cs: alliance, war...);
//   - FirstStateId, SecondStateId: the two states (PoliticalState, subset
//     1.3), named by ID like a function names its state;
//   - Span: from a start number (included) to an end number (excluded);
//     either may be missing (DatedSpan.cs).
//
// WHY BOTH WAYS (inferred, the spec gives no direction): a relation joins
// two states equally; "first" and "second" are only the order they were
// written in. A one-way tie such as "tributary of" is a LINK between
// states (subset 1.3: "state A is under state B"), not a relation.
//
// WHY THE STATES ARE NOT CHECKED HERE: a file changed by an older app may
// keep relations of a state that app removed. Such relations are kept
// unchanged and ignored, never refused (the same rule as for functions).
//
// It is a "record": two relations with the same content count as equal.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A dated relation between two states (see the file header).
/// Example: <c>new StateRelation("rl-1", "rk-alliance", "st-runios", "st-westmarch") { Span = new DatedSpan(1200, 1250) }</c>.
/// </summary>
public sealed record StateRelation
{
    private readonly DatedSpan span = DatedSpan.Always;

    /// <summary>Creates a relation with no numbers ("always"); set Span with an initializer.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewRelationId ("rl-...").</param>
    /// <param name="kindId">The kind's ID ("rk-...").</param>
    /// <param name="firstStateId">One state's ID.</param>
    /// <param name="secondStateId">The other state's ID.</param>
    /// <exception cref="ArgumentException">When an ID is empty.</exception>
    public StateRelation(string id, string kindId, string firstStateId, string secondStateId)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(kindId);
        ArgumentException.ThrowIfNullOrEmpty(firstStateId);
        ArgumentException.ThrowIfNullOrEmpty(secondStateId);
        Id = id;
        KindId = kindId;
        FirstStateId = firstStateId;
        SecondStateId = secondStateId;
    }

    /// <summary>The relation's unique ID ("rl-...").</summary>
    public string Id { get; }

    /// <summary>The kind's ID ("rk-...").</summary>
    public string KindId { get; init; }

    /// <summary>One state's ID (the first written).</summary>
    public string FirstStateId { get; }

    /// <summary>The other state's ID.</summary>
    public string SecondStateId { get; }

    /// <summary>When it holds: start included, end excluded; missing numbers are no limit.</summary>
    /// <exception cref="ArgumentException">When set to a number that is not finite.</exception>
    public DatedSpan Span
    {
        get { return span; }
        init
        {
            if (!value.HasFiniteNumbers)
            {
                throw new ArgumentException("A relation's numbers must be finite numbers.", nameof(value));
            }

            span = value;
        }
    }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>True when the relation joins this state (as first or second).</summary>
    /// <param name="stateId">A state's ID.</param>
    /// <returns>True when it is one of the two.</returns>
    public bool Joins(string stateId)
    {
        return FirstStateId == stateId || SecondStateId == stateId;
    }

    /// <summary>The other state of the relation. Example: for "st-runios", "st-westmarch".</summary>
    /// <param name="stateId">One of the two states.</param>
    /// <returns>The other one, or null when the relation does not join this state.</returns>
    public string? PartnerOf(string stateId)
    {
        if (FirstStateId == stateId)
        {
            return SecondStateId;
        }

        return SecondStateId == stateId ? FirstStateId : null;
    }
}
