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
// THE SAME FOR A NEW FAMILY LINK (OfNewLink, 0.106.0): two people who get a common ancestor, or a new
// father, may have deserved what somebody else inherited. Whoever the new heir is counts then.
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
        List<Character> children = after.ChildrenOf(parentId, adoptive: false).FindAll(child => before.Find(child.Id) == null);
        children.AddRange(after.ChildrenOf(parentId, adoptive: true).FindAll(child => before.Find(child.Id) == null));
        if (children.Count == 0)
        {
            return new List<string>();
        }

        double firstBirth = children.Min(child => child.Birth.Number ?? double.NegativeInfinity);
        return Compare(before, after, timed, new WhatToCompare(FamilyOf(after, children), firstBirth, "With the new children",
            heir => heir.Id != parentId && Kinship.AncestorsOf(after, heir.Id, int.MaxValue).ContainsKey(parentId)), stop);
    }

    /// <summary>The same for a new link between two people: a parent, an ancestor, an adoption, a child.</summary>
    /// <param name="before">The characters of the map.</param>
    /// <param name="after">The same with the link and the new people.</param>
    /// <param name="timed">The states and the dates.</param>
    /// <param name="personIds">The two people.</param>
    /// <param name="stop">Stops the work.</param>
    /// <returns>A new list, empty when there is none. Example: "Duke of Berne, 1050: Aldric inherited it from Edwin. With this link, it should have gone to Osric."</returns>
    public static List<string> OfNewLink(CharacterBook before, CharacterBook after, TimedAttributes timed, IEnumerable<string> personIds, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(personIds);
        List<Character> people = personIds.Select(id => after.Find(id)).OfType<Character>().ToList();
        return Compare(before, after, timed, new WhatToCompare(FamilyOf(after, people), double.NegativeInfinity, "With this link", heir => true), stop);
    }

    // The successions after someone of the family, from a year on; "Cause" begins the second sentence, and
    // "Counts" says which new heirs matter.
    private sealed record WhatToCompare(HashSet<string> Family, double From, string Cause, Func<Character, bool> Counts);

    private static List<string> Compare(CharacterBook before, CharacterBook after, TimedAttributes timed, WhatToCompare what, CancellationToken stop)
    {
        CheckChoices choices = CheckChoices.Usual with { RulersOnly = false };
        SuccessionCheck with = new SuccessionCheck(after, timed, choices);
        SuccessionCheck without = new SuccessionCheck(before, timed, choices);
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
                if (handover.At < what.From || !what.Family.Contains(handover.Seat.Before.Id))
                {
                    continue;  // nobody new could be in line: most successions of a large map
                }

                Succession old = without.WithoutWarnings(office, handover);
                if (!SuccessionCheck.IsLawful(old) || SuccessionCheck.IsLawful(with.WithoutWarnings(office, handover)))
                {
                    continue;
                }

                Character? heir = with.HeirAtTheSameDate(old, office);
                if (heir != null && what.Counts(heir))
                {
                    found.Add(office.Name + ", " + CharacterDate.NumberText(handover.At) + ": " + before.WholeNameOf(handover.Taker) + " inherited it from "
                        + before.WholeNameOf(handover.Seat.Before) + ". " + what.Cause + ", it should have gone to " + after.WholeNameOf(heir) + ".");
                }
            }
        }

        return found;
    }

    // Everyone related to these people by blood, in any number of steps, and the members of their dynasties: a law may name the eldest of them.
    private static HashSet<string> FamilyOf(CharacterBook book, List<Character> people)
    {
        HashSet<string> family = new HashSet<string>(StringComparer.Ordinal);
        Queue<string> toVisit = new Queue<string>(people.Select(one => one.Id));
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

        foreach (string? dynasty in people.Select(one => one.LineageId).Distinct())
        {
            if (dynasty != null)
            {
                book.MembersOf(dynasty).ForEach(member => family.Add(member.Id));
            }
        }

        return family;
    }
}
