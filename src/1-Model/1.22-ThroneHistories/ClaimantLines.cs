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
    /// <returns>The lines, the one that lost the throne first at the top.</returns>
    public static List<ClaimantLine> For(ThroneRequest request, ThroneEvent one)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(one);
        List<ClaimantLine> found = new List<ClaimantLine>();
        foreach (ClaimantLine line in LinesOf(request.Plan.Events.Where(lost => lost.Id != one.Id)).OrderBy(line => line.From))
        {
            ThroneEvent asked = one with { Taker = ThroneTaker.ClaimantLine, TakerLineId = line.Id };
            if (Problem(request, asked) == null && ProblemOfItsEvent(request, asked) == null)
            {
                found.Add(line);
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

        List<ClaimantLine> lines = For(request, one);
        return lines.Count == 0 ? one : one with { Taker = ThroneTaker.ClaimantLine, TakerLineId = lines[0].Id };
    }

    /// <summary>A line by its Id.</summary>
    /// <param name="events">The events.</param>
    /// <param name="lineId">The Id, or null.</param>
    /// <returns>The line, or null when no event leaves it.</returns>
    public static ClaimantLine? Find(IEnumerable<ThroneEvent> events, string? lineId)
    {
        return string.IsNullOrEmpty(lineId) ? null : LinesOf(events).FirstOrDefault(line => line.Id == lineId);
    }

    /// <summary>The event that brings a line to the throne.</summary>
    /// <param name="events">Events that can all happen.</param>
    /// <param name="lineId">The Id of the line, or "".</param>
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

        ClaimantLine? line = Find(request.Plan.Events, one.TakerLineId);
        if (line == null)
        {
            return "Choose which line takes the throne.";
        }

        // The first event that brings it back takes it. That event is not asked for its own line again:
        // it is the same one, and many events that name one line would ask each other without end.
        ThroneEvent? before = request.Plan.Events.FirstOrDefault(other =>
            other.GoesToClaimants && other.TakerLineId == line.Id && other.Year < one.Year && ThroneCheck.IsAloneInItsYear(request, other)
            && ThroneCheck.ProblemWithoutLines(request, other) == null && ProblemOfTheLine(line, other) == null);
        return ProblemOfTheLine(line, one)
            ?? (before == null ? null : "This line takes the throne in " + CharacterDate.NumberText(before.Year) + " already.");
    }

    /// <summary>The line chosen never lost the throne, because that event cannot happen.</summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event.</param>
    /// <returns>A sentence, or null.</returns>
    internal static string? ProblemOfItsEvent(ThroneRequest request, ThroneEvent one)
    {
        ThroneEvent? lost = one.GoesToClaimants ? Find(request.Plan.Events, one.TakerLineId)?.Lost : null;

        // Only an earlier event: two events that name each other would ask this for ever.
        return lost != null && lost.Year < one.Year && ThroneCheck.Problem(request, lost) != null
            ? "The event of " + CharacterDate.NumberText(lost.Year) + ", which this line comes from, cannot happen."
            : null;
    }

    /// <summary>
    /// False when the line chosen cannot have lost the throne, because that event cannot happen. Unlike
    /// <see cref="ProblemOfItsEvent"/> it does not look at the years without a ruler, which are found with its help.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event.</param>
    /// <returns>True or false; true when the event gives the throne to someone else.</returns>
    internal static bool MayHaveLostIt(ThroneRequest request, ThroneEvent one)
    {
        ThroneEvent? lost = one.GoesToClaimants ? Find(request.Plan.Events, one.TakerLineId)?.Lost : null;
        return lost == null || lost.Year >= one.Year
            || (ThroneCheck.IsAloneInItsYear(request, lost) && ThroneCheck.OwnProblem(request, lost) == null && MayHaveLostIt(request, lost));
    }

    // Why a line cannot take the throne, looking at nothing but the event that left it.
    private static string? ProblemOfTheLine(ClaimantLine line, ThroneEvent one)
    {
        string year = CharacterDate.NumberText(line.Lost.Year);
        if (!line.Lost.MayLeaveClaims || line.Fate == LawfulFate.Accepts || (line.AfterReturn && line.Lost.Fate != LawfulFate.Returns))
        {
            return "Nobody claims the throne after the event of " + year + ": choose there that the line claims it.";
        }

        if (double.IsInfinity(line.From))
        {
            return "The event of " + year + " needs the year of the return first.";
        }

        if (line.From >= one.Year)
        {
            return "This line claims the throne only from " + CharacterDate.NumberText(line.From) + " on.";
        }

        if (line.Fate == LawfulFate.Returns)
        {
            return "This line returns by itself already: choose \"" + EventWords.Of(LawfulFate.GoesOn) + "\" in the event of " + year + ".";
        }

        // In the very year in which it ends, the last claimant has just died or given up.
        return line.Fate != LawfulFate.GoesOn && line.FateYear <= one.TakenFrom
            ? (line.Fate == LawfulFate.GivesUp ? "This line gives up in " : "This line dies out in ") + CharacterDate.NumberText(line.FateYear.Value) + ": see the event of " + year + "."
            : null;
    }

    // Every line that these events leave, by the events; those without an Id cannot be named.
    private static IEnumerable<ClaimantLine> LinesOf(IEnumerable<ThroneEvent> events)
    {
        foreach (ThroneEvent lost in events.Where(lost => lost.Id.Length > 0))
        {
            yield return new ClaimantLine(lost, false);
            yield return new ClaimantLine(lost, true);
        }
    }
}
