// ThroneHistory.cs
//
// WHAT: the history of a throne that was made: who ruled and who claimed it, what
// became of each event, and everything to add to the map. Nothing is added yet.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Someone who ruled, or who claimed the throne.</summary>
/// <param name="PersonId">The person.</param>
/// <param name="From">When it began.</param>
/// <param name="Until">When it ended (the last year asked for, when they still rule then).</param>
/// <param name="Rules">True for a reign, false for a claim.</param>
/// <param name="IsLawful">For a claim: true when the law was on their side.</param>
public sealed record ThroneSpan(string PersonId, double From, double Until, bool Rules, bool IsLawful)
{
    /// <summary>For a claim: which line it belongs to (the Id of the event in which that line lost the throne, when it has one); "" for a reign.</summary>
    public string LineId { get; init; } = "";
}

/// <summary>What became of an event.</summary>
/// <param name="Event">The event.</param>
/// <param name="Worked">False when the people of the map, or the years left, did not allow it.</param>
/// <param name="Words">What happened, in one or two sentences with the names.</param>
public sealed record EventOutcome(ThroneEvent Event, bool Worked, string Words)
{
    /// <summary>For an election by a vote: its result.</summary>
    public VoteResult? Vote { get; init; }
}

/// <summary>The history of a throne (see the file header).</summary>
/// <param name="Seed">The seed used.</param>
/// <param name="Additions">Everything to add to the map.</param>
/// <param name="Preview">The map's characters with all of it added.</param>
/// <param name="Spans">The reigns and the claims, by their beginning.</param>
/// <param name="Outcomes">One for each event, by year.</param>
/// <param name="Notes">Remarks for the user.</param>
public sealed record ThroneHistory(long Seed, BookAdditions Additions, CharacterBook Preview, IReadOnlyList<ThroneSpan> Spans,
    IReadOnlyList<EventOutcome> Outcomes, IReadOnlyList<string> Notes)
{
    /// <summary>The first ruler, when they were on the map without children: ThronePlan.FirstStaysChildless is about them. Else null.</summary>
    public string? FirstWithoutChildren { get; init; }
}
