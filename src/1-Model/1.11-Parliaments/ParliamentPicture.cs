// ParliamentPicture.cs
//
// WHAT: WHO sits in each seat of a parliament view, and in which colour
// (format 1.24). Example: the Council of Ten at 1100, by Faith:
//     Old Gods    ●●●●     4 seats
//     Sun Church  ●●●      3 seats
//     (no value)  ●        1 seat
//     Empty seats ○○       2 seats
// The members are the holders of the function at the number looked at
// (CharacterBook.HoldersAt: a dead person holds nothing). They are put in
// GROUPS by the parliament mode (ParliamentModes.cs): one group per
// value, lineage or person. The groups give the legend's lines, and the
// seats are filled group after group in the order of the legend, so each
// group sits together (a wedge of the half circle, ParliamentSeats.cs).
//
// THE ORDER OF THE GROUPS (inferred, so the picture is the same each time
// and reads like a parliament diagram, left to right):
//   - a category: the order of its choices in the attribute (the user
//     orders them in the attribute's window);
//   - a number: from the smallest to the largest;
//   - yes / no: yes first;
//   - a text, a lineage, a person: by name (a lineage: in the book's order);
//   - members with no value (or no lineage): last, in grey;
//   - then the empty seats, in a light grey.
// Inside a group, the members are sorted by name.
//
// MORE MEMBERS THAN SEATS: the commands refuse it (SeatCheck.cs), but an
// older file could hold it; every member then still gets a seat (the
// picture has as many seats as members), so nobody disappears.
//
// TEXT VALUES: a text attribute has one colour for every value on the map;
// here each different text gets a colour of its own, picked from the text
// like a person's colour (CharacterColours), so that two parties written
// as texts are told apart (inferred).

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Parliaments;

/// <summary>One group of members sitting together, and its legend line.</summary>
/// <param name="Key">Tells groups apart: "v:" and the value, a lineage's ID, a person's ID, or "none".</param>
/// <param name="Label">The legend's words, such as "Sun Church".</param>
/// <param name="Colour">The seats' colour.</param>
/// <param name="Members">The members, sorted by name.</param>
public sealed record SeatGroup(string Key, string Label, MapColour Colour, IReadOnlyList<Character> Members);

/// <summary>One seat: its colour and who sits in it (null for an empty seat).</summary>
/// <param name="Member">The member, or null for an empty seat.</param>
/// <param name="Colour">Its colour.</param>
/// <param name="Label">The group's legend words, or "Empty seat".</param>
/// <param name="HasNoValue">True when the member has no value (or dynasty) in the colours shown.</param>
public sealed record FilledSeat(Character? Member, MapColour Colour, string Label, bool HasNoValue);

/// <summary>Who sits where in a parliament view (see the file header).</summary>
public sealed class ParliamentPicture
{
    /// <summary>The key of the group of members without a value (or a lineage).</summary>
    public const string NoValueKey = "none";

    /// <summary>The grey of members without a value.</summary>
    public static readonly MapColour NoValueColour = new MapColour(0xA4, 0xAB, 0xB3);

    /// <summary>The light grey of empty seats.</summary>
    public static readonly MapColour EmptyColour = new MapColour(0xE3, 0xE6, 0xEA);

    /// <summary>A picture without seats (shown when the function no longer exists).</summary>
    public static readonly ParliamentPicture Empty = new ParliamentPicture(ParliamentLook.ByPerson, "", new List<SeatGroup>(), new List<FilledSeat>(), 0);

    private ParliamentPicture(string modeKey, string modeName, List<SeatGroup> groups, List<FilledSeat> seats, int emptySeats)
    {
        ModeKey = modeKey;
        ModeName = modeName;
        Groups = groups;
        Seats = seats;
        EmptySeats = emptySeats;
    }

    /// <summary>The parliament mode used ("person", "lineage" or "value:...").</summary>
    public string ModeKey { get; }

    /// <summary>The mode's name, such as "Faith" (the legend's title).</summary>
    public string ModeName { get; }

    /// <summary>The groups, in the order they sit (the legend's lines without the empty seats).</summary>
    public IReadOnlyList<SeatGroup> Groups { get; }

    /// <summary>Every seat, in the order they are filled (ParliamentSeats gives the places in the same order).</summary>
    public IReadOnlyList<FilledSeat> Seats { get; }

    /// <summary>How many seats nobody holds at the number.</summary>
    public int EmptySeats { get; }

    /// <summary>How many members hold a seat.</summary>
    public int MemberCount
    {
        get { return Seats.Count - EmptySeats; }
    }

    /// <summary>
    /// Works out who sits where.
    /// Example: <c>ParliamentPicture.Make(book, council, 1100)</c>.
    /// </summary>
    /// <param name="book">The characters, their attributes and lineages.</param>
    /// <param name="function">The function shown.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>The picture.</returns>
    public static ParliamentPicture Make(CharacterBook book, StateFunction function, double at)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(function);
        string mode = ParliamentModes.Resolve(book, function.Parliament.ColourBy);
        AttributeDefinition? attribute = ParliamentModes.AttributeOf(book, mode);

