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
// HOW: each succession is judged twice, as "Succession risks" does it: without the new
// people, then with them. It is contradicted when it was lawful without them and no longer
// is, and the heir of that day is now a descendant of this person.
//
// WHICH SUCCESSIONS: after someone of the family of the new children, on the side of either parent.
//
// WHICH OFFICES: heads of state, and the offices that have a law of their own. For another
// office, a chancellor for example, nothing says that it is inherited.

using System;
using System.Collections.Generic;
using System.Linq;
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
    /// <returns>A new list, empty when there is none. Example: "Duke of Berne, 1050: Aldric inherited it from Edwin. With the new children, it should have gone to Osric."</returns>
    public static List<string> Of(CharacterBook before, CharacterBook after, TimedAttributes timed, string parentId, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        CheckChoices choices = CheckChoices.Usual with { RulersOnly = false };
        SuccessionCheck with = new SuccessionCheck(after, timed, choices);
        SuccessionCheck without = new SuccessionCheck(before, timed, choices);
        List<Character> children = after.ChildrenOf(parentId, adoptive: false).FindAll(child => before.Find(child.Id) == null);
        children.AddRange(after.ChildrenOf(parentId, adoptive: true).FindAll(child => before.Find(child.Id) == null));
        List<string> found = new List<string>();
        if (children.Count == 0)
        {
            return found;
        }

        HashSet<string> family = FamilyOf(after, children);
        double firstBirth = children.Min(child => child.Birth.Number ?? double.NegativeInfinity);
        foreach (StateFunction office in without.OfficesToLookAt())
        {
            if (!office.IsHeadOfState && office.Law == null)
            {
                continue;
            }

            foreach (Handover handover in Handovers.Of(before, office))
            {
                stop.ThrowIfCancellationRequested();
                if (handover.At < firstBirth || !family.Contains(handover.Seat.Before.Id))
                {
                    continue;  // none of these children could be in line: most successions of a large map
                }

                Succession old = without.WithoutWarnings(office, handover);
                if (!SuccessionCheck.IsLawful(old) || SuccessionCheck.IsLawful(with.WithoutWarnings(office, handover)))
                {
                    continue;
                }

                Character? heir = with.HeirAtTheSameDate(old, office);
                if (heir != null && heir.Id != parentId && Kinship.AncestorsOf(after, heir.Id, int.MaxValue).ContainsKey(parentId))
                {
                    found.Add(office.Name + ", " + CharacterDate.NumberText(handover.At) + ": " + before.WholeNameOf(handover.Taker) + " inherited it from "
                        + before.WholeNameOf(handover.Seat.Before) + ". With the new children, it should have gone to " + after.WholeNameOf(heir) + ".");
                }
            }
        }

        return found;
    }

    // Everyone related to these children by blood, in any number of steps, and the members of their dynasties: a law may name the eldest of them.
    private static HashSet<string> FamilyOf(CharacterBook book, List<Character> children)
    {
        HashSet<string> family = new HashSet<string>(StringComparer.Ordinal);
        Queue<string> toVisit = new Queue<string>(children.Select(child => child.Id));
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

        foreach (string? dynasty in children.Select(child => child.LineageId).Distinct())
        {
            if (dynasty != null)
            {
                book.MembersOf(dynasty).ForEach(member => family.Add(member.Id));
            }
        }

        return family;
    }
}
