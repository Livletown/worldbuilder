// OfficesFilled.cs
//
// WHAT: puts the elected people (ElectedPeople.cs) in the offices their election
// is linked to. Each has a value of the attribute "Party", made when missing, and
// the parliament view of an office of several seats is coloured by it.
//
// WHAT HAPPENS TO THOSE OF AN EARLIER USE: they leave the office. Then a person
// nobody is tied to disappears; one the user gave a family, another office, notes
// or a portrait stays among the characters.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.ElectionsOnMap;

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
        book = WithoutEarlier(book, society);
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

            ElectedPeople elected = Elect(book, office, track, history, choice, names);
            foreach (Member member in elected.Members)
            {
                people.Add(member.Person with { Values = new List<CharacterValue> { new CharacterValue(partyAttribute, null, AttributeValue.FromChoice(member.PartyId)) } });
                holdings.Add(new Holding(NewId("hd", society), member.Person.Id, office.Id) { Start = member.Start, End = member.End });
            }

            done.Add(elected.Members.Count + (elected.Members.Count == 1 ? " person" : " people") + " elected: " + office.ShownName);
            if (office.Seats > 1 && office.Parliament.ColourBy.Length == 0)
            {
                offices[offices.IndexOf(office)] = office with { Parliament = office.Parliament with { ColourBy = ParliamentLook.ByValueOf(partyAttribute) } };
            }
        }

        if (people.Count == before)
        {
            return book;
        }

        return WithLists(book, people, holdings, offices, WithPartyAttribute(book, society, partyAttribute));
    }

    private static ElectedPeople Elect(CharacterBook book, StateFunction office, ElectionTrack track, ElectionHistory history, ResultsChoice choice, NameList? names)
    {
        SeededRandom random = new SeededRandom(history.Society.Seed);
        ElectedPeople elected = new ElectedPeople(random, choice.WomenPercent, (sex, luck) => NameFor(names, sex, luck), () => NewId("ch", history.Society));
        for (int i = 0; i < track.Outcomes.Count; i++)
        {
            ElectionOutcome outcome = track.Outcomes[i];
            if (choice.Wants(outcome.Year))
            {
                double until = i + 1 < track.Outcomes.Count ? track.Outcomes[i + 1].Year : outcome.Year + outcome.Law.TermYears;
                elected.Elect(outcome, until, SeatsTaken(book, office, outcome.Year, until));
            }
        }

        return elected;
    }

    // How many people hold the office by the user's hand at some moment of the term.
    private static int SeatsTaken(CharacterBook book, StateFunction office, double from, double until)
    {
        HashSet<string> holders = new HashSet<string>(StringComparer.Ordinal);
        foreach (Holding holding in book.HoldingsOf(office.Id))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder != null && (holding.Start ?? double.NegativeInfinity) < until && (holding.LastNumber(holder) ?? double.PositiveInfinity) > from)
            {
                holders.Add(holder.Id);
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

    // The attribute "Party" with the parties as they are now.
    private static List<AttributeDefinition> WithPartyAttribute(CharacterBook book, Society society, string id)
    {
        List<AttributeDefinition> attributes = new List<AttributeDefinition>(book.CharacterAttributes);
        AttributeDefinition? old = book.FindCharacterAttribute(id);
        if (old != null)
        {
            attributes[attributes.IndexOf(old)] = old.WithChoices(PutResultsCommand.PartyChoices(society));
        }
        else
        {
            attributes.Add(AttributeDefinition.MakeCategory(id, PutResultsCommand.AttributeName("Party", society, attributes), PutResultsCommand.PartyChoices(society)));
        }

        return attributes;
    }

    private static CharacterBook WithoutEarlier(CharacterBook book, Society society)
    {
        string holdingStart = PutResultsCommand.IdStart("hd", society);
        string personStart = PutResultsCommand.IdStart("ch", society);
        List<Holding> holdings = new List<Holding>(book.Holdings).FindAll(holding => !holding.Id.StartsWith(holdingStart, StringComparison.Ordinal));
        HashSet<string> tied = new HashSet<string>(StringComparer.Ordinal);
        foreach (Holding holding in holdings)
        {
            tied.Add(holding.CharacterId);
        }

        foreach (Marriage marriage in book.Marriages)
        {
            tied.Add(marriage.FirstId);
            tied.Add(marriage.SecondId);
        }

        foreach (Character person in book.Characters)
        {
            tied.UnionWith(person.AllParentIds());
        }

        // The party of a person who stays is still right, unless that party is gone.
        HashSet<string> parties = new HashSet<string>(new List<Party>(society.Parties).ConvertAll(party => party.Id), StringComparer.Ordinal);
        string partyAttribute = "at-" + society.Id + "-party";
        List<Character> people = new List<Character>();
        foreach (Character person in book.Characters)
        {
            bool isAlone = !tied.Contains(person.Id) && person.AllParentIds().Count == 0 && person.LineageId == null && person.Notes.Length == 0
                && person.PortraitFileName == null && person.Nickname.Length == 0 && person.Tags.Count == 0;
            if (!person.Id.StartsWith(personStart, StringComparison.Ordinal))
            {
                people.Add(person);
            }
            else if (!isAlone)
            {
                List<CharacterValue> values = new List<CharacterValue>(person.Values).FindAll(value => value.AttributeId != partyAttribute || parties.Contains(value.Value.ChoiceId ?? ""));
                people.Add(person with { Values = values });
            }
        }

        bool same = people.Count == book.Characters.Count && holdings.Count == book.Holdings.Count;
        return same ? book : WithLists(book, people, holdings, book.Functions, book.CharacterAttributes);
    }

    private static CharacterBook WithLists(CharacterBook book, IEnumerable<Character> people, IEnumerable<Holding> holdings, IEnumerable<StateFunction> offices, IEnumerable<AttributeDefinition> attributes)
    {
        return new CharacterBook(people, book.Marriages, book.Lineages, offices, holdings, attributes, book.StateAttributes, book.StateValues,
            book.RelationKinds, book.Relations, book.Leagues, book.Flags);
    }
}
