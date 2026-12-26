// ParliamentPictureTests.cs
//
// WHAT: who sits where in a parliament view, and in which colour (subset
// 1.11): the parliament modes offered and the one used when none is
// chosen; members grouped by value in the attribute's order, those
// without a value last, then the empty seats; by lineage; by person; the
// holders at the number only; more members than seats.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Parliaments;
using Worldbuilder.Model.Tests.CharacterTests;
using System.Linq;
using Xunit;

namespace Worldbuilder.Model.Tests.ParliamentTests;

public sealed class ParliamentPictureTests
{
    private static readonly StateFunction Council = new StateFunction("fn-council", "st-france", "Council") { Seats = 6 };

    // Robert (Pagan, then Sun Church from 1080), Hugh (no faith), Anna and Basil (Sun Church), all on the council from 1000;
    // Basil leaves it in 1100. Anna and Basil are Capetians.
    private static CharacterBook Book()
    {
        CharacterBook book = CharacterAttributeTests.Book()
            .WithLineage(new Lineage("ln-capet", "Capet", new MapColour(10, 20, 30)))
            .WithAdded(new Character("ch-anna", "Anna") { LineageId = "ln-capet" })
            .WithAdded(new Character("ch-basil", "Basil") { LineageId = "ln-capet" })
            .WithCharacterValue("ch-anna", "at-faith", null, AttributeValue.FromChoice("cf-sun"))
            .WithCharacterValue("ch-basil", "at-faith", null, AttributeValue.FromChoice("cf-sun"))
            .WithFunction(Council);
        int i = 0;
        foreach (string id in new[] { "ch-robert", "ch-hugh", "ch-anna", "ch-basil" })
        {
            book = book.WithHolding(new Holding("hd-" + i++, id, "fn-council") { Start = 1000, End = id == "ch-basil" ? 1100 : null });
        }

        return book;
    }

    private static StateFunction CouncilBy(string colourBy)
    {
        return Council with { Parliament = ParliamentLook.Default with { ColourBy = colourBy } };
    }

    [Fact]
    public void The_modes_offered_are_members_lineages_and_each_shown_character_attribute()
    {
        CharacterBook book = Book().WithCharacterAttribute(AttributeDefinition.MakeText("at-motto", "Motto").WithLabels(new string[0], true));
        Assert.Equal(new[] { "person", "lineage", "value:at-faith", "value:at-prestige" }, ParliamentModes.KeysOf(book));
        Assert.Contains("value:at-motto", ParliamentModes.KeysOf(book, "value:at-motto"));  // hidden, but chosen
        Assert.Equal("Faith", ParliamentModes.NameOf(book, "value:at-faith"));
        Assert.Equal("Members", ParliamentModes.NameOf(book, "person"));
        Assert.Equal("Dynasties", ParliamentModes.NameOf(book, "lineage"));

        // Nothing chosen, or an attribute that is gone: the first character attribute shown; none at all: lineages.
        Assert.Equal("value:at-faith", ParliamentModes.Resolve(book, ""));
        Assert.Equal("value:at-faith", ParliamentModes.Resolve(book, "value:at-gone"));
        Assert.Equal("person", ParliamentModes.Resolve(book, "person"));
        Assert.Equal("lineage", ParliamentModes.Resolve(CharacterBook.Empty, ""));
    }

    [Fact]
    public void Members_sit_by_value_in_the_attributes_order_then_those_without_one_then_empty_seats()
    {
        ParliamentPicture picture = ParliamentPicture.Make(Book().WithFunctionChanged(CouncilBy("value:at-faith")), CouncilBy("value:at-faith"), 1050);
        Assert.Equal("Faith", picture.ModeName);
        Assert.Equal(new[] { "Pagan", "Sun Church", MapLegend.NoValueLabel }, picture.Groups.Select(g => g.Label).ToArray());
        Assert.Equal(new[] { 1, 2, 1 }, picture.Groups.Select(g => g.Members.Count).ToArray());
        Assert.Equal(new MapColour(250, 200, 40), picture.Groups[1].Colour);
        Assert.Equal(new[] { "Robert", "Anna", "Basil", "Hugh", null, null },
            ((List<FilledSeat>)picture.Seats).ConvertAll(s => s.Member?.ShownName));
        Assert.Equal(2, picture.EmptySeats);
        Assert.Equal(4, picture.MemberCount);
        Assert.Equal(ParliamentPicture.EmptyColour, picture.Seats[5].Colour);

        // In 1100 Robert has turned to the Sun Church and Basil has left.
        ParliamentPicture later = ParliamentPicture.Make(Book(), CouncilBy("value:at-faith"), 1100);
        Assert.Equal(new[] { "Sun Church", MapLegend.NoValueLabel }, later.Groups.Select(g => g.Label).ToArray());
        Assert.Equal(new[] { "Anna", "Robert" }, ((List<Character>)later.Groups[0].Members).ConvertAll(c => c.ShownName));
        Assert.Equal(3, later.EmptySeats);
    }

    [Fact]
    public void Numbers_sit_from_the_smallest_and_lineages_and_people_get_their_own_colours()
    {
        CharacterBook book = Book().WithCharacterValue("ch-hugh", "at-prestige", null, AttributeValue.FromNumber(10))
            .WithCharacterValue("ch-anna", "at-prestige", null, AttributeValue.FromNumber(90))
            .WithCharacterValue("ch-basil", "at-prestige", null, AttributeValue.FromNumber(5));
        ParliamentPicture prestige = ParliamentPicture.Make(book, CouncilBy("value:at-prestige"), 1060);
        Assert.Equal(new[] { "5", "10", "40", "90" }, prestige.Groups.Select(g => g.Label).ToArray());

        ParliamentPicture houses = ParliamentPicture.Make(book, CouncilBy("lineage"), 1060);
        Assert.Equal(new[] { "Capet", "(no dynasty)" }, houses.Groups.Select(g => g.Label.Replace("House ", "", System.StringComparison.Ordinal)).ToArray());
        Assert.Equal(new MapColour(10, 20, 30), houses.Groups[0].Colour);

        ParliamentPicture people = ParliamentPicture.Make(book, CouncilBy("person"), 1060);
        Assert.Equal(new[] { "Anna", "Basil", "Hugh", "Robert" }, people.Groups.Select(g => g.Label).ToArray());
        Assert.Equal(CharacterColours.Of("ch-hugh"), people.Groups[2].Colour);
    }

    [Fact]
    public void More_members_than_seats_all_get_a_seat()
    {
        StateFunction small = Council with { Seats = 1 };
        ParliamentPicture picture = ParliamentPicture.Make(Book(), small, 1050);
        Assert.Equal(4, picture.Seats.Count);
        Assert.Equal(0, picture.EmptySeats);
    }
}
