// CouplesCheck.cs
//
// WHAT: the last check of a link that was made (LinkMaker.cs): does it make close relatives of a
// husband and wife? Two ways lead there:
//   - someone new marries their own brother, aunt or grandfather;
//   - a couple of the map gets the same parents, or one of them becomes the child of the other.
//
// COUPLES are also two people who only have a child together, and those who are divorced. A couple that was
// closely related on the map already stays as the user made it. Cousins are no close kin (Kinship.cs).
//
// WHOM IT LOOKS AT: only new people, people with new parents, and their descendants: nobody else has other
// ancestors than before. A family of thousands of people is then no slower.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>Finds couples who became close relatives (see the file header).</summary>
internal static class CouplesCheck
{
    /// <summary>Whether a couple is closely related now and was not before.</summary>
    /// <param name="before">The characters before the link.</param>
    /// <param name="after">The characters with it.</param>
    /// <returns>True when there is such a couple.</returns>
    public static bool MakesKinOfACouple(CharacterBook before, CharacterBook after)
    {
        foreach (string id in PeopleWithNewAncestors(before, after))
        {
            foreach (string partnerId in PartnersOf(after, id))
            {
                if (AreCloseKin(after, id, partnerId) && !(PartnersOf(before, id).Contains(partnerId) && AreCloseKin(before, id, partnerId)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Also those with a new husband or wife: this new couple was never looked at.
    private static HashSet<string> PeopleWithNewAncestors(CharacterBook before, CharacterBook after)
    {
        HashSet<string> found = new HashSet<string>(StringComparer.Ordinal);
        Queue<string> toVisit = new Queue<string>();
        foreach (Character person in after.Characters)
        {
            Character? old = before.Find(person.Id);
            if (old == null || !old.AllParentIds().SequenceEqual(person.AllParentIds()))
            {
                toVisit.Enqueue(person.Id);
            }
        }

        while (toVisit.Count > 0)
        {
            string id = toVisit.Dequeue();
            if (found.Add(id))
            {
                after.ChildrenOf(id, adoptive: false).ForEach(child => toVisit.Enqueue(child.Id));
                after.ChildrenOf(id, adoptive: true).ForEach(child => toVisit.Enqueue(child.Id));
            }
        }

        foreach (Marriage marriage in after.Marriages.Skip(before.Marriages.Count))
        {
            found.Add(marriage.FirstId);  // new marriages come after the others
        }

        return found;
    }

    // Husbands and wives, and those with whom they have a child.
    private static HashSet<string> PartnersOf(CharacterBook book, string id)
    {
        HashSet<string> partners = book.MarriagesOf(id).Select(marriage => marriage.OtherThan(id)).ToHashSet(StringComparer.Ordinal);
        foreach (Character child in book.ChildrenOf(id, adoptive: false))
        {
            string? other = child.FatherId == id ? child.MotherId : child.FatherId;
            if (other != null)
            {
                partners.Add(other);
            }
        }

        return partners;
    }

    private static bool AreCloseKin(CharacterBook book, string oneId, string otherId)
    {
        return Kinship.AreCloseKin(Kinship.AncestorsOf(book, oneId, int.MaxValue), Kinship.AncestorsOf(book, otherId, int.MaxValue));
    }
}
