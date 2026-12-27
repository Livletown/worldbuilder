// LineageGenerator.cs
//
// WHAT: the lineage generator (spec 5.2): makes the DESCENDANTS OF ONE
// COUPLE over N generations: children, their spouses (new people), birth
// and death numbers, and first names from the user's name lists. It
// changes nothing in the map: it returns a GeneratedFamily for the
// preview, and "Keep" adds it with one command (AddFamilyCommand, 1.5).
//
// THE COUPLE: an existing character (the "founder") and their spouse:
// the latest marriage of the founder that has no divorce; when there is
// none, the generator makes a spouse too (slot "S", see GeneratedFamily).
//
// HOW, GENERATION BY GENERATION (the numbers come from LineageSettings):
//   1. each couple has "children min to max" children; the first is born
//      "years between children" after the wedding, each next one the same
//      way after the previous; no child is born once the mother is past
//      the last child's age, or after the mother's death, or more than a
//      year after the father's death;
//   2. each child: adopted (the couple are adoptive parents), else maybe
//      born out of wedlock (only the descendant is a parent: the other
//      parent is not made), a sex (half and half), dies young or lives
//      "lifespan min to max" years, a lineage by the lineages' rule
//      (LineageInheritance, spec 1.4), a first name (NamePicker: sometimes
//      a parent's or grandparent's);
//   3. a grown-up child marries at the "share who marry": a new spouse of
//      the other sex, of a marriage age too, some of them from another
//      lineage (SpouseDynasties.cs); the couple then has
//      children in the next generation (LineageGeneratorPeople.cs). When
//      the user ticked families of the map, a share of the spouses are
//      their unmarried members instead (MapSpouses.cs).
// Each person is made by PersonMaker.cs.
// Every person made, except those who belong to a family of the map that
// was married into (MapSpouses.cs), gets the founder's character values (culture,
// religion...) as they were at the founder's birth (inferred from spec
// 5.2 "the couple's culture value"), so names come from the same list.
//
// REPEATABLE: all chances come from SeededRandom, always drawn in the same
// order, so the same seed, numbers, founder and lists make the same family (with
// families ticked: also the same ticks and the same unmarried people)
// (only the people's IDs differ). People locked in the preview are taken
// from the previous try instead of being drawn (GeneratedFamily.Expand).
//
// SPEED: the new people are added to the book once per generation
// (CharacterBook.WithMany), because the book checks its rules each time.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>What the lineage generator needs (see LineageGenerator).</summary>
public sealed record LineageRequest
{
    /// <summary>Creates a request.</summary>
    /// <param name="book">The map's characters (the founder must be among them).</param>
    /// <param name="founderId">The founder's ID.</param>
    /// <param name="settings">The numbers (checked by the generator).</param>
    /// <param name="seed">The seed: the same seed remakes the same family.</param>
    /// <param name="names">The name lists of this computer.</param>
    public LineageRequest(CharacterBook book, string founderId, LineageSettings settings, long seed, NameLibrary names)
    {
        Book = book ?? throw new ArgumentNullException(nameof(book));
        FounderId = founderId ?? throw new ArgumentNullException(nameof(founderId));
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Seed = seed;
        Names = names ?? throw new ArgumentNullException(nameof(names));
    }

    /// <summary>The map's characters.</summary>
    public CharacterBook Book { get; }

    /// <summary>The founder's ID.</summary>
    public string FounderId { get; }

    /// <summary>The numbers.</summary>
    public LineageSettings Settings { get; }

    /// <summary>The seed.</summary>
    public long Seed { get; }

    /// <summary>The name lists.</summary>
    public NameLibrary Names { get; }

    /// <summary>The founder's birth number when the founder has none (for example the date shown).</summary>
    public double FounderBirthIfUnknown { get; init; }

    /// <summary>The number of the date shown (for name lists of people without birth: unused by made people, who all have one).</summary>
    public double ShownNumber { get; init; }

    /// <summary>Whether new spouses come from a dynasty, and which one (MarryPeopleOfTheMap is not used: FamilyIds says whom to marry on the map).</summary>
    public SpouseChoices Spouses { get; init; } = SpouseChoices.WithoutDynasty;

