// ClaimantLines.cs
//
// WHAT: which lines claim the throne when an event happens, so that the event can give it to
// one of them (ThroneTaker.ClaimantLine). A line is known by the event in which it lost the throne
// (ThroneEvent.Id): "the family overthrown in 1120".
//
// WHY A LINE IS NOT KNOWN BY ITS NAME: the user writes the events before the people are
// made, so at that time the family overthrown in 1120 has no name yet.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Finds the lines that an event can bring to the throne (see the file header).</summary>
public static class ClaimantLines
{
    /// <summary>The lines that claim the throne when an event happens and can take it.</summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event; it need not be in the plan yet.</param>
    /// <returns>For each line the event in which it lost the throne, the earliest first.</returns>
    public static List<ThroneEvent> For(ThroneRequest request, ThroneEvent one)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(one);
        List<ThroneEvent> found = new List<ThroneEvent>();
        foreach (ThroneEvent lost in request.Plan.Events.Where(lost => lost.Id.Length > 0 && lost.Id != one.Id).OrderBy(lost => lost.Year))
        {
            ThroneEvent asked = one with { Taker = ThroneTaker.ClaimantLine, TakerLineId = lost.Id };
            if (Problem(request, asked) == null && ProblemOfItsEvent(request, asked) == null)
            {
                found.Add(lost);
            }
        }

        return found;
    }

    /// <summary>
    /// After a time without a throne, who returns at first: the line that lost it the longest ago
    /// (usually the lawful one), else the family that ruled last. The user can choose another one.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event.</param>
    /// <returns>The event with this answer; other kinds of events unchanged.</returns>
    public static ThroneEvent WithUsualReturn(ThroneRequest request, ThroneEvent one)
    {
        ArgumentNullException.ThrowIfNull(one);
        if (one.Kind != ThroneEventKind.NoThrone || one.EmptyUntil == null)
        {
            return one;
        }

        List<ThroneEvent> lines = For(request, one);
        return lines.Count == 0 ? one : one with { Taker = ThroneTaker.ClaimantLine, TakerLineId = lines[0].Id };
    }

    /// <summary>The event that brings a line to the throne.</summary>
    /// <param name="events">Events that can all happen.</param>
    /// <param name="lineId">The Id of the event in which the line lost the throne.</param>
    /// <returns>The event, or null when there is none.</returns>
    internal static ThroneEvent? TakenBy(IReadOnlyList<ThroneEvent> events, string lineId)
    {
        return lineId.Length == 0 ? null : events.FirstOrDefault(one => one.GoesToClaimants && one.TakerLineId == lineId);
    }

    /// <summary>Why the line chosen cannot take the throne in an event.</summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event.</param>
    /// <returns>A sentence, or null (also when the event gives the throne to someone else).</returns>
    internal static string? Problem(ThroneRequest request, ThroneEvent one)
    {
        if (!one.GoesToClaimants)
        {
            return null;
        }

        ThroneEvent? lost = LostIn(request, one);
        if (lost == null)
        {
            return "Choose which line takes the throne.";
        }

        string year = CharacterDate.NumberText(lost.Year);
        if (lost.Year >= one.Year)
        {
            return "This line claims the throne only from " + year + " on.";
        }

        if (!lost.MayLeaveClaims || lost.Fate == LawfulFate.Accepts)
        {
            return "Nobody claims the throne after the event of " + year + ": choose there that the line claims it.";
        }

        if (lost.Fate == LawfulFate.Returns)
        {
            return "This line returns in " + CharacterDate.NumberText(lost.FateYear ?? 0) + " already: choose \"" + EventWords.Of(LawfulFate.GoesOn) + "\" in the event of " + year + ".";
        }

        // In the very year in which it ends, the last claimant has just died or given up.
        if (lost.Fate != LawfulFate.GoesOn && lost.FateYear <= one.TakenFrom)
        {
            return (lost.Fate == LawfulFate.GivesUp ? "This line gives up in " : "This line dies out in ") + CharacterDate.NumberText(lost.FateYear.Value) + ": see the event of " + year + ".";
        }

        ThroneEvent? before = request.Plan.Events.FirstOrDefault(other =>
            other.GoesToClaimants && other.TakerLineId == lost.Id && other.Year < one.Year && ThroneCheck.OwnProblem(request, other) == null);
        return before == null ? null : "This line takes the throne in " + CharacterDate.NumberText(before.Year) + " already.";
    }

    /// <summary>The line chosen never lost the throne, because that event cannot happen.</summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event.</param>
    /// <returns>A sentence, or null.</returns>
    internal static string? ProblemOfItsEvent(ThroneRequest request, ThroneEvent one)
    {
        ThroneEvent? lost = one.GoesToClaimants ? LostIn(request, one) : null;

        // Only an earlier event: two events that name each other would ask this for ever.
        return lost != null && lost.Year < one.Year && ThroneCheck.Problem(request, lost) != null
            ? "The event of " + CharacterDate.NumberText(lost.Year) + ", in which this line loses the throne, cannot happen."
            : null;
    }

    private static ThroneEvent? LostIn(ThroneRequest request, ThroneEvent one)
    {
        return string.IsNullOrEmpty(one.TakerLineId) ? null : request.Plan.Events.FirstOrDefault(lost => lost.Id == one.TakerLineId);
    }
}
