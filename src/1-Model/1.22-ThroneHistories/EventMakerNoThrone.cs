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
// always a stranger) nobody claims it: at the end, the law names somebody.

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
        if (!world.Settings.Law.StaysInFamily)
        {
            words += rulersReturn ? NamedAtTheEnd(last.PersonId, happens.EmptyUntil!.Value) : " This law keeps the throne in no family: nobody claims it.";
        }
        else if (fate != LawfulFate.Accepts)
        {
            string claimant = last.DiesThen
                ? LineHeirs.Heir(world, last.PersonId, happens.Year, order)?.Id ?? LineWalker.Invented(world, last.PersonId, happens.Year, order)
                : last.PersonId;
            List<string> leftOut = new List<string>(state.LeftOut);
            if (other != null)
            {
                leftOut.Add(other.PersonId);
            }

            words += MakeClaims(new ClaimOrder(claimant, happens.Year, fate, rulersReturn ? happens.EmptyUntil : happens.FateYear)
            {
                LineId = happens.Id,
                LeftOut = leftOut,
                IsLawful = !state.IsClaimedByLaw(happens.Year),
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

    // Whom the law names when the throne comes back. Gives a sentence that begins with a space.
    private string NamedAtTheEnd(string rulerBefore, double end)
    {
        string next = LineHeirs.Heir(world, rulerBefore, end, order)?.Id ?? LineWalker.Invented(world, rulerBefore, end, order);
        state.Returns.Add(new ComingBack(end, next, state.LeftOut, happens));
        return EventStory.TellNextRuler(world, next);
    }
}