    /// <summary>The word in front of the names of the dynasties made for them.</summary>
    public string Label { get; init; } = "";

    /// <summary>The lineage IDs of the families of the map whose unmarried members may be chosen as spouses (none: every spouse is new).</summary>
    public IReadOnlyCollection<string> FamilyIds { get; init; } = new List<string>();

    /// <summary>Of the people who marry, how many look for a spouse in FamilyIds, in % (0 to 100).</summary>
    public int FamiliesPercent { get; init; } = 50;

    /// <summary>
    /// Relatives who share an ancestor at most so many generations back may
    /// not marry (Kinship.cs): 2 avoids first cousins, 3 second cousins too.
    /// Closer relatives never marry (Kinship.AreCloseKin).
    /// </summary>
    public int AvoidedKinship { get; init; } = 1;

    /// <summary>The name list picked by hand for everyone made, or null to choose it for each person (NameListChoice).</summary>
    public NameList? PickedList { get; init; }

    /// <summary>The previous try, whose locked people are kept, or null.</summary>
    public GeneratedFamily? Previous { get; init; }

    /// <summary>The slots locked in the previous try (see GeneratedFamily.Expand).</summary>
    public IReadOnlyCollection<string> Locked { get; init; } = new List<string>();
}

/// <summary>Makes the descendants of one couple (see the file header).</summary>
public sealed partial class LineageGenerator
{
    /// <summary>The most people one run makes; past it the run stops and says so.</summary>
    public const int MostPeople = 5000;

    private readonly LineageRequest request;
    private readonly LineageSettings settings;
    private readonly SeededRandom random;
    private readonly HashSet<string> kept;
    private readonly List<(string Slot, Character Person)> made = new List<(string Slot, Character Person)>();
    private readonly List<(string Slot, Marriage Marriage)> madeMarriages = new List<(string Slot, Marriage Marriage)>();
    private readonly List<Character> batch = new List<Character>();
    private readonly List<Marriage> batchMarriages = new List<Marriage>();
    private readonly PersonMaker people;
    private CharacterBook book;
    private List<CharacterValue> startingValues = new List<CharacterValue>();
    private string? founderLineageId;
    private readonly MapSpouses mapSpouses;
    private readonly SpouseDynasties spouseDynasties;
    private readonly List<Lineage> madeLineages = new List<Lineage>();

    // The people of the map who marry in this run, with their slots.
    private readonly List<(string Slot, Character Person)> joined = new List<(string Slot, Character Person)>();

    private LineageGenerator(LineageRequest request)
    {
        this.request = request;
        settings = request.Settings.Checked();
        random = new SeededRandom(request.Seed);
        kept = request.Previous == null ? new HashSet<string>() : GeneratedFamily.Expand(request.Locked);
        book = request.Book;
        people = new PersonMaker(settings, random, request.Names, request.PickedList, request.ShownNumber, child => ValuesOf(child.LineageId));
        mapSpouses = new MapSpouses(book, settings, random, request.FamilyIds, request.FamiliesPercent, request.AvoidedKinship, ReservedPeople());
        DynastyNaming naming = new DynastyNaming(request.Names, request.PickedList, request.Label, LineageRule.Father);
        spouseDynasties = new SpouseDynasties(request.Spouses, settings, naming, book);
    }

    /// <summary>Makes a family (see the file header).</summary>
    /// <param name="request">The founder, numbers, seed, lists and locked people.</param>
    /// <returns>The family, for the preview.</returns>
    /// <exception cref="ArgumentException">When the founder is not in the book.</exception>
    public static GeneratedFamily Generate(LineageRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new LineageGenerator(request).Make();
    }

    // The couple whose children are made next. "Slot" is the descendant's
    // slot ("" for the founder); the partner is the spouse, existing or made.
    private sealed record Couple(string Slot, Character Descendant, double DescendantBirth, double DescendantDeath,
        Character Partner, double PartnerBirth, double PartnerDeath, double Married, int Generation);