        // Each member's group, with what orders the groups (see the file header).
        Dictionary<string, (string Label, MapColour Colour, double Order, List<Character> Members)> groups =
            new Dictionary<string, (string, MapColour, double, List<Character>)>(StringComparer.Ordinal);
        foreach (Character member in book.HoldersAt(function.Id, at))
        {
            (string key, string label, MapColour colour, double order) = GroupOf(book, function, member, mode, attribute, at);
            if (!groups.ContainsKey(key))
            {
                groups[key] = (label, colour, order, new List<Character>());
            }

            groups[key].Members.Add(member);
        }

        List<SeatGroup> ordered = new List<SeatGroup>();
        foreach (KeyValuePair<string, (string Label, MapColour Colour, double Order, List<Character> Members)> pair in groups)
        {
            pair.Value.Members.Sort((a, b) => CompareNames(book.SortNameOf(a, function.Id), book.SortNameOf(b, function.Id)));
            ordered.Add(new SeatGroup(pair.Key, pair.Value.Label, pair.Value.Colour, pair.Value.Members));
        }

        ordered.Sort((a, b) =>
        {
            int byOrder = groups[a.Key].Order.CompareTo(groups[b.Key].Order);
            if (byOrder != 0)
            {
                return byOrder;
            }

            // One group for each person: by name, Harold V before Harold IX.
            int byLabel = mode == ParliamentLook.ByPerson
                ? CompareNames(book.SortNameOf(a.Members[0], function.Id), book.SortNameOf(b.Members[0], function.Id))
                : string.Compare(a.Label, b.Label, StringComparison.CurrentCultureIgnoreCase);
            return byLabel != 0 ? byLabel : string.CompareOrdinal(a.Key, b.Key);
        });

        List<FilledSeat> seats = new List<FilledSeat>();
        foreach (SeatGroup group in ordered)
        {
            foreach (Character member in group.Members)
            {
                seats.Add(new FilledSeat(member, group.Colour, group.Label, group.Key == NoValueKey));
            }
        }

        int empty = Math.Max(0, function.Seats - seats.Count);
        for (int i = 0; i < empty; i++)
        {
            seats.Add(new FilledSeat(null, EmptyColour, "Empty seat", false));
        }

        return new ParliamentPicture(mode, ParliamentModes.NameOf(book, mode), ordered, seats, empty);
    }

    // Capitals do not count, and numbers go by value (SortNameOf writes Harold IX as "Harold 9").
    private static int CompareNames(string a, string b)
    {
        return string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);
    }

    // A member's group: its key, legend words, colour, and a number ordering the groups.
    private static (string Key, string Label, MapColour Colour, double Order) GroupOf(CharacterBook book, StateFunction function, Character member, string mode,
        AttributeDefinition? attribute, double at)
    {
        if (mode == ParliamentLook.ByPerson)
        {
            return (member.Id, book.WholeNameOf(member, function.Id), CharacterColours.Of(member.Id), 0);
        }

        if (mode == ParliamentLook.ByLineage)
        {
            Lineage? lineage = book.FindLineage(member.LineageId);
            if (lineage == null)
            {
                return (NoValueKey, "(no dynasty)", NoValueColour, double.PositiveInfinity);
            }

            return (lineage.Id, lineage.FullName, lineage.Colour, IndexOfLineage(book, lineage.Id));
        }

        AttributeValue? value = attribute == null ? null : member.ValueAt(attribute.Id, at);
        if (attribute == null || value == null || !value.Fits(attribute))
        {
            return (NoValueKey, MapLegend.NoValueLabel, NoValueColour, double.PositiveInfinity);
        }

        string label = AttributeColours.Describe(attribute, value);
        switch (attribute.Kind)
        {
            case AttributeKind.Category:
                return ("v:" + value.ChoiceId, label, AttributeColours.ColourOf(attribute, value) ?? NoValueColour, IndexOfChoice(attribute, value.ChoiceId!));
            case AttributeKind.Number:
                return ("v:" + label, label, AttributeColours.ColourOf(attribute, value) ?? NoValueColour, value.Number);
            case AttributeKind.YesNo:
                return ("v:" + label, label, AttributeColours.ColourOf(attribute, value) ?? NoValueColour, value.Yes ? 0 : 1);
            default:
                // A text (see "TEXT VALUES" in the file header): sorted by name (order 0 for all).
                return ("v:" + label, label, CharacterColours.Of(label), 0);
        }
    }

    private static double IndexOfChoice(AttributeDefinition attribute, string choiceId)
    {
        for (int i = 0; i < attribute.Choices.Count; i++)
        {
            if (attribute.Choices[i].Id == choiceId)
            {
                return i;
            }
        }

        return attribute.Choices.Count;
    }

    private static double IndexOfLineage(CharacterBook book, string lineageId)
    {
        for (int i = 0; i < book.Lineages.Count; i++)
        {
            if (book.Lineages[i].Id == lineageId)
            {
                return i;
            }
        }

        return book.Lineages.Count;
    }
}
