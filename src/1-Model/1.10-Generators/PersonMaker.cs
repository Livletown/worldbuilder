// PersonMaker.cs
//
// WHAT: makes ONE new person at a time: a couple's child, or a grown-up who
// comes from outside (a spouse, or the founder of a new family). It draws
// their sex, birth, death, marks (adopted, born out of wedlock) and first
// name from the numbers of LineageSettings.
//
// WHY ITS OWN CLASS: two generators need the very same people: the lineage
// generator (LineageGenerator.cs, descendants of one couple) and the
// generator of several families (FamilySetGenerator.cs). Written once, a
// child follows the same rules in both.
//
// THE ORDER OF THE DRAWS MATTERS: every chance comes from the same
// SeededRandom, so drawing in another order would turn every seed the user
// wrote down into another family. A test keeps this order
// (Families_noted_by_their_seed_stay_the_same_in_later_versions).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Generators;

/// <summary>A couple who may have children, with the numbers that end their childbearing years.</summary>
/// <param name="Father">The father.</param>
/// <param name="FatherDeath">The father's death number (known or assumed).</param>
/// <param name="Mother">The mother.</param>
/// <param name="MotherBirth">The mother's birth number (known or assumed).</param>
/// <param name="MotherDeath">The mother's death number (known or assumed).</param>
internal sealed record ParentPair(Character Father, double FatherDeath, Character Mother, double MotherBirth, double MotherDeath);

/// <summary>Makes new people, one at a time (see the file header).</summary>
internal sealed class PersonMaker
{
    private readonly LineageSettings settings;
    private readonly SeededRandom random;
    private readonly NameLibrary names;
    private readonly NameList? pickedList;
    private readonly double shownNumber;
    private readonly Func<Character, IReadOnlyList<CharacterValue>> valuesOf;
    private readonly List<string> notes = new List<string>();
    private readonly List<Character> named = new List<Character>();  // see DifferentSiblings

    /// <summary>Prepares a maker of people for one run of a generator.</summary>
    /// <param name="settings">The numbers (already checked).</param>
    /// <param name="random">The random numbers of the run.</param>
    /// <param name="names">The name lists of this computer.</param>
    /// <param name="pickedList">The name list picked by hand, or null to choose it for each person.</param>
    /// <param name="shownNumber">The number of the date shown (see NameListChoice.ForCharacter).</param>
    /// <param name="valuesOf">Gives the character values (culture, religion...) of a new child, whose parents and lineage are already set.</param>
    public PersonMaker(LineageSettings settings, SeededRandom random, NameLibrary names, NameList? pickedList, double shownNumber,
        Func<Character, IReadOnlyList<CharacterValue>> valuesOf)
    {
        this.settings = settings;
        this.random = random;
        this.names = names;
        this.pickedList = pickedList;
        this.shownNumber = shownNumber;
        this.valuesOf = valuesOf;
    }

    /// <summary>The remarks for the user gathered so far, joined with spaces ("" for none).</summary>
    public string Note
    {
        get { return string.Join(" ", notes); }
    }

    /// <summary>Adds a remark for the user; the same one is said once, however often it happens.</summary>
    /// <param name="note">The remark, a whole sentence.</param>
    public void AddNote(string note)
    {
        if (!notes.Contains(note))
        {
            notes.Add(note);
        }
    }

    /// <summary>
    /// True when a couple can have no child at a number: the mother is past
    /// the last child's age or dead, or the father died more than a year before.
    /// </summary>
    /// <param name="parents">The couple.</param>
    /// <param name="birth">The number at which a child would be born.</param>
    /// <returns>True when it is too late.</returns>
    public bool TooLateForChild(ParentPair parents, double birth)
    {
        return birth - parents.MotherBirth > settings.LastChildAge || birth > parents.MotherDeath || birth > parents.FatherDeath + 1;
    }