    private GeneratedFamily Make()
    {
        Character founder = book.Find(request.FounderId)
            ?? throw new ArgumentException("The founder is no longer in the map.", nameof(request));
        founderLineageId = founder.LineageId;
        Couple? root = MakeRootCouple(founder);
        AddBatchToBook();
        List<Couple> current = new List<Couple>();
        if (root != null)
        {
            current.Add(root);
        }

        for (int generation = 1; generation <= settings.Generations && current.Count > 0; generation++)
        {
            List<Couple> next = new List<Couple>();
            foreach (Couple couple in current)
            {
                MakeChildren(couple, generation, next);
            }

            AddBatchToBook();
            current = next;
        }

        if (mapSpouses.Note.Length > 0)
        {
            people.AddNote(mapSpouses.Note);
        }

        return new GeneratedFamily(request.Seed, settings, founder.Id, made, joined, madeMarriages, madeLineages, book, people.Note);
    }

    // The founder and their spouse: the latest marriage without a divorce,
    // else a spouse made here (slot "S"); null, with a note, for a founder
    // who died before the youngest marriage age (nobody is made then).
    private Couple? MakeRootCouple(Character founder)
    {
        double founderBirth = founder.Birth.Number ?? request.FounderBirthIfUnknown;
        double founderDeath = founder.Death.Number ?? founderBirth + settings.LifespanMax;
        (Marriage? existing, Character? partner) = AncestorCouples.LatestMarriage(book, founder);
        startingValues = MapSpouses.ValuesAt(book, founder, partner, founderBirth);
        if (existing != null && partner != null)
        {
            double partnerBirth = partner.Birth.Number ?? founderBirth;
            double partnerDeath = partner.Death.Number ?? partnerBirth + settings.LifespanMax;
            double married = existing.Married.Number ?? founderBirth + random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax);
            return new Couple("", founder, founderBirth, founderDeath, partner, partnerBirth, partnerDeath, married, 0);
        }

        if (founderDeath <= founderBirth + settings.MarriageAgeMin)
        {
            people.AddNote(founder.ShownName + " died before the youngest marriage age: nobody was made.");
            return null;
        }

        return MakeSpouse("", founder, founderBirth, founderDeath, 0, mustMarry: true);
    }

    // The founder never marries their own descendant, and a locked spouse is
    // not given to somebody else.
    private HashSet<string> ReservedPeople()
    {
        HashSet<string> reserved = new HashSet<string>(StringComparer.Ordinal) { request.FounderId };
        foreach (string slot in kept)
        {
            Character? person = request.Previous?.InSlot(slot);
            if (person != null)
            {
                reserved.Add(person.Id);
            }
        }

        return reserved;
    }

    // The values of the people made: those of the family they belong to when
    // it was married into, else the founder's.
    private IReadOnlyList<CharacterValue> ValuesOf(string? lineageId)
    {
        return mapSpouses.ValuesOf(lineageId) ?? startingValues;
    }

    // The people made since the last call join the book, so that the next
    // generation finds its parents (lineage rule, names after ancestors).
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

    // Records a new person (in the result and in the next batch).
    private void Add(string slot, Character person)
    {
        made.Add((slot, person));
        batch.Add(person);
    }

    // The person kept from the previous try in this slot, or null.
    private Character? KeptIn(string slot)
    {
        if (request.Previous == null || !kept.Contains(slot))
        {
            return null;
        }

        return request.Previous.InSlot(slot);
    }

    // The highest child number kept under a couple: "2.3" kept under "2." gives 3.
    private int HighestKeptChild(string prefix)
    {
        int highest = 0;
        foreach (string slot in kept)
        {
            if (!slot.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            string rest = slot.Substring(prefix.Length);
            int digits = 0;
            while (digits < rest.Length && char.IsAsciiDigit(rest[digits]))
            {
                digits++;
            }

            if (digits > 0 && int.TryParse(rest.AsSpan(0, digits), out int number))
            {
                highest = Math.Max(highest, number);
            }
        }

        return highest;
    }
}
