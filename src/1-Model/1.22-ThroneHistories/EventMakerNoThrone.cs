// EventMakerNoThrone.cs
//
// WHAT: another part of the EventMaker class ("partial class"): the event
// "Occupation, republic". The throne no longer exists: the ruler loses it and nobody
// takes it, whatever the reason (NoThroneReason). The family that ruled last claims it, head
// after head, by the law of the throne, beside the lines that lost it before.
//
// WHO RULES WHEN THE THRONE COMES BACK: the head of the family that ruled last, or
// of another line that claims it, as the event says (ThroneEvent.Taker).
//
// WHERE THE LAW KEEPS THE THRONE IN NO FAMILY (a ruler elected from everyone, or
// always a stranger) the family of the last ruler does not claim it: at the end, the law names somebody.
// Unless a later event brings this family back: then it claims the throne, but not by the law.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Ends a throne, for some years or for good (see the file header).</summary>
internal sealed partial class EventMaker
{
    private void EndTheThrone(LineSpan last)
    {
        state.ThroneIsGone = true;
        ComingBack? other = happens.GoesToClaimants ? state.Lines.GetValueOrDefault(happens.TakerLineId ?? "") : null;
        if (happens.GoesToClaimants && other == null)
        {
            problem ??= NobodyOfTheLine + ", so the family that ruled last returned.";
            world.AddFault(HeirMaking.Missed);
        }

        string words = EventStory.TellNoThrone(world, happens, last);
        bool rulersReturn = happens.EmptyUntil != null && other == null;
        LawfulFate fate = rulersReturn ? LawfulFate.Returns : happens.Fate;
        bool comesBackLater = !rulersReturn && ClaimantLines.TakenBy(plan.Events, happens.Id) != null;
        if (!world.Settings.Law.StaysInFamily && !comesBackLater)
        {
            words += rulersReturn ? NamedAtTheEnd(last.PersonId, happens.EmptyUntil!.Value) : EventStory.TellNoFamily(world, last.PersonId);
        }
        else if (fate != LawfulFate.Accepts)
        {
            string claimant = last.DiesThen ? HeirWithoutThrone(last.PersonId) : last.PersonId;
            List<string> leftOut = new List<string>(state.LeftOut);
            if (other != null)
            {
                leftOut.Add(other.PersonId);
            }

            words += MakeClaims(new ClaimOrder(claimant, happens.Year, fate, rulersReturn ? happens.EmptyUntil : happens.FateYear)
            {
                LineId = rulersReturn ? "" : happens.Id,  // a line that returns now cannot be brought back later
                LeftOut = leftOut,
                IsLawful = world.Settings.Law.StaysInFamily && !state.IsClaimedByLaw(happens.Year),
                After = happens,
            });
        }

        if (other != null)
        {
            state.Returns.Add(other);
            words += EventStory.TellReturn(world, other.PersonId, other.Year);
        }

        state.Outcomes.Add(new EventOutcome(happens, problem == null, words + (problem == null ? "" : " " + problem)));
    }

    // Who claims the throne after a ruler who died when it ended.
    private string HeirWithoutThrone(string ruler)
    {
        return world.Settings.Law.StaysInFamily
            ? LineHeirs.Heir(world, ruler, happens.Year, order)?.Id ?? LineWalker.Invented(world, ruler, happens.Year, order)
            : RivalMaker.Rival(world, ruler, happens.Year, order, ruler);
    }

    // Whom the law names when the throne comes back. Gives a sentence that begins with a space.
    private string NamedAtTheEnd(string rulerBefore, double end)
    {
        string next = LineHeirs.Heir(world, rulerBefore, end, order)?.Id ?? LineWalker.Invented(world, rulerBefore, end, order);
        state.Returns.Add(new ComingBack(end, next, state.LeftOut, state.FounderId, happens));
        return EventStory.TellNextRuler(world, next);
    }
}
