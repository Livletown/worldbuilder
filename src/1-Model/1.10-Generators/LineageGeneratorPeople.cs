// LineageGeneratorPeople.cs
//
// WHAT: another part of the LineageGenerator class ("partial class": one
// class written in several files to keep each file short): making one
// couple's children, one child, and one spouse. The steps and the
// inferred choices are listed in LineageGenerator.cs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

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
        double previousBirth = couple.Married;
        bool tooLate = false;
        for (int number = 1; number <= count; number++)
        {
            if (made.Count + 2 > MostPeople)  // room for the child and a spouse
            {
                AddNote("Stopped at " + MostPeople.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)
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
                if (TooLateForChild(couple, birth))
                {
                    tooLate = true;
                    continue;
                }

                child = MakeChild(couple, birth);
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

    // No child once the mother is past the last child's age or dead, or
    // more than a year after the father's death.
    private bool TooLateForChild(Couple couple, double birth)
    {
        bool descendantIsMother = couple.Descendant.Sex == Sex.Female;
        double motherBirth = descendantIsMother ? couple.DescendantBirth : couple.PartnerBirth;
        double motherDeath = descendantIsMother ? couple.DescendantDeath : couple.PartnerDeath;
        double fatherDeath = descendantIsMother ? couple.PartnerDeath : couple.DescendantDeath;
        return birth - motherBirth > settings.LastChildAge || birth > motherDeath || birth > fatherDeath + 1;
    }

    // Step 2 of the file header: one new child born at "birth".
    private Character MakeChild(Couple couple, double birth)
    {
        bool adopted = random.Chance(settings.AdoptionPercent);
        bool outOfWedlock = !adopted && random.Chance(settings.OutOfWedlockPercent);
        Sex sex = random.Chance(50) ? Sex.Male : Sex.Female;
        bool diesYoung = random.Chance(settings.ChildDeathPercent);
        int age = diesYoung
            ? random.Between(0, Math.Max(0, settings.MarriageAgeMin - 1))
            : random.Between(settings.LifespanMin, settings.LifespanMax);

        bool descendantIsMother = couple.Descendant.Sex == Sex.Female;
        string fatherId = descendantIsMother ? couple.Partner.Id : couple.Descendant.Id;
        string motherId = descendantIsMother ? couple.Descendant.Id : couple.Partner.Id;
        Character child = new Character(StableIds.NewCharacterId(), "")
        {
            Sex = sex,
            Birth = new CharacterDate(birth, ""),
            Death = new CharacterDate(birth + age, ""),
            Values = startingValues,
        };
        if (adopted)
        {
            child = child with { AdoptiveParentIds = new List<string> { fatherId, motherId } };
        }
        else if (outOfWedlock)
        {
            // Only the descendant is a parent: the other one is not made.
            child = descendantIsMother
                ? child with { MotherId = motherId, OutOfWedlock = true }
                : child with { FatherId = fatherId, OutOfWedlock = true };
        }
        else
        {
            child = child with { FatherId = fatherId, MotherId = motherId };
        }

        // An adopted child joins the family's lineage as if born to the couple (inferred).
        string? lineageId = adopted
            ? LineageInheritance.LineageOfChild(book, fatherId, motherId, birth)
            : LineageInheritance.LineageOfChild(book, child.FatherId, child.MotherId, birth);
        child = child with { LineageId = lineageId };
        return child with { Name = FirstNameOf(child) };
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
        if (spouse == null || marriage == null)
        {
            if (!mustMarry && !random.Chance(settings.MarryPercent))
            {
                return null;
            }

            double married = descendantBirth + random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax);
            if (married >= descendantDeath)
            {
                if (!mustMarry)
                {
                    return null;  // died before the age of marrying
                }

                // The founder must marry (the couple is the start), but not after
                // their death: the wedding is moved to the year before it.
                married = Math.Max(descendantBirth + settings.MarriageAgeMin, descendantDeath - 1);
            }

            double spouseBirth = married - random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax);
            double spouseDeath = Math.Max(spouseBirth + random.Between(settings.LifespanMin, settings.LifespanMax), married + 1);
            spouse = new Character(StableIds.NewCharacterId(), "")
            {
                Sex = descendant.Sex == Sex.Female ? Sex.Male : Sex.Female,
                Birth = new CharacterDate(spouseBirth, ""),
                Death = new CharacterDate(spouseDeath, ""),
                LineageId = request.SpouseLineageId,
                Values = startingValues,
            };
            spouse = spouse with { Name = FirstNameOf(spouse) };
            bool spouseIsHusband = spouse.Sex == Sex.Male;
            marriage = new Marriage(StableIds.NewMarriageId(), spouseIsHusband ? spouse.Id : descendant.Id, spouseIsHusband ? descendant.Id : spouse.Id)
            {
                Married = new CharacterDate(married, ""),
            };
        }

        Add(spouseSlot, spouse);
        madeMarriages.Add((slot, marriage));
        batchMarriages.Add(marriage);
        double birth = spouse.Birth.Number ?? descendantBirth;
        double death = spouse.Death.Number ?? birth + settings.LifespanMax;
        double marriedAt = marriage.Married.Number ?? descendantBirth + settings.MarriageAgeMin;
        return new Couple(slot, descendant, descendantBirth, descendantDeath, spouse, birth, death, marriedAt, generation);
    }

    // A first name from the lists (NamePicker); "" with a note when no list gives one.
    private string FirstNameOf(Character person)
    {
        GeneratedName name = NamePicker.FirstName(request.Names, book, person, request.ShownNumber, random, pickedList: request.PickedList);
        if (name.Name == null)
        {
            AddNote("Some people have no name: " + name.Reason);
            return "";
        }

        return name.Name;
    }

    // A note said once, however often it happens.
    private void AddNote(string note)
    {
        if (!notes.Contains(note))
        {
            notes.Add(note);
        }
    }
}
