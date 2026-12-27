// NextHolder.cs
//
// WHAT: the "next holder" generator (0.82.0, the project owner's request): who
// takes an office after the one who left it.
//   - LineOf: the living people who may succeed, the first in line first;
//   - Invent: a new person, for when nobody fits (HeirMaker.cs);
//   - Appoint: fills one vacancy after another, and gives the new people and
//     the holdings, for one command (AppointHoldersCommand, subset 1.5).
//
// WHO MAY SUCCEED: someone who is alive that year, old enough, of a sex that
// counts, and who does not already hold the office. Where the choice is not
// made in the family tree (a whole dynasty, an election), people without a
// birth year are left out: nothing says that they lived at that time.
//
// THE NEW HOLDER HAS NO TYPED END: they hold the office until they die
// (Holding.cs). "Generate all dates" can shorten it.
//
// The random numbers come from SeededRandom, so a test with a fixed seed gives
// the same people on every computer. Nothing here changes the map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Generators;

/// <summary>What filling some vacancies adds to the map.</summary>
/// <param name="People">The new people, each before those who descend from them.</param>
/// <param name="Holdings">The new holdings, in the order of time.</param>
/// <param name="Problem">Why it stopped early, or "" when all were filled.</param>
public sealed record Appointments(IReadOnlyList<Character> People, IReadOnlyList<Holding> Holdings, string Problem);

/// <summary>Finds or makes the next holder of an office (see the file header).</summary>
public static class NextHolder
{
    /// <summary>The living people who may take the seat, the first in line first.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="vacancy">The seat (Vacancy.Find).</param>
    /// <param name="law">The law of succession.</param>
    /// <param name="random">The random numbers (used by the elections only).</param>
    /// <returns>A new list; empty when nobody fits.</returns>
    public static List<Character> LineOf(CharacterBook book, Vacancy vacancy, SuccessionLaw law, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(vacancy);
        ArgumentNullException.ThrowIfNull(law);
        return LineOf(book, vacancy, law, random, StillOrLaterInOffice(book, vacancy));
    }

    /// <summary>
    /// The same, when the caller says who cannot take the seat. "Succession
    /// risks" (subset 1.17) looks at seats of the past: whoever really took one
    /// must stay in its line of succession.
    /// </summary>
    /// <param name="book">The characters.</param>
    /// <param name="vacancy">The seat; its number may lie in the past.</param>
    /// <param name="law">The law of succession.</param>
    /// <param name="random">The random numbers (used by the elections only).</param>
    /// <param name="leftOut">The IDs of those who cannot take it; the one who leaves it never can.</param>
    /// <returns>A new list; empty when nobody fits.</returns>
    public static List<Character> LineOf(CharacterBook book, Vacancy vacancy, SuccessionLaw law, SeededRandom random, IReadOnlySet<string> leftOut)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(vacancy);
        ArgumentNullException.ThrowIfNull(law);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(leftOut);
        if (law.FollowsBlood)
        {
            List<Character> relatives = BloodLine.Of(book, vacancy.Before, vacancy.FunctionId, law).ConvertAll(relative => relative.Person);
            return relatives.FindAll(MayTakeIt(vacancy, law, leftOut));
        }

        List<Character> choice = new List<Character>();
        if (law.FollowsDynasty && vacancy.Before.LineageId != null)
        {
            choice = book.MembersOf(vacancy.Before.LineageId).FindAll(person => law.OutOfWedlock || !person.OutOfWedlock);
        }
        else if (law.Rule == SuccessionRule.ElectedFromEveryone)
        {
            choice = new List<Character>(book.Characters);
        }

        choice.RemoveAll(person => person.Birth.Number == null || !BloodLine.SexCounts(law, person.Sex));
        choice = choice.FindAll(MayTakeIt(vacancy, law, leftOut));
        if (law.Rule == SuccessionRule.EldestOfDynasty)
        {
            choice = BloodLine.StableSort(choice, CharacterBook.CompareByBirth);
        }
        else
        {
            choice = DrawnOrder(choice, random.NextBelow(int.MaxValue));
        }

