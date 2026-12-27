// LineageGeneratorPeople.cs
//
// WHAT: another part of the LineageGenerator class ("partial class": one
// class written in several files to keep each file short): making one
// couple's children and one spouse, each in their slot. The steps and the
// inferred choices are listed in LineageGenerator.cs; one single person is
// made by PersonMaker.cs, shared with the generator of several families.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Makes the descendants of one couple (see LineageGenerator.cs).</summary>
public sealed partial class LineageGenerator
{
    // Step 1 of the file header: the children of one couple, then a spouse
    // for each grown-up child, whose couple goes into "next".
    private void MakeChildren(Couple couple, int generation, List<Couple> next)
    {
        string prefix = couple.Slot.Length == 0 ? "" : couple.Slot + ".";
        int count = random.Between(settings.ChildrenMin, settings.ChildrenMax);
        count = Math.Max(count, HighestKeptChild(prefix));  // kept children always have their place
        ParentPair parents = ParentsOf(couple);
        bool descendantIsMother = couple.Descendant.Sex == Sex.Female;
        double previousBirth = couple.Married;
        bool tooLate = false;
        for (int number = 1; number <= count; number++)
        {
            if (made.Count + 2 > MostPeople)  // room for the child and a spouse
            {
                people.AddNote("Stopped at " + MostPeople.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)
                    + " people: lower the generations or the children per couple.");
                return;
            }

            string slot = prefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Character? child = KeptIn(slot);
            if (child == null)
            {
                if (tooLate)
                {
                    continue;  // only kept children may still come
                }

                double birth = previousBirth + random.Between(settings.YearsBetweenChildrenMin, settings.YearsBetweenChildrenMax);
                if (people.TooLateForChild(parents, birth))
                {
                    tooLate = true;
                    continue;
                }

                child = people.MakeChild(book, parents, descendantIsMother, birth);
            }

            double childBirth = child.Birth.Number ?? previousBirth;
            previousBirth = Math.Max(previousBirth, childBirth);
            Add(slot, child);
            double childDeath = child.Death.Number ?? childBirth + settings.LifespanMax;
            Couple? married = MakeSpouse(slot, child, childBirth, childDeath, generation, mustMarry: false);
            if (married != null && generation < settings.Generations)
            {
                next.Add(married);
            }
        }
    }

    // Who is the father and who the mother (a descendant of unknown sex counts as the father).
    private static ParentPair ParentsOf(Couple couple)
    {
        return couple.Descendant.Sex == Sex.Female
            ? new ParentPair(couple.Partner, couple.PartnerDeath, couple.Descendant, couple.DescendantBirth, couple.DescendantDeath)
            : new ParentPair(couple.Descendant, couple.DescendantDeath, couple.Partner, couple.PartnerBirth, couple.PartnerDeath);
    }

    // Step 3 of the file header: maybe a spouse for the descendant in
    // "slot" (always for the founder without one); returns the new couple,
    // or null when the descendant does not marry.
    private Couple? MakeSpouse(string slot, Character descendant, double descendantBirth, double descendantDeath,
        int generation, bool mustMarry)
    {
        string spouseSlot = slot.Length == 0 ? GeneratedFamily.FounderSpouseSlot : slot + "s";
        Character? spouse = KeptIn(spouseSlot);
        Marriage? marriage = spouse == null ? null : request.Previous!.MarriageOf(slot);
        bool isFromMap = spouse != null && request.Book.Find(spouse.Id) != null;
        if (spouse == null || marriage == null)
        {
            if (!mustMarry && !random.Chance(settings.MarryPercent))
            {
                return null;
            }

            (Character Spouse, double Married)? match = mapSpouses.Find(book, descendant, descendantBirth, descendantDeath)
                ?? MakeNewSpouse(descendant, descendantBirth, descendantDeath, mustMarry);
            if (match == null)
            {
                return null;
            }

            spouse = match.Value.Spouse;
            isFromMap = request.Book.Find(spouse.Id) != null;
            marriage = PersonMaker.MakeMarriage(descendant, spouse, match.Value.Married);
        }

        KeepLineageOf(spouse);
        if (isFromMap)
        {
            joined.Add((spouseSlot, spouse));
            if (spouse.LineageId != founderLineageId)
            {
                mapSpouses.RememberValues(spouse, marriage.Married.Number ?? descendantBirth, startingValues);
            }
        }
        else
        {
            Add(spouseSlot, spouse);
        }

        madeMarriages.Add((slot, marriage));
        batchMarriages.Add(marriage);
        double birth = spouse.Birth.Number ?? descendantBirth;
        double death = spouse.Death.Number ?? birth + settings.LifespanMax;
        double marriedAt = marriage.Married.Number ?? descendantBirth + settings.MarriageAgeMin;
        return new Couple(slot, descendant, descendantBirth, descendantDeath, spouse, birth, death, marriedAt, generation);
    }

    // A new person who marries the descendant, and the number of the wedding;
    // null when the descendant dies before it (the founder marries anyway).
    private (Character Spouse, double Married)? MakeNewSpouse(Character descendant, double birth, double death, bool mustMarry)
    {
        double married = birth + random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax);
        if (married >= death)
        {
            if (!mustMarry)
            {
                return null;  // died before the age of marrying
            }

            // The founder must marry (the couple is the start), but not after
            // their death: the wedding is moved to the year before it.
            married = Math.Max(birth + settings.MarriageAgeMin, death - 1);
        }

        Sex spouseSex = descendant.Sex == Sex.Female ? Sex.Male : Sex.Female;
        SpouseOrigin origin = spouseDynasties.MayGiveOne(book, descendant, isAncestor: mustMarry) && spouseDynasties.IsWanted(random)
            ? spouseDynasties.Choose(book, descendant, married, random)
            : SpouseOrigin.Nowhere;
        if (origin.Made != null)
        {
            AddLineage(origin.Made);
        }

        if (origin.Note.Length > 0)
        {
            people.AddNote(origin.Note);
        }

        IReadOnlyList<CharacterValue> values = origin.Values ?? ValuesOf(descendant.LineageId);
        return (people.MakeGrownUp(book, spouseSex, married, origin.DynastyId, values), married);
    }

    private void AddLineage(Lineage lineage)
    {
        madeLineages.Add(lineage);
        book = book.WithLineage(lineage);
    }

    // A spouse kept from the previous try brings the dynasty that was made for them.
    private void KeepLineageOf(Character spouse)
    {
        Lineage? made = spouse.LineageId != null && book.FindLineage(spouse.LineageId) == null ? request.Previous?.Preview.FindLineage(spouse.LineageId) : null;
        if (made != null)
        {
            AddLineage(made);
        }
    }
}
