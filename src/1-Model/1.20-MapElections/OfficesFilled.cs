// OfficesFilled.cs
//
// WHAT: puts the elected people (ElectedPeople.cs) in the offices their election
// is linked to. Each has a value of the attribute "Party", made when missing, and
// the parliament view of an office of several seats is coloured by it.
// Those of an earlier use are taken away first (EarlierPeople.cs).

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapElections;

/// <summary>Fills offices with elected people (see the file header).</summary>
internal static class OfficesFilled
{
    /// <summary>A book with the elected people.</summary>
    /// <param name="book">The characters of the map.</param>
    /// <param name="history">The results.</param>
    /// <param name="choice">What is wanted.</param>
    /// <param name="names">The list to name people from, or null.</param>
    /// <param name="done">Where to say what was done.</param>
    /// <returns>The new book.</returns>
    public static CharacterBook In(CharacterBook book, ElectionHistory history, ResultsChoice choice, NameList? names, List<string> done)
    {
        Society society = history.Society;
        book = EarlierPeople.TakenAway(book, society);
        string partyAttribute = "at-" + society.Id + "-party";
        List<Character> people = new List<Character>(book.Characters);
        List<Holding> holdings = new List<Holding>(book.Holdings);
        List<StateFunction> offices = new List<StateFunction>(book.Functions);
        int before = people.Count;
        foreach (ElectionTrack track in history.Elections)
        {
            OfficeElection election = society.FindElection(track.ElectionId)!;
            StateFunction? office = book.FindFunction(election.OfficeId);
            if (office == null || track.Outcomes.Count == 0)
            {
                continue;
            }

            ElectedPeople elected = Elect(book, holdings, office, track, history, choice, names);
            foreach (Member member in elected.Members)
            {
                people.Add(member.Person with { Values = new List<CharacterValue> { new CharacterValue(partyAttribute, null, AttributeValue.FromChoice(member.PartyId)) } });
                holdings.Add(new Holding(NewId("hd", society), member.Person.Id, office.Id) { Start = member.Start, End = member.End });
            }

            done.Add(elected.Members.Count + (elected.Members.Count == 1 ? " person" : " people") + " elected: " + office.ShownName
                + (elected.Members.Count == 0 ? " (no seat was free)" : ""));
            if (office.Seats > 1 && office.Parliament.ColourBy.Length == 0)
            {
                offices[offices.FindIndex(one => one.Id == office.Id)] = office with { Parliament = office.Parliament with { ColourBy = ParliamentLook.ByValueOf(partyAttribute) } };
            }
        }

        if (people.Count == before)
        {
            return book;
        }

        return WithLists(book, people, holdings, offices, WithPartyAttribute(book, society, partyAttribute, PutResultsCommand.PartyChoices(history, choice)));
    }

    private static ElectedPeople Elect(CharacterBook book, List<Holding> holdings, StateFunction office, ElectionTrack track, ElectionHistory history, ResultsChoice choice, NameList? names)
    {
        // Each election has its own luck, or the first senator and the first president would be twins.
        SeededRandom random = new SeededRandom(history.Society.Seed + (1000003L * history.Society.Elections.ToList().FindIndex(one => one.Id == track.ElectionId)));
        ElectedPeople elected = new ElectedPeople(random, choice.WomenPercent, (sex, luck) => NameFor(names, sex, luck), () => NewId("ch", history.Society));
        for (int i = 0; i < track.Outcomes.Count; i++)
        {
            ElectionOutcome outcome = track.Outcomes[i];
            if (choice.Wants(outcome.Year))
            {
                double until = i + 1 < track.Outcomes.Count ? track.Outcomes[i + 1].Year : outcome.Year + outcome.Law.TermYears;
                elected.Elect(outcome, until, SeatsTaken(book, holdings, office, outcome.Year, until));
            }
        }

        return elected;
    }

    // How many people already hold the office at some moment of the term: put there by the user's
    // hand, by another country, or by another election of this one.
    private static int SeatsTaken(CharacterBook book, List<Holding> holdings, StateFunction office, double from, double until)
    {
        HashSet<string> holders = new HashSet<string>(StringComparer.Ordinal);
        foreach (Holding holding in holdings)
        {
            if (holding.FunctionId != office.Id)
            {
                continue;
            }

            Character? holder = book.Find(holding.CharacterId);  // null: elected a moment ago, with a known end
            double? last = holder == null ? holding.End : holding.LastNumber(holder);
            if ((holding.Start ?? double.NegativeInfinity) < until && (last ?? double.PositiveInfinity) > from)
            {
                holders.Add(holding.CharacterId);
            }
        }

        return holders.Count;
    }

    // "Anna Vell": a first name, and a dynasty name as family name when the list has some.
    private static string NameFor(NameList? list, Sex sex, SeededRandom random)
    {
        if (list == null)
        {
            return "";
        }

        string first = NamePicker.Pick(list, sex == Sex.Female ? NameKind.FemaleFirstName : NameKind.MaleFirstName, random) ?? "";
        string family = NamePicker.Pick(list, NameKind.LineageName, random) ?? "";
        return (first + " " + family).Trim();
    }

    private static string NewId(string prefix, Society society)
    {
        return PutResultsCommand.IdStart(prefix, society) + StableIds.NewIdLike("x").Substring(2);
    }

    // The attribute "Party" with the parties as they are now, and any other one that someone on
    // the map still has: the map refuses a value that is not among the choices.
    private static List<AttributeDefinition> WithPartyAttribute(CharacterBook book, Society society, string id, List<CategoryChoice> parties)
    {
        List<AttributeDefinition> attributes = new List<AttributeDefinition>(book.CharacterAttributes);
        AttributeDefinition? old = book.FindCharacterAttribute(id);
        if (old != null)
        {
            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            foreach (Character person in book.Characters)
            {
                used.UnionWith(person.ValuesOf(id).ConvertAll(value => value.Value.ChoiceId ?? ""));
            }

            List<CategoryChoice> choices = new List<CategoryChoice>(parties);
            choices.AddRange(new List<CategoryChoice>(old.Choices).FindAll(one => used.Contains(one.Id) && !parties.Exists(party => party.Id == one.Id)));
            attributes[attributes.IndexOf(old)] = old.WithChoices(choices);
        }
        else
        {
            attributes.Add(AttributeDefinition.MakeCategory(id, PutResultsCommand.AttributeName("Party", society, attributes), parties));
        }

        return attributes;
    }

    /// <summary>The same book with other people, holdings, offices and attributes of characters.</summary>
    /// <param name="book">The book.</param>
    /// <param name="people">The people.</param>
    /// <param name="holdings">Who holds what.</param>
    /// <param name="offices">The offices.</param>
    /// <param name="attributes">The attributes of characters.</param>
    /// <returns>The new book.</returns>
    internal static CharacterBook WithLists(CharacterBook book, IEnumerable<Character> people, IEnumerable<Holding> holdings, IEnumerable<StateFunction> offices, IEnumerable<AttributeDefinition> attributes)
    {
        return new CharacterBook(people, book.Marriages, book.Lineages, offices, holdings, attributes, book.StateAttributes, book.StateValues,
            book.RelationKinds, book.Relations, book.Leagues, book.Flags);
    }
}