        return BloodLine.StableSort(choice, (a, b) => BloodLine.SexPlace(law, a.Sex).CompareTo(BloodLine.SexPlace(law, b.Sex)));
    }

    /// <summary>Makes a new person who can take the seat (see HeirMaker.cs).</summary>
    /// <param name="book">The characters.</param>
    /// <param name="vacancy">The seat.</param>
    /// <param name="law">The law of succession.</param>
    /// <param name="newPeople">How long new people live and what they are called.</param>
    /// <param name="random">The random numbers.</param>
    /// <returns>The person, not yet in the book, and why they have no name ("" when they have one).</returns>
    public static (Character Person, string NameProblem) Invent(CharacterBook book, Vacancy vacancy, SuccessionLaw law, NewPeople newPeople, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(vacancy);
        ArgumentNullException.ThrowIfNull(law);
        ArgumentNullException.ThrowIfNull(newPeople);
        ArgumentNullException.ThrowIfNull(random);
        return new HeirMaker(book, vacancy, law, newPeople, random).Make();
    }

    /// <summary>
    /// Fills vacancies one after another: the first with the person chosen, the
    /// next ones with the first in line, or a new person when there is none.
    /// </summary>
    /// <param name="book">The characters.</param>
    /// <param name="functionId">The office.</param>
    /// <param name="first">Who takes the first seat: someone of the book, or a person made by Invent; null for the first in line.</param>
    /// <param name="count">How many seats to fill (1 or more).</param>
    /// <param name="law">The law of succession.</param>
    /// <param name="newPeople">How long new people live and what they are called.</param>
    /// <param name="random">The random numbers.</param>
    /// <returns>The people and holdings to add; it stops early when no seat waits any more.</returns>
    public static Appointments Appoint(CharacterBook book, string functionId, Character? first, int count, SuccessionLaw law, NewPeople newPeople, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<Character> people = new List<Character>();
        List<Holding> holdings = new List<Holding>();
        Character? chosen = first;
        for (int i = 0; i < count; i++)
        {
            (Vacancy? vacancy, string problem) = Vacancy.Find(book, functionId);
            if (vacancy == null)
            {
                return new Appointments(people, holdings, problem);
            }

            if (chosen == null)
            {
                List<Character> line = LineOf(book, vacancy, law, random);
                chosen = line.Count > 0 ? line[0] : Invent(book, vacancy, law, newPeople, random).Person;
            }

            if (book.Find(chosen.Id) == null)
            {
                people.Add(chosen);
                book = book.WithAdded(chosen);
            }

            Holding holding = new Holding(StableIds.NewHoldingId(), chosen.Id, functionId) { Start = vacancy.At };
            holdings.Add(holding);
            book = book.WithHolding(holding);
            chosen = null;
        }

        return new Appointments(people, holdings, "");
    }

    // Who holds the office at that time or later: they need no second seat.
    private static HashSet<string> StillOrLaterInOffice(CharacterBook book, Vacancy vacancy)
    {
        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (Holding holding in book.HoldingsOf(vacancy.FunctionId))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder != null && (holding.LastNumber(holder) ?? double.PositiveInfinity) > vacancy.At)
            {
                taken.Add(holder.Id);
            }
        }

        return taken;
    }

    // The conditions of the file header that do not depend on the rule.
    private static Predicate<Character> MayTakeIt(Vacancy vacancy, SuccessionLaw law, IReadOnlySet<string> leftOut)
    {
        return person =>
        {
            bool oldEnough = law.YoungestAge <= 0 || LifeSpan.AgeAt(person, vacancy.At) >= law.YoungestAge;
            return oldEnough && LifeSpan.IsAliveAt(person, vacancy.At) && person.Id != vacancy.Before.Id && !leftOut.Contains(person.Id);
        };
    }

    // A random order: each person gets a random number of their own, made from
    // the seed and their ID, and the smallest comes first. WHY NOT SHUFFLE THE
    // LIST: someone added elsewhere on the map would then change who was
    // drawn; here they only take a place among the others.
    private static List<Character> DrawnOrder(List<Character> people, int seed)
    {
        Dictionary<string, int> numbers = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Character person in people)
        {
            // The letters of the ID, read as the digits of a number. "unchecked": a number too long loses its first digits.
            long own = seed;
            foreach (char letter in person.Id)
            {
                own = unchecked((own * 31) + letter);
            }

            numbers[person.Id] = new SeededRandom(own).NextBelow(int.MaxValue);
        }

        return BloodLine.StableSort(people, (a, b) => numbers[a.Id].CompareTo(numbers[b.Id]));
    }
}
