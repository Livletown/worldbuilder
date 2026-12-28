// ThroneMakerPartUsual.cs (subset 3.3 Interface)
//
// WHAT: another part of the ThroneMakerPart class ("partial class"): what the window proposes
// for a new event, looking at the others: a free year, an end before the next event, and, for the
// throne that comes back, the line that lost it the longest ago. And the lines that
// claim the throne in a year, with their names.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ThroneHistories;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What is proposed for an event (see the file header).</summary>
internal sealed partial class ThroneMakerPart
{
    private ThroneEvent UsualEvent(ThroneEventKind kind, double year)
    {
        ThroneEvent usual = EndingInTime(VotesNow().UsualEvent(kind, year, office?.Office.Id ?? ""));
        ThroneRequest? now = RequestNow();
        return now == null ? usual : ClaimantLines.WithUsualReturn(now, usual);
    }

    // The request with the events as they are in the boxes now, or null when the years cannot be read.
    private ThroneRequest? RequestNow()
    {
        ThronePlan? plan = ReadPlan(out _);
        return plan == null || asked == null ? null : asked with { Plan = plan };
    }

    private IReadOnlyList<LineChoice> LinesFor(ThroneEvent one)
    {
        ThroneRequest? now = RequestNow();
        return now == null ? new List<LineChoice>() : ClaimantLines.For(now, one).ConvertAll(line => new LineChoice(line.Id, WordsOf(line)));
    }

    private string? WordsOfLine(string lineId)
    {
        ClaimantLine? line = ClaimantLines.Find(EventsNow(), lineId);
        return line == null ? null : WordsOf(line);
    }

    // "House Alding, coup of 1120". The name is the one in the history shown, when that history has this very event.
    private string WordsOf(ClaimantLine line)
    {
        string what = EventWords.LostIn(line, lawBoxes.Law);
        ThroneSpan? first = History?.Outcomes.Any(outcome => outcome.Event == line.Lost) == true ? History.Spans.FirstOrDefault(span => span.LineId == line.Id) : null;
        Character? claimant = History?.Preview.Find(first?.PersonId);
        if (claimant == null)
        {
            return what;
        }

        string name = History!.Preview.FindLineage(claimant.LineageId)?.FullName ?? History.Preview.ShortNameOf(claimant);
        return name + ", " + char.ToLowerInvariant(what[0]) + what[1..];
    }

    // A time without a ruler that ends before the next event, or before the last year.
    private ThroneEvent EndingInTime(ThroneEvent one)
    {
        double next = TypedYear.TryRead(untilBox, out double until) ? until : double.PositiveInfinity;
        foreach (ThroneEvent other in EventsNow().Where(other => other.Year > one.Year))
        {
            next = Math.Min(next, other.Year);
        }

        double half = Math.Max(1, Math.Floor((next - one.Year) / 2));
        return one.EmptyUntil >= next ? one with { EmptyUntil = one.Year + half } : one;
    }

    private double FreeYear()
    {
        if (!TypedYear.TryRead(fromBox, out double from) || !TypedYear.TryRead(untilBox, out double until) || until <= from)
        {
            return 0;  // the row then says between which years it must be
        }

        // Someone rules from the end of an event to the beginning of the next one: the middle of the longest such time.
        List<ThroneEvent> events = EventsNow();
        events.Sort((a, b) => a.Year.CompareTo(b.Year));
        double best = from;
        double longest = 0;
        double ruledFrom = from;
        foreach (ThroneEvent one in events)
        {
            if (one.Year - ruledFrom > longest)
            {
                longest = one.Year - ruledFrom;
                best = ruledFrom + Math.Floor(longest / 2);
            }

            ruledFrom = Math.Max(ruledFrom, one.TakenFrom);  // infinity after a republic without an end
        }

        if (until - ruledFrom > longest)
        {
            best = ruledFrom + Math.Floor((until - ruledFrom) / 2);
        }

        return best;
    }
}
