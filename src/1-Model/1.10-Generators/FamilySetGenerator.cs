// FamilySetGenerator.cs
//
// WHAT: makes SEVERAL FAMILIES AT ONCE, which marry into each other (the
// project owner's request, 0.54.0). It changes nothing in the map: it
// returns a FamilySet for the preview, and "Keep" adds it with one command
// (AddFamilyCommand, 1.5).
//
// HOW, STEP BY STEP (the numbers come from LineageSettings and FamilySetRequest):
//   0. each ancestor chosen in the map begins a family with their spouse
//      (FamilySetAncestors.cs);
//   1. each NEW family gets a new lineage and a founding couple: the founder,
//      who belongs to the lineage, and a spouse from outside. The founder
//      is a man when children join the father's family, a woman when they
//      join the mother's (FamilySetFounders.cs);
//   2. ALL the families advance together, one generation at a time: first
//      every couple has its children (the same rules as in the lineage
//      generator: PersonMaker.cs);
//   3. then the grown-up children of that generation marry
//      (FamilySetMarriages.cs): some look for a spouse in another of the
//      families, the others marry someone of the map's families the user
//      ticked (MapSpouses.cs) or someone new. These couples
//      have the children of the next generation.
//
// WITH ANCESTORS CHOSEN IN THE MAP, who may have lived at different times,
// steps 2 and 3 follow the years instead (FamilySetTimeline.cs).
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

    private readonly MapSpouses mapSpouses;
    private readonly List<Character> joined = new List<Character>();
    private readonly List<AncestorCouple> ancestors;
    private readonly SpouseDynasties spouseDynasties;
    private readonly List<Lineage> spouseLineages = new List<Lineage>();
    private CharacterBook book;

    private FamilySetGenerator(FamilySetRequest request)
    {
        this.request = request;
        settings = request.Settings.Checked();
        random = new SeededRandom(request.Seed);
        book = request.Book;

        // Everyone made has a birth number, so the number of the date shown is never looked at: 0.
        people = new PersonMaker(settings, random, request.Names, request.PickedList, 0, ValuesOf);
        ancestors = AncestorCouples.Of(book, request.AncestorIds);
        mapSpouses = new MapSpouses(book, settings, random, request.MapFamilyIds, request.MapFamiliesPercent, request.AvoidedKinship, ReservedPeople());
        spouseDynasties = new SpouseDynasties(request.Spouses, settings, new DynastyNaming(request.Names, request.PickedList, request.Label, request.Rule), book);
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
        List<Couple> founding = MakeAncestorCouples(ancestors.Count > FamilySetRequest.MostFamilies ? ancestors.GetRange(0, FamilySetRequest.MostFamilies) : ancestors);  // FamilySetAncestors.cs
        founding.AddRange(MakeFoundingCouples());  // FamilySetFounders.cs
        AddBatchToBook();
        List<Character> lastGeneration = ancestors.Count > 0
            ? AdvanceByYears(founding)  // FamilySetTimeline.cs
            : AdvanceByGenerations(founding);
        if (foundNobody > 0)
        {
            people.AddNote(foundNobody.ToString(CultureInfo.InvariantCulture)
                + " looked for a spouse in another family but found nobody free, of a fitting age and not too closely related. More families give more choice.");
        }

        if (mapSpouses.Note.Length > 0)
        {
            people.AddNote(mapSpouses.Note);
        }

        return new FamilySet(request.Seed, families, made, joined, madeMarriages, between, familyOf, AncestryOf(lastGeneration), spouseLineages, book, people.Note);
    }

    // Steps 2 and 3 of the file header, for families that all begin at the
    // same time; returns the people of the last generation.
    private List<Character> AdvanceByGenerations(List<Couple> couples)
    {
        List<Character> lastGeneration = new List<Character>();
        for (int generation = 1; generation <= settings.Generations && couples.Count > 0; generation++)
        {
            List<Character> children = new List<Character>();
            foreach (Couple couple in couples)
            {
                MakeChildren(couple, children, 0);
            }

            AddBatchToBook();
            if (children.Count > 0)
            {
                lastGeneration = children;
            }

            couples = MarryGeneration(children);  // FamilySetMarriages.cs
            AddBatchToBook();
        }

        return lastGeneration;
    }

    // The ancestors and their spouses are not given to anyone else.
    private HashSet<string> ReservedPeople()
    {
        HashSet<string> reserved = new HashSet<string>(StringComparer.Ordinal);
        foreach (AncestorCouple ancestor in ancestors)
        {
            reserved.Add(ancestor.Founder.Id);
            if (ancestor.Partner != null)
            {
                reserved.Add(ancestor.Partner.Id);
            }
        }

        return reserved;
    }

    // Step 2 of the file header: the children of one couple, added to
    // "children". "Waiting" counts others who may still need a new spouse.
    private void MakeChildren(Couple couple, List<Character> children, int waiting)
    {
        int count = random.Between(settings.ChildrenMin, settings.ChildrenMax);
        double birth = couple.Married;

        // A child born out of wedlock keeps the parent who belongs to one of the
        // families, or, when both do, the one whose family children join.
        bool fatherInFamily = familyOf.ContainsKey(couple.Parents.Father.Id);
        bool motherInFamily = familyOf.ContainsKey(couple.Parents.Mother.Id);
        bool motherIsKept = motherInFamily && (request.Rule == LineageRule.Mother || !fatherInFamily);
        for (int number = 1; number <= count; number++)
        {
            // Room for this child, and for a spouse for them and for each child already made in this generation.
            if (made.Count + children.Count + waiting + 2 > MostPeople)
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
            familyOf[child.Id] = FamilyOfChild(child);  // FamilySetAncestors.cs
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
        return CoupleOf(one, other, married);
    }

    private Couple CoupleOf(Character one, Character other, double married)
    {
        // An ancestor of unknown sex marries a woman, and is then the father.
        bool oneIsFather = one.Sex == Sex.Male || (one.Sex != Sex.Female && other.Sex != Sex.Male);
        Character father = oneIsFather ? one : other;
        Character mother = oneIsFather ? other : one;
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

    // The character values of a new child: those of their family, or of the
    // family of the map they join because a parent comes from it.
    private IReadOnlyList<CharacterValue> ValuesOf(Character child)
    {
        return mapSpouses.ValuesOf(child.LineageId) ?? valuesOfFamily[FamilyOfChild(child)];
    }

    // Everyone made here has a birth and a death number (PersonMaker.cs);
    // people of the map may have none: the ancestors' birth is then typed by
    // the user, their spouse is taken to be as old as they are, and a life
    // lasts the longest lifespan.
    private double BirthOf(Character person)
    {
        return person.Birth.Number ?? spouseBirths.GetValueOrDefault(person.Id, request.AncestorBirthIfUnknown);
    }

    private double DeathOf(Character person)
    {
        return person.Death.Number ?? BirthOf(person) + settings.LifespanMax;
    }
}
