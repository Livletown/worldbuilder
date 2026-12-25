// FamilySetGenerator.cs
//
// WHAT: makes SEVERAL FAMILIES AT ONCE, which marry into each other (the
// project owner's request, 0.54.0). It changes nothing in the map: it
// returns a FamilySet for the preview, and "Keep" adds it with one command
// (AddFamilyCommand, 1.5).
//
// HOW, STEP BY STEP (the numbers come from LineageSettings and FamilySetRequest):
//   1. each family gets a new lineage and a founding couple: the founder,
//      who belongs to the lineage, and a spouse from outside. The founder
//      is a man when children join the father's family, a woman when they
//      join the mother's (FamilySetFounders.cs);
//   2. ALL the families advance together, one generation at a time: first
//      every couple has its children (the same rules as in the lineage
//      generator: PersonMaker.cs);
//   3. then the grown-up children of that generation marry
//      (FamilySetMarriages.cs): some look for a spouse in another of the
//      families, the others marry someone new from outside. These couples
//      have the children of the next generation.
//
// WHY ALL FAMILIES ADVANCE TOGETHER: two people can only marry when both
// have been made, so the families cannot be made one after the other.
//
// REPEATABLE: all chances come from SeededRandom, always drawn in the same
// order, so the same seed, choices, map and name lists make the same
// families (only the IDs differ).
//
// SPEED: the new people join the book once per generation
// (CharacterBook.WithMany), because the book checks its rules each time.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Makes several families that marry into each other (see the file header).</summary>
public sealed partial class FamilySetGenerator
{
    /// <summary>The most people one run makes; past it the run stops and says so.</summary>
    public const int MostPeople = LineageGenerator.MostPeople;

    private readonly FamilySetRequest request;
    private readonly LineageSettings settings;
    private readonly SeededRandom random;
    private readonly PersonMaker people;
    private readonly List<FamilyOfSet> families = new List<FamilyOfSet>();
    private readonly List<Character> made = new List<Character>();
    private readonly List<Marriage> madeMarriages = new List<Marriage>();
    private readonly List<MarriageBetweenFamilies> between = new List<MarriageBetweenFamilies>();
    private readonly List<Character> batch = new List<Character>();
    private readonly List<Marriage> batchMarriages = new List<Marriage>();

    // Lineage ID -> the character values (culture...) of that family's members.
    private readonly Dictionary<string, List<CharacterValue>> valuesByLineage = new Dictionary<string, List<CharacterValue>>(StringComparer.Ordinal);
    private CharacterBook book;

    private FamilySetGenerator(FamilySetRequest request)
    {
        this.request = request;
        settings = request.Settings.Checked();
        random = new SeededRandom(request.Seed);
        book = request.Book;

        // Everyone made has a birth number, so the number of the date shown is never looked at: 0.
        people = new PersonMaker(settings, random, request.Names, request.PickedList, 0, ValuesOf);
    }

    /// <summary>Makes the families (see the file header).</summary>
    /// <param name="request">The choices, numbers, seed and name lists.</param>
    /// <returns>The families, for the preview.</returns>
    public static FamilySet Generate(FamilySetRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new FamilySetGenerator(request).Make();
    }

    // A couple whose children are made next.
    private sealed record Couple(ParentPair Parents, double Married);

    private FamilySet Make()
    {
        List<Couple> couples = MakeFoundingCouples();  // FamilySetFounders.cs
        AddBatchToBook();
        for (int generation = 1; generation <= settings.Generations && couples.Count > 0; generation++)
        {
            List<Character> children = new List<Character>();
            foreach (Couple couple in couples)
            {
                MakeChildren(couple, children);
            }

            AddBatchToBook();
            couples = MarryGeneration(children);  // FamilySetMarriages.cs
            AddBatchToBook();
        }

        if (foundNobody > 0)
        {
            people.AddNote(foundNobody.ToString(CultureInfo.InvariantCulture)
                + " looked for a spouse in another family but found nobody free, of a fitting age and not too closely related. More families give more choice.");
        }

        return new FamilySet(request.Seed, families, made, madeMarriages, between, book, people.Note);
    }

    // Step 2 of the file header: the children of one couple, added to "children".
    private void MakeChildren(Couple couple, List<Character> children)
    {
        int count = random.Between(settings.ChildrenMin, settings.ChildrenMax);
        double birth = couple.Married;

        // A child born out of wedlock keeps the parent who belongs to one of the
        // families, or, when both do, the one whose family children join.
        bool fatherInFamily = couple.Parents.Father.LineageId != null;
        bool motherInFamily = couple.Parents.Mother.LineageId != null;
        bool motherIsKept = motherInFamily && (request.Rule == LineageRule.Mother || !fatherInFamily);
        for (int number = 1; number <= count; number++)
        {
            // Room for this child, and for a spouse for them and for each child already made in this generation.
            if (made.Count + children.Count + 2 > MostPeople)
            {
                people.AddNote("Stopped at " + MostPeople.ToString("N0", CultureInfo.InvariantCulture)
                    + " people: lower the families, the generations or the children per couple.");
                return;
            }

            birth += random.Between(settings.YearsBetweenChildrenMin, settings.YearsBetweenChildrenMax);
            if (people.TooLateForChild(couple.Parents, birth))
            {
                return;
            }

            Character child = people.MakeChild(book, couple.Parents, motherIsKept, birth);
            children.Add(child);
            Add(child);
        }
    }

    // Records a new person (in the result and in the next batch).
    private void Add(Character person)
    {
        made.Add(person);
        batch.Add(person);
    }

    // Records a marriage and returns the couple, whose children come next.
    private Couple AddMarriage(Character one, Character other, double married, out Marriage marriage)
    {
        marriage = PersonMaker.MakeMarriage(one, other, married);
        madeMarriages.Add(marriage);
        batchMarriages.Add(marriage);
        Character father = one.Sex == Sex.Male ? one : other;
        Character mother = one.Sex == Sex.Male ? other : one;
        return new Couple(new ParentPair(father, DeathOf(father), mother, BirthOf(mother), DeathOf(mother)), married);
    }

    // The people made since the last call join the book, so that their
    // children find them (lineage rule, names after ancestors, kinship).
    private void AddBatchToBook()
    {
        if (batch.Count == 0 && batchMarriages.Count == 0)
        {
            return;
        }

        book = book.WithMany(batch, batchMarriages);
        batch.Clear();
        batchMarriages.Clear();
    }

    // The character values of a family's members (none for people of no family).
    private IReadOnlyList<CharacterValue> ValuesOf(string? lineageId)
    {
        return lineageId != null && valuesByLineage.TryGetValue(lineageId, out List<CharacterValue>? values)
            ? values
            : new List<CharacterValue>();
    }

    // Everyone made here has a birth and a death number (PersonMaker.cs).
    private static double BirthOf(Character person)
    {
        return person.Birth.Number!.Value;
    }

    private static double DeathOf(Character person)
    {
        return person.Death.Number!.Value;
    }
}
