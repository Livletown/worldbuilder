// LineWorld.cs
//
// WHAT: the people as they are while a line is being made: the book so far, who
// was made in this run, who was a head, and how good the result is.
//
// ATTEMPTS: some draws lead to a dead end (an event asks for a child heir, and
// the ruler drawn is seventy). The generators then try again from a copy
// (CopyFor) with other random numbers, and keep the copy with the fewest
// Faults. A copy is cheap: the book never changes in place, so both share it.
//
// ONLY PEOPLE MADE HERE MAY CHANGE: MayChange is false for everyone who was
// on the map before the run.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MainLines;

/// <summary>The people while a line is being made (see the file header).</summary>
internal sealed class LineWorld
{
    private readonly HashSet<string> made;
    private readonly HashSet<string> heads;
    private readonly HashSet<string> settled;  // the heads whose family is made
    private readonly HashSet<string> served;   // see HadTheirTurn
    private readonly List<string> notes;
    private readonly List<ParentLink> newParents = new List<ParentLink>();

    /// <summary>Starts from the people of the map.</summary>
    /// <param name="map">The map's characters.</param>
    /// <param name="book">Those of them who can matter (SmallBook.cs).</param>
    /// <param name="settings">The choices.</param>
    /// <param name="random">The random numbers.</param>
    public LineWorld(CharacterBook map, CharacterBook book, LineSettings settings, SeededRandom random)
        : this(map, book, settings, random, new SpouseFinder(map, settings), new HashSet<string>(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal),
            new HashSet<string>(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal), new List<string>())
    {
    }

    private LineWorld(CharacterBook map, CharacterBook book, LineSettings settings, SeededRandom random, SpouseFinder spouses, HashSet<string> made, HashSet<string> heads, HashSet<string> settled,
        HashSet<string> served, List<string> notes)
    {
        Map = map;
        Book = book;
        Settings = settings;
        Spouses = spouses;
        Random = random;
        this.made = made;
        this.heads = heads;
        this.settled = settled;
        this.served = served;
        this.notes = notes;
        Maker = new PersonMaker(settings.Numbers, random, settings.Names, settings.PickedList, 0, ValuesOfChild) { DifferentSiblings = true };
    }

    /// <summary>The characters so far.</summary>
    public CharacterBook Book { get; private set; }

    /// <summary>The choices; a tree of houses changes them from one house to the next.</summary>
    public LineSettings Settings { get; set; }

    /// <summary>The last year of the history: nobody marries or is born after it (their deaths may come later).</summary>
    public double LastYear { get; init; } = double.PositiveInfinity;

    /// <summary>The whole map before the run: Book may hold only a part of it (SmallBook.cs).</summary>
    public CharacterBook Map { get; }

    /// <summary>Finds husbands and wives who belong to a dynasty.</summary>
    public SpouseFinder Spouses { get; private init; }

    /// <summary>People of the map who are waited for elsewhere, such as someone who takes a throne in an event: nobody marries them.</summary>
    public IReadOnlyCollection<string> Reserved { get; init; } = new List<string>();

