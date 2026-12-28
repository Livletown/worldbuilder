// ContradictedSuccessions.cs
//
// WHAT: finds the successions of the map that new children of somebody would contradict:
// a duke's brother took the duchy lawfully, because the duke had no child; with a
// new son of the duke, that son should have had it.
//
// WHY: "Generate people" makes children for a first ruler who has none on the map.
// The user is asked before one of them makes an old succession unlawful (the project owner's
// decision, 28 December 2026).
//
// HOW: each succession is judged twice, as "Succession risks" does it: with the new
// people, then without them. It is contradicted when it was lawful without them, and the
// heir passed over is now a descendant of this person.
//
// WHICH OFFICES: heads of state, and the offices that have a law of their own. For another
// office, a chancellor for example, nothing says that it is inherited.

using System;
using System.Collections.Generic;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Compares the successions of a map with and without new people (see the file header).</summary>
public static class ContradictedSuccessions
{
    /// <summary>One sentence for each succession of the map that new descendants of somebody contradict.</summary>
    /// <param name="before">The characters of the map.</param>
    /// <param name="after">The same with the new people.</param>
    /// <param name="timed">The states and the dates.</param>
    /// <param name="parentId">The person who gets children.</param>
    /// <param name="stop">Stops the work.</param>
    /// <returns>A new list, empty when there is none. Example: "Duke of Berne, 1050: Aldric followed Edwin. Osric would have been the lawful heir."</returns>
    public static List<string> Of(CharacterBook before, CharacterBook after, TimedAttributes timed, string parentId, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        CheckChoices choices = CheckChoices.Usual with { RulersOnly = false };
        SuccessionCheck with = new SuccessionCheck(after, timed, choices);
        SuccessionCheck without = new SuccessionCheck(before, timed, choices);
        HashSet<string> family = FamilyOf(before, parentId);
        double birth = before.Find(parentId)?.Birth.Number ?? double.NegativeInfinity;
        List<string> found = new List<string>();
        foreach (StateFunction office in without.OfficesToLookAt())
        {
            if (!office.IsHeadOfState && office.Law == null)
            {
                continue;
            }

            foreach (Handover handover in Handovers.Of(before, office))
            {
                stop.ThrowIfCancellationRequested();
                if (handover.At < birth || !family.Contains(handover.Seat.Before.Id))
                {
                    continue;  // no child of this person could be in line: most successions of a large map
                }

                Character? heir = with.WithoutWarnings(office, handover).Heir;
                bool passedOver = heir != null && heir.Id != handover.Taker.Id && Kinship.AncestorsOf(after, heir.Id, int.MaxValue).ContainsKey(parentId);
                if (passedOver && SuccessionCheck.IsLawful(without.WithoutWarnings(office, handover)))
                {
                    found.Add(office.Name + ", " + CharacterDate.NumberText(handover.At) + ": " + before.WholeNameOf(handover.Taker) + " followed "
                        + before.WholeNameOf(handover.Seat.Before) + ". " + after.WholeNameOf(heir!) + " would have been the lawful heir.");
                }
            }
        }

        return found;
    }

    // Everyone related by blood, in any number of steps, and the members of the same dynasty: a law may name the eldest of them.
    private static HashSet<string> FamilyOf(CharacterBook book, string personId)
    {
        HashSet<string> family = new HashSet<string>(StringComparer.Ordinal);
        Queue<string> toVisit = new Queue<string>();
        toVisit.Enqueue(personId);
        while (toVisit.Count > 0)
        {
            Character? person = book.Find(toVisit.Dequeue());
            if (person == null || !family.Add(person.Id))
            {
                continue;
            }

            person.AllParentIds().ForEach(toVisit.Enqueue);
            book.ChildrenOf(person.Id, adoptive: false).ForEach(child => toVisit.Enqueue(child.Id));
            book.ChildrenOf(person.Id, adoptive: true).ForEach(child => toVisit.Enqueue(child.Id));
        }

        string? dynasty = book.Find(personId)?.LineageId;
        if (dynasty != null)
        {
            book.MembersOf(dynasty).ForEach(member => family.Add(member.Id));
        }

        return family;
    }
}