    /// <summary>Makes one new child of a couple (maybe adopted, maybe born out of wedlock).</summary>
    /// <param name="book">The characters so far, with both parents (for the lineage's rule and the names after ancestors).</param>
    /// <param name="parents">The couple.</param>
    /// <param name="motherIsKept">Which parent a child born out of wedlock keeps: true for the mother, false for the father (the other one is unknown).</param>
    /// <param name="birth">The birth number.</param>
    /// <returns>The child.</returns>
    public Character MakeChild(CharacterBook book, ParentPair parents, bool motherIsKept, double birth)
    {
        bool adopted = random.Chance(settings.AdoptionPercent);
        bool outOfWedlock = !adopted && random.Chance(settings.OutOfWedlockPercent);
        Sex sex = random.Chance(50) ? Sex.Male : Sex.Female;
        bool diesYoung = random.Chance(settings.ChildDeathPercent);
        int age = diesYoung
            ? random.Between(0, Math.Max(0, settings.MarriageAgeMin - 1))
            : random.Between(settings.LifespanMin, settings.LifespanMax);

        string fatherId = parents.Father.Id;
        string motherId = parents.Mother.Id;
        Character child = new Character(StableIds.NewCharacterId(), "")
        {
            Sex = sex,
            Birth = new CharacterDate(birth, ""),
            Death = new CharacterDate(birth + age, ""),
        };
        if (adopted)
        {
            child = child with { AdoptiveParentIds = new List<string> { fatherId, motherId } };
        }
        else if (outOfWedlock)
        {
            // Only one parent is known: the other one is not made.
            child = motherIsKept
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
        child = child with { Values = valuesOf(child) };
        return child with { Name = FirstNameOf(book, child) };
    }

    /// <summary>
    /// Makes a child whose sex, birth and death are already decided (the heir a
    /// succession needs, subset 1.21); only the name is drawn.
    /// </summary>
    /// <param name="book">The characters so far, with the parents.</param>
    /// <param name="fatherId">The father's ID, or null when he is not known.</param>
    /// <param name="motherId">The mother's ID, or null when she is not known.</param>
    /// <param name="sex">The sex.</param>
    /// <param name="birth">The birth number.</param>
    /// <param name="death">The death number.</param>
    /// <returns>The child.</returns>
    public Character MakeDecidedChild(CharacterBook book, string? fatherId, string? motherId, Sex sex, double birth, double death)
    {
        Character child = new Character(StableIds.NewCharacterId(), "")
        {
            Sex = sex,
            Birth = new CharacterDate(birth, ""),
            Death = new CharacterDate(death, ""),
            FatherId = fatherId,
            MotherId = motherId,
            LineageId = LineageInheritance.LineageOfChild(book, fatherId, motherId, birth),
        };
        child = child with { Values = valuesOf(child) };
        return child with { Name = FirstNameOf(book, child) };
    }

    /// <summary>Makes a grown-up without known parents, old enough to marry at a number and alive then.</summary>
    /// <param name="book">The characters so far.</param>
    /// <param name="sex">Their sex.</param>
    /// <param name="married">The number of their wedding.</param>
    /// <param name="lineageId">Their lineage, or null for none.</param>
    /// <param name="values">Their character values.</param>
    /// <returns>The person.</returns>
    public Character MakeGrownUp(CharacterBook book, Sex sex, double married, string? lineageId, IReadOnlyList<CharacterValue> values)
    {
        double birth = married - random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax);
        double death = Math.Max(birth + random.Between(settings.LifespanMin, settings.LifespanMax), married + 1);
        Character person = new Character(StableIds.NewCharacterId(), "")
        {
            Sex = sex,
            Birth = new CharacterDate(birth, ""),
            Death = new CharacterDate(death, ""),
            LineageId = lineageId,
            Values = values,
        };
        return person with { Name = FirstNameOf(book, person) };
    }

    /// <summary>
    /// True to give another name than those of the brothers and sisters alive at the birth.
    /// The name of a child who died may be given again, as in many medieval families.
    /// False in "Families married at random", so that its old seeds still remake the same families.
    /// </summary>
    public bool DifferentSiblings { get; init; }

    /// <summary>The marriage of two people, the husband first.</summary>
    /// <param name="one">One spouse.</param>
    /// <param name="other">The other spouse.</param>
    /// <param name="married">The number of the wedding.</param>
    /// <returns>The new marriage.</returns>
    public static Marriage MakeMarriage(Character one, Character other, double married)
    {
        bool otherIsHusband = other.Sex == Sex.Male;
        return new Marriage(StableIds.NewMarriageId(), otherIsHusband ? other.Id : one.Id, otherIsHusband ? one.Id : other.Id)
        {
            Married = new CharacterDate(married, ""),
        };
    }

    // Asks the book for the family already there, and "named" for children of the same couple just
    // made: they are often put in the book all together, after the last one.
    private bool HasLivingSiblingCalled(CharacterBook book, Character person, string name)
    {
        List<Character> namesakes = named.FindAll(other => other.Name == name);
        foreach (string? parentId in new[] { person.FatherId, person.MotherId })
        {
            if (parentId != null)
            {
                namesakes.AddRange(book.ChildrenOf(parentId, adoptive: false).FindAll(child => child.Name == name));
            }
        }

        foreach (Character other in namesakes)
        {
            bool sameParent = (person.FatherId != null && other.FatherId == person.FatherId) || (person.MotherId != null && other.MotherId == person.MotherId);
            bool alive = other.Death.Number == null || person.Birth.Number == null || other.Death.Number > person.Birth.Number;
            if (other.Id != person.Id && sameParent && alive)
            {
                return true;
            }
        }

        return false;
    }

    // A first name from the lists (NamePicker); "" with a note when no list gives one.
    private string FirstNameOf(CharacterBook book, Character person)
    {
        GeneratedName name = NamePicker.FirstName(names, book, person, shownNumber, random, pickedList: pickedList);
        for (int tries = 0; DifferentSiblings && tries < 6 && name.Name != null && HasLivingSiblingCalled(book, person, name.Name); tries++)
        {
            name = NamePicker.FirstName(names, book, person, shownNumber, random, pickedList: pickedList);
        }

        if (name.Name == null)
        {
            AddNote("Some people have no name: " + name.Reason);
            return "";
        }

        if (DifferentSiblings)
        {
            named.Add(person with { Name = name.Name });
        }

        return name.Name;
    }
}
