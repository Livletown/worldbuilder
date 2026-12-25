// RemovalEffects.cs (subset 1.9 Characters)
//
// WHAT: what removing several characters at once would also change, worked
// out BEFORE it is done, so the Characters window can say it beside the
// button:
//   - how many people who stay lose a parent;
//   - how many marriages with people who stay disappear;
//   - how many functions held (King of..., from... to...) disappear;
//   - which lineages lose their last member. Only those with no younger
//     lineage that stays are listed: a lineage that others come from still
//     has a place in the house view, even without members.
//
// WHY: a removal of hundreds of people cannot be checked by eye. It can be
// undone, but only if its effects are noticed in time.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>What removing some characters would also change (see the file header).</summary>
/// <param name="ChildrenLosingParent">How many people who stay lose a father, a mother or an adoptive parent.</param>
/// <param name="MarriagesLost">How many marriages between a removed person and one who stays go.</param>
/// <param name="HoldingsLost">How many functions held by the removed people go.</param>
/// <param name="EmptiedLineages">The lineages left without any member, and from which no lineage that stays comes.</param>
public sealed record RemovalEffects(int ChildrenLosingParent, int MarriagesLost, int HoldingsLost, IReadOnlyList<Lineage> EmptiedLineages)
{
    /// <summary>Works out the effects of removing some characters.</summary>
    /// <param name="book">The characters as they are now.</param>
    /// <param name="removedIds">The IDs of the people to remove.</param>
    /// <returns>The effects.</returns>
    public static RemovalEffects Of(CharacterBook book, IReadOnlySet<string> removedIds)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(removedIds);
        int children = 0;
        HashSet<string> lineagesTouched = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> lineagesStaying = new HashSet<string>(StringComparer.Ordinal);
        foreach (Character person in book.Characters)
        {
            bool goes = removedIds.Contains(person.Id);
            if (!goes && person.AllParentIds().Exists(removedIds.Contains))
            {
                children++;
            }

            if (person.LineageId != null)
            {
                (goes ? lineagesTouched : lineagesStaying).Add(person.LineageId);
            }
        }

        int marriages = 0;
        foreach (Marriage marriage in book.Marriages)
        {
            if (removedIds.Contains(marriage.FirstId) != removedIds.Contains(marriage.SecondId))
            {
                marriages++;
            }
        }

        int holdings = 0;
        foreach (Holding holding in book.Holdings)
        {
            if (removedIds.Contains(holding.CharacterId))
            {
                holdings++;
            }
        }

        lineagesTouched.ExceptWith(lineagesStaying);
        return new RemovalEffects(children, marriages, holdings, EmptiedAmong(book, lineagesTouched));
    }

    // Of the lineages left without members, those from which no lineage that
    // stays comes. Taking one off can free its older lineage (a cadet house
    // emptied together with its parent house), so the walk is repeated until
    // it finds nothing more.
    private static List<Lineage> EmptiedAmong(CharacterBook book, HashSet<string> withoutMembers)
    {
        List<Lineage> emptied = new List<Lineage>();
        bool foundOne = true;
        while (foundOne)
        {
            foundOne = false;
            foreach (Lineage lineage in book.Lineages)
            {
                if (withoutMembers.Contains(lineage.Id) && !emptied.Contains(lineage) && book.BranchesOf(lineage.Id).TrueForAll(emptied.Contains))
                {
                    emptied.Add(lineage);
                    foundOne = true;
                }
            }
        }

        return emptied;
    }
}
