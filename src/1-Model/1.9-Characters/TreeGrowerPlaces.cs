// TreeGrowerPlaces.cs
//
// WHAT: another part of the TreeGrower class ("partial class"): where a
// newcomer goes in the row of their generation.
//   - A husband or a wife: right of the person, after those already there.
//   - A child: among the children already shown, by birth; the first one
//     goes under the person.
//   - A father: left of the mother when she is shown; a mother: right of the
//     father; the first of the two goes above the person.
//   - A brother or a sister: among those already shown, by birth; else on
//     the side of the person where no husband or wife stands.
// "Under" and "above" never cut a couple or brothers and sisters in two: the
// newcomer goes to the nearer end of such a group.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The part of the TreeGrower that chooses places (see the file header).</summary>
internal sealed partial class TreeGrower
{
    // Puts a newcomer in their row.
    private void Place(Person newcomer, Person by, RelativeKind kind)
    {
        List<Person> row = RowOf(newcomer.Row);
        int place;
        switch (kind)
        {
            case RelativeKind.Partner:
                place = AfterPartners(row, row.IndexOf(by));
                break;
            case RelativeKind.Child:
                place = AmongSiblings(row, newcomer, person => IsChildOf(person, by)) ?? PlaceAt(row, by.X);
                break;
            case RelativeKind.Sibling:
                place = AmongSiblings(row, newcomer, person => person != by && ShareAParent(person, newcomer) && ShareAParent(person, by))
                    ?? BesideSibling(row, by);
                break;
            default:
                place = BesideOtherParent(row, newcomer, by) ?? PlaceAt(row, by.X);
                break;
        }

        // A first place across, between the neighbours; Space() moves everyone afterwards.
        if (row.Count == 0)
        {
            newcomer.X = by.X;
        }
        else if (place == 0)
        {
            newcomer.X = row[0].X - 1;
        }
        else if (place == row.Count)
        {
            newcomer.X = row[place - 1].X + 1;
        }
        else
        {
            newcomer.X = (row[place - 1].X + row[place].X) / 2;
        }

        row.Insert(place, newcomer);
    }

    // The place just after a person and the husbands or wives standing right of them.
    private int AfterPartners(List<Person> row, int index)
    {
        int place = index + 1;
        while (place < row.Count && ArePartners(row[index], row[place]))
        {
            place++;
        }

        return place;
    }

    // The place by birth among the brothers and sisters already in the row, or null when there is none.
    private int? AmongSiblings(List<Person> row, Person newcomer, Predicate<Person> isSibling)
    {
        int last = -1;
        for (int i = 0; i < row.Count; i++)
        {
            if (!isSibling(row[i]))
            {
                continue;
            }

            bool besidePartner = i > 0 && ArePartners(row[i - 1], row[i]);
            if (!besidePartner && CharacterBook.CompareByBirth(newcomer.Character, row[i].Character) < 0)
            {
                return i;  // before the first one born later, but never between husband and wife
            }

            last = i;
        }

        return last < 0 ? null : EndOfGroup(row, last);
    }

    // The first brother or sister shown: on the side without husband or wife, left when both sides are free.
    private int BesideSibling(List<Person> row, Person by)
    {
        int index = row.IndexOf(by);
        bool partnerOnLeft = index > 0 && ArePartners(row[index - 1], by);
        bool partnerOnRight = index + 1 < row.Count && ArePartners(row[index + 1], by);
        if (!partnerOnLeft)
        {
            return index;
        }

        return partnerOnRight ? EndOfGroup(row, index) : index + 1;
    }

    // Beside the other parent when they are shown in this row, else null.
    private int? BesideOtherParent(List<Person> row, Person newcomer, Person child)
    {
        bool isFather = newcomer.Id == child.Character.FatherId;
        bool isMother = newcomer.Id == child.Character.MotherId;
        string? other = isFather ? child.Character.MotherId : child.Character.FatherId ?? child.Character.MotherId;
        int index = other == null ? -1 : row.FindIndex(person => person.Id == other);
        if (index < 0)
        {
            return null;
        }

        bool partnerOnLeft = index > 0 && ArePartners(row[index - 1], row[index]);
        return isFather && !isMother && !partnerOnLeft ? index : AfterPartners(row, index);
    }

    // The place in a row above or below "x", moved to the nearer end when it
    // would cut a couple or brothers and sisters in two.
    private int PlaceAt(List<Person> row, double x)
    {
        int place = 0;
        while (place < row.Count && row[place].X <= x)
        {
            place++;
        }

        if (place == 0 || place == row.Count || !BelongTogether(row[place - 1], row[place]))
        {
            return place;
        }

        int before = place;
        while (before > 0 && BelongTogether(row[before - 1], row[before]))
        {
            before--;
        }

        int after = EndOfGroup(row, place);
        return x - row[before].X < row[after - 1].X - x ? before : after;
    }

    // The place after the last person of the group someone stands in.
    private int EndOfGroup(List<Person> row, int index)
    {
        int place = index + 1;
        while (place < row.Count && BelongTogether(row[place - 1], row[place]))
        {
            place++;
        }

        return place;
    }

    private bool BelongTogether(Person first, Person second)
    {
        return ArePartners(first, second) || ShareAParent(first, second);
    }

    private static bool IsChildOf(Person person, Person parent)
    {
        Character character = person.Character;
        if (character.FatherId == parent.Id || character.MotherId == parent.Id)
        {
            return true;
        }

        foreach (string adoptiveId in character.AdoptiveParentIds)
        {
            if (adoptiveId == parent.Id)
            {
                return true;
            }
        }

        return false;
    }
}
