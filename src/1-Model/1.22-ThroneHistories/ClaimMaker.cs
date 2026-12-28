// ClaimMaker.cs
//
// WHAT: makes a line that claims the throne without holding it: its heads are the
// heirs under the law of the throne, one after the other. They hold claims
// (Claim.cs, subset 1.9) instead of reigns.
//
// THE WHOLE LINE IS MADE AT ONCE, to its end, before the history of the throne goes on. So any number
// of lines can stand side by side, and a line made later never takes the people of an earlier one.
//
// WHERE A LINE ENDS: as its event says (LawfulFate), unless a later event brings it to the throne:
// then it goes on until that year, and its last head waits in ThroneState.Lines. Someone who
// returns without another event waits in ThroneState.Returns.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>A line of the family that rules until then (see the file header).</summary>
/// <param name="ClaimantId">Its first head.</param>
/// <param name="From">When they begin to claim the throne.</param>
/// <param name="Fate">What it does; never Accepts.</param>
/// <param name="FateYear">When, or null (ThroneEvent.FateYear).</param>
internal sealed record ClaimOrder(string ClaimantId, double From, LawfulFate Fate, double? FateYear)
{
    /// <summary>What later events call this line, or "".</summary>
    public string LineId { get; init; } = "";

    /// <summary>The rivals who never inherit in it.</summary>
    public IReadOnlyList<string> LeftOut { get; init; } = new List<string>();

    /// <summary>True when the law is on its side.</summary>
    public bool IsLawful { get; init; }

    /// <summary>The event in which it lost the throne.</summary>
    public required ThroneEvent After { get; init; }
}

/// <summary>Makes the lines that claim a throne (see the file header).</summary>
internal static class ClaimMaker
{
    /// <summary>Makes a line and writes down its claims.</summary>
    /// <param name="state">The history so far; it is changed.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="claimed">The line.</param>
    /// <returns>A sentence about it that begins with a space, and whether something could not be as asked.</returns>
    public static (string Words, bool Missed) Make(ThroneState state, ThronePlan plan, ClaimOrder claimed)
    {
        LineWorld world = state.World;
        ThroneEvent? takes = ClaimantLines.TakenBy(plan.Events, claimed.LineId);
        LawfulFate fate = takes == null ? claimed.Fate : LawfulFate.Returns;
        double until = takes?.TakenFrom ?? EndOf(state, plan, claimed);
        List<string> leftOut = state.RivalsOf(state.FounderId, claimed.LeftOut);
        WalkOrder order = new WalkOrder(claimed.ClaimantId, claimed.From, until, AimOf(fate))
        {
            LastHeadDies = fate == LawfulFate.DiesOut,
            OfficeId = plan.OfficeId,
            LeftOut = leftOut,
            FounderId = state.FounderId,
        };
        int faultsBefore = world.Faults;
        List<LineSpan> spans = LineWalker.Walk(world, order);
        state.FirstClaimants.Add((claimed.ClaimantId, state.FounderId));
        Write(state, plan, claimed, spans, fate == LawfulFate.GoesOn);

        ComingBack head = new ComingBack(until, spans[spans.Count - 1].PersonId, leftOut, state.FounderId, claimed.After);
        if (takes != null)
        {
            state.Lines[claimed.LineId] = head;
        }
        else if (fate == LawfulFate.Returns)
        {
            state.Returns.Add(head);
        }

        return (EventStory.TellClaims(world, fate, spans, until), world.Faults - faultsBefore >= HeirMaking.Missed);
    }

    /// <summary>When a line has returned without another event: the family that ruled until then claims the throne in its turn, if the user wants it.</summary>
    /// <param name="state">The history, up to the return.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="back">The return.</param>
    /// <param name="last">The last reign before it.</param>
    /// <param name="order">The walk that made this reign.</param>
    public static void AfterReturn(ThroneState state, ThronePlan plan, ComingBack back, LineSpan last, WalkOrder order)
    {
        if (back.After.RulersFate == LawfulFate.Accepts)
        {
            return;
        }

        string? found = last.DiesThen ? LineHeirs.Heir(state.World, last.PersonId, back.Year, order)?.Id : last.PersonId;
        string claimant = found ?? RivalMaker.Rival(state.World, last.PersonId, back.Year, order, back.PersonId);
        bool ofTheLaw = found != null || RivalMaker.IsFirstInLine(state.World, last.PersonId, back.Year, order, claimant);
        ClaimOrder claimed = new ClaimOrder(claimant, back.Year, back.After.RulersFate, null)
        {
            LineId = back.After.Id.Length == 0 ? "" : new ClaimantLine(back.After, true).Id,
            LeftOut = new List<string>(order.LeftOut) { back.PersonId },
            IsLawful = ofTheLaw && !state.IsClaimedByLaw(back.Year),
            After = back.After,
        };
        (string story, bool missed) = Make(state, plan, claimed);
        string words = " From " + CharacterDate.NumberText(back.Year) + " on," + story + (missed ? " " + EventMaker.NotAllowed : "");

        // The return belongs to the story of the event in which the line had lost the throne.
        int place = state.Outcomes.FindIndex(outcome => ReferenceEquals(outcome.Event, back.After));
        EventOutcome told = state.Outcomes[place];
        state.Outcomes[place] = told with { Worked = told.Worked && !missed, Words = told.Words + words };
    }

    // When the line ends, if no later event brings it to the throne.
    private static double EndOf(ThroneState state, ThronePlan plan, ClaimOrder claimed)
    {
        if (claimed.Fate == LawfulFate.GoesOn)
        {
            return plan.Until;
        }

        LineSettings settings = state.World.Settings;
        return claimed.FateYear ?? Math.Min(plan.Until, claimed.From + state.World.Random.Between(settings.Numbers.LifespanMin / 3, settings.Numbers.LifespanMax));
    }

    private static void Write(ThroneState state, ThronePlan plan, ClaimOrder claimed, List<LineSpan> spans, bool goesOn)
    {
        // A line that no event can name still needs a name of its own, for the picture.
        string lineId = claimed.LineId.Length > 0 ? claimed.LineId : "line " + state.FirstClaimants.Count.ToString(CultureInfo.InvariantCulture);
        foreach (LineSpan span in spans)
        {
            // Nobody types the end of a claim that ends with a death, or that has not ended.
            bool open = span.DiesThen || (goesOn && ReferenceEquals(span, spans[spans.Count - 1]));
            state.Spans.Add(new ThroneSpan(span.PersonId, span.From, span.Until, false, claimed.IsLawful) { LineId = lineId });
            state.Claims.Add(new Claim(StableIds.NewClaimId(), span.PersonId, plan.OfficeId)
            {
                Start = span.From,
                End = open ? null : span.Until,
                IsLawful = claimed.IsLawful,
            });
        }
    }

    private static LineAim AimOf(LawfulFate fate)
    {
        return fate switch
        {
            LawfulFate.DiesOut => LineAim.NobodyLeft,
            LawfulFate.Returns => LineAim.HeadGoesOn,
            _ => LineAim.Anything,
        };
    }
}