    /// <summary>Dynasties already made that die out in a given year: they get no new member, and no husband comes from them, whose children would live on in them.</summary>
    public HashSet<string> DyingOut { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// Someone of the map without children there, who gets some when they are a head: a child then inherits,
    /// although a grown-up brother would do. Null for nobody.
    /// </summary>
    public string? NeedsChildren { get; set; }

    /// <summary>Someone of the map who must stay without children: a relative inherits. Null for nobody. An event about their child wins over this.</summary>
    public string? StaysChildless { get; set; }

    /// <summary>Stops the work, also in the middle of a long line.</summary>
    public CancellationToken Stop { get; init; }

    /// <summary>The random numbers of this attempt.</summary>
    public SeededRandom Random { get; }

    /// <summary>Makes single people.</summary>
    public PersonMaker Maker { get; }

    /// <summary>How far the result is from what was asked: 0 is perfect; 100 or more means that an event could not happen.</summary>
    public int Faults { get; private set; }

    /// <summary>Remarks for the user.</summary>
    public IReadOnlyList<string> Notes
    {
        get { return notes; }
    }

    /// <summary>A copy to try something with other random numbers; this one stays as it is.</summary>
    /// <param name="seed">The seed of the copy.</param>
    /// <returns>The copy, without faults so far.</returns>
    public LineWorld CopyFor(long seed)
    {
        return new LineWorld(Map, Book, Settings, new SeededRandom(seed), Spouses, new HashSet<string>(made, StringComparer.Ordinal),
            new HashSet<string>(heads, StringComparer.Ordinal), new HashSet<string>(settled, StringComparer.Ordinal),
            new HashSet<string>(served, StringComparer.Ordinal), new List<string>(notes))
        {
            LastYear = LastYear,
            Stop = Stop,
            Reserved = Reserved,
            DyingOut = DyingOut,
            NeedsChildren = NeedsChildren,
            StaysChildless = StaysChildless,
        };
    }

    /// <summary>Counts something that is not as asked.</summary>
    /// <param name="weight">How bad it is.</param>
    public void AddFault(int weight)
    {
        Faults += weight;
    }

    /// <summary>Adds a remark for the user, once.</summary>
    /// <param name="note">A whole sentence.</param>
    public void AddNote(string note)
    {
        if (note.Length > 0 && !notes.Contains(note))
        {
            notes.Add(note);
        }
    }

    /// <summary>The person as they are now.</summary>
    /// <param name="id">Their ID, someone of the book.</param>
    /// <returns>The person.</returns>
    public Character Person(string id)
    {
        return Book.Find(id) ?? throw new InvalidOperationException("Unknown person '" + id + "'.");
    }

    /// <summary>Their year of birth; the generators only choose heads who have one.</summary>
    /// <param name="id">Their ID.</param>
    /// <returns>The number.</returns>
    public double BirthOf(string id)
    {
        return Person(id).Birth.Number ?? 0;
    }

    /// <summary>Adds new people, with their marriage when they come as a couple.</summary>
    /// <param name="people">The new people, parents first.</param>
    /// <param name="marriage">A new marriage, or null.</param>
    public void Add(IReadOnlyList<Character> people, Marriage? marriage = null)
    {
        Book = Book.WithMany(people, marriage == null ? new List<Marriage>() : new List<Marriage> { marriage });
        foreach (Character person in people)
        {
            made.Add(person.Id);
        }

        AddNote(Maker.Note);
    }

    /// <summary>
    /// Marries two people. When one is of the map but not of this book, they come in with their
    /// ancestors, so that nobody marries a close relative by mistake.
    /// </summary>
    /// <param name="marriage">The marriage.</param>
    public void Marry(Marriage marriage)
    {
        List<Character> missing = new List<Character>();
        foreach (string id in new[] { marriage.FirstId, marriage.SecondId })
        {
            foreach (string relative in Kinship.AncestorsOf(Map, id, int.MaxValue).Keys)
            {
                if (Book.Find(relative) == null && !missing.Exists(known => known.Id == relative))
                {
                    missing.Add(Map.Find(relative)!);
                }
            }
        }

        Book = Book.WithMany(missing, new List<Marriage> { marriage });
    }

    /// <summary>Adds a new dynasty.</summary>
    /// <param name="lineage">The dynasty.</param>
    public void Add(Lineage lineage)
    {
        Book = Book.WithLineage(lineage);
    }

    /// <summary>Adds a reign, so that the next successions follow the parent who ruled (BloodLine.cs).</summary>
    /// <param name="holding">The holding.</param>
    public void Add(Holding holding)
    {
        Book = Book.WithHolding(holding);
    }

    /// <summary>Replaces someone made in this run by a changed version.</summary>
    /// <param name="person">The changed person.</param>
    public void Change(Character person)
    {
        if (!MayChange(person.Id))
        {
            throw new InvalidOperationException("Someone of the map must not change.");
        }

        Book = Book.WithChanged(person);
    }

    /// <summary>
    /// Gives parents to someone who had none: the one thing that may change for a
    /// person of the map, because it adds what was not known (subset 1.24).
    /// </summary>
    /// <param name="link">The new parents.</param>
    public void Link(ParentLink link)
    {
        Character child = Person(link.ChildId);
        Book = Book.WithChanged(child with { FatherId = link.FatherId ?? child.FatherId, MotherId = link.MotherId ?? child.MotherId });
        if (!MayChange(link.ChildId))
        {
            newParents.Add(link);  // someone made in this run is added with their parents
        }
    }

    /// <summary>Gives someone an adoptive parent (subset 1.26, which also writes it in the additions).</summary>
    /// <param name="link">Who adopts whom.</param>
    public void Adopt(AdoptionLink link)
    {
        Book = Book.WithAdoption(link);
    }

    /// <summary>Gives someone made in this run another year of death.</summary>
    /// <param name="id">Their ID.</param>
    /// <param name="death">The number.</param>
    public void SetDeath(string id, double death)
    {
        Change(Person(id) with { Death = new CharacterDate(death, "") });
    }

    /// <summary>True for the people made in this run.</summary>
    /// <param name="id">Their ID.</param>
    /// <returns>True or false.</returns>
    public bool MayChange(string id)
    {
        return made.Contains(id);
    }

    /// <summary>Notes that someone rules, or claims to rule, now: they are not in line again later (LineHeirs.cs).</summary>
    /// <param name="id">Their ID.</param>
    public void TakesTheirTurn(string id)
    {
        served.Add(id);
    }

    /// <summary>
    /// True for someone who already was a head in this run, of a throne or of the line that claims it:
    /// they inherit neither a second time, nor in both lines at once. Only an event can bring them back.
    /// </summary>
    /// <param name="id">Their ID.</param>
    /// <returns>True or false.</returns>
    public bool HadTheirTurn(string id)
    {
        return served.Contains(id);
    }

    /// <summary>
    /// True for someone alive at a number, as far as one can say: without a year
    /// of death on the map, they are taken to reach the longest lifespan.
    /// </summary>
    /// <param name="person">The person, who has a year of birth.</param>
    /// <param name="at">When.</param>
    /// <returns>True or false.</returns>
    public bool MayBeAlive(Character person, double at)
    {
        bool tooOld = person.Death.Number == null && at - person.Birth.Number > Settings.Numbers.LifespanMax;
        return !tooOld && LifeSpan.IsAliveAt(person, at);
    }

    /// <summary>Notes that someone is the head of a line, or will be: they may no longer die young.</summary>
    /// <param name="id">Their ID.</param>
    public void BecomesHead(string id)
    {
        heads.Add(id);
    }

    /// <summary>Notes that the family of a head is being made.</summary>
    /// <param name="id">Their ID.</param>
    /// <returns>False when it was made before.</returns>
    public bool Settles(string id)
    {
        return settled.Add(id);
    }

    /// <summary>True for someone who is, was or will be the head of a line.</summary>
    /// <param name="id">Their ID.</param>
    /// <returns>True or false.</returns>
    public bool IsHead(string id)
    {
        return heads.Contains(id);
    }

    // The people made in this run, parents before children.
    private List<Character> MadePeople()
    {
        return Book.Characters.Where(person => made.Contains(person.Id)).ToList();
    }

    /// <summary>What this run adds to a book: the dynasties, people and marriages that are not in it yet.</summary>
    /// <param name="map">The map's characters.</param>
    /// <returns>The additions, without offices.</returns>
    public BookAdditions AdditionsTo(CharacterBook map)
    {
        return new BookAdditions
        {
            Lineages = Book.Lineages.Where(lineage => map.FindLineage(lineage.Id) == null).ToList(),
            People = MadePeople(),
            Marriages = Book.Marriages.Where(marriage => map.FindMarriage(marriage.Id) == null).ToList(),
            Parents = newParents,
        };
    }

    // A child gets the culture, faith... of the father, else of the mother.
    private List<CharacterValue> ValuesOfChild(Character child)
    {
        Character? father = Book.Find(child.FatherId ?? (child.AdoptiveParentIds.Count > 0 ? child.AdoptiveParentIds[0] : null));
        Character? mother = Book.Find(child.MotherId);
        Character? first = father ?? mother;
        return first == null ? new List<CharacterValue>() : MapSpouses.ValuesAt(Book, first, mother, child.Birth.Number ?? 0);
    }
}
