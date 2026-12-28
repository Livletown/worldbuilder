// EventMakerNoThrone.cs
//
// WHAT: another part of the EventMaker class ("partial class"): the event
// "Occupation, republic". The throne no longer exists: the ruler loses it and nobody
// takes it, whatever the reason (NoThroneReason). The lawful line claims it, head after head, by the law of the
// throne. When the throne comes back, whoever is its head then rules.
//
// WHO IS THE LAWFUL LINE: the family that ruled last.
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
        SuccessionLaw law = world.Settings.Law;
        LawfulFate fate = happens.EmptyUntil == null ? happens.Fate : LawfulFate.Returns;
        double? fateYear = happens.EmptyUntil ?? (fate == LawfulFate.GoesOn ? plan.Until : happens.FateYear);
        string words = EventStory.TellNoThrone(world, happens, last);
        if (!law.StaysInFamily)
        {
            words += happens.EmptyUntil == null ? " This law keeps the throne in no family: nobody claims it." : NamedAtTheEnd(last.PersonId, happens.EmptyUntil.Value);
        }
        else if (fate != LawfulFate.Accepts)
        {
            string claimant = last.DiesThen
                ? LineHeirs.Heir(world, last.PersonId, happens.Year, order)?.Id ?? LineWalker.Invented(world, last.PersonId, happens.Year, order)
                : last.PersonId;
            words += MakeClaims(claimant, state.LeftOut, true, fate, fateYear);
        }

        state.Outcomes.Add(new EventOutcome(happens, problem == null, words + (problem == null ? "" : " " + problem)));
    }

    // Whom the law names when the throne comes back. Gives a sentence that begins with a space.
    private string NamedAtTheEnd(string rulerBefore, double end)
    {
        string next = LineHeirs.Heir(world, rulerBefore, end, order)?.Id ?? LineWalker.Invented(world, rulerBefore, end, order);
        state.Returns.Add(new ComingBack(end, next, state.LeftOut));
        return EventStory.TellNextRuler(world, next);
    }
}
