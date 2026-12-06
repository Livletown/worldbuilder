// NameListChoiceTests.cs
//
// WHAT: which name list the Generate buttons use (subset 1.10, spec 5.1):
// a category value that names a list (the person's own, at their birth,
// else a parent's), else the lineage's list or an older lineage's, else
// the default list; a list that is not on this computer is skipped and
// said; provinces use their category values; states the default list.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class NameListChoiceTests
{
    private static readonly MapColour Grey = new MapColour(128, 128, 128);

    internal static NameLibrary Library()
    {
        return NameLibrary.Empty
            .WithList(NameList.Empty("Common names")
                .With(NameKind.MaleFirstName, new[] { "John" })
                .With(NameKind.FemaleFirstName, new[] { "Jane" })
                .With(NameKind.StateName, new[] { "Kingdom" }))
            .WithList(NameList.Empty("Runian names")
                .With(NameKind.MaleFirstName, new[] { "Aldric", "Edwin", "Osric" })
                .With(NameKind.FemaleFirstName, new[] { "Matilda", "Wenna" })
                .With(NameKind.ProvinceName, new[] { "Lakeland", "Westmarch" }))
            .WithList(NameList.Empty("River names").With(NameKind.LineageName, new[] { "Riverfolk" }));
    }

    // Culture: Runian (names the Runian list), Norman (names a list missing here), Saxon (no list).
    internal static AttributeDefinition Culture()
    {
        return AttributeDefinition.MakeCategory("at-culture", "Culture", new[]
        {
            new CategoryChoice("cu-runian", "Runian", Grey, nameList: "Runian names"),
            new CategoryChoice("cu-norman", "Norman", Grey, nameList: "Norman names"),
            new CategoryChoice("cu-saxon", "Saxon", Grey),
        });
    }

    [Fact]
    public void A_value_that_names_a_list_wins_and_a_child_without_one_takes_a_parents()
    {
        CharacterBook book = CharacterBook.Empty
            .WithCharacterAttribute(Culture())
            .WithAdded(new Character("ch-aldric", "Aldric") { Sex = Sex.Male })
            .WithAdded(new Character("ch-edwin", "Edwin") { FatherId = "ch-aldric", Birth = new CharacterDate(1040, "") });
        book = book.WithCharacterValue("ch-aldric", "at-culture", null, AttributeValue.FromChoice("cu-runian"));
        NameListPick pick = NameListChoice.ForCharacter(Library(), book, book.Find("ch-edwin")!, 0);
        Assert.Equal("Runian names", pick.List!.Name);
        Assert.Equal("from Culture: Runian (from Aldric)", pick.Reason);

        // The value at BIRTH counts: Edwin is Saxon from 1050 only, so at his birth (1040) his father's still counts.
        book = book.WithCharacterValue("ch-edwin", "at-culture", 1050, AttributeValue.FromChoice("cu-saxon"));
        Assert.Equal("Runian names", NameListChoice.ForCharacter(Library(), book, book.Find("ch-edwin")!, 2000).List!.Name);

        // His own value from the start: Saxon names no list, so the father's value no longer counts: the default list.
        book = book.WithCharacterValue("ch-edwin", "at-culture", null, AttributeValue.FromChoice("cu-saxon"));
        pick = NameListChoice.ForCharacter(Library(), book, book.Find("ch-edwin")!, 0);
        Assert.Equal("Common names", pick.List!.Name);
        Assert.Equal("from the default list", pick.Reason);
    }

    [Fact]
    public void Without_a_value_the_lineage_or_an_older_lineage_names_the_list()
    {
        CharacterBook book = CharacterBook.Empty
            .WithLineage(new Lineage("ln-river", "Riverfolk", Grey) { NameList = "River names" })
            .WithLineage(new Lineage("ln-branch", "Branch", Grey) { FirstParentId = "ln-river" })
            .WithAdded(new Character("ch-osric", "Osric") { LineageId = "ln-branch" });
        NameListPick pick = NameListChoice.ForCharacter(Library(), book, book.Find("ch-osric")!, 0);
        Assert.Equal("River names", pick.List!.Name);
        Assert.Equal("from lineage Riverfolk", pick.Reason);
        Assert.Equal("River names", NameListChoice.ForLineage(Library(), book, book.FindLineage("ln-branch")!).List!.Name);
    }

    [Fact]
    public void A_list_missing_on_this_computer_is_skipped_and_said()
    {
        CharacterBook book = CharacterBook.Empty.WithCharacterAttribute(Culture()).WithAdded(new Character("ch-rollo", "Rollo"));
        book = book.WithCharacterValue("ch-rollo", "at-culture", null, AttributeValue.FromChoice("cu-norman"));
        NameListPick pick = NameListChoice.ForCharacter(Library().WithDefaultList("Runian names"), book, book.Find("ch-rollo")!, 0);
        Assert.Equal("Runian names", pick.List!.Name);
        Assert.Contains("Culture: Norman names the list 'Norman names', which is not on this computer", pick.Reason);

        // No list at all: nothing to use, and the reason says what to do.
        pick = NameListChoice.ForCharacter(NameLibrary.Empty, book, book.Find("ch-rollo")!, 0);
        Assert.Null(pick.List);
        Assert.Equal(NameListChoice.NoListYet, pick.Reason);
    }

    [Fact]
    public void Provinces_use_their_values_and_states_the_default_list()
    {
        AttributeBook values = AttributeBook.Empty.WithNewAttribute(Culture())
            .WithValue("at-culture", "pv-west", AttributeValue.FromChoice("cu-runian"))
            .WithValue("at-culture", "pv-east", AttributeValue.FromChoice("cu-saxon"));
        Assert.Equal("Runian names", NameListChoice.ForProvince(Library(), values, "pv-west").List!.Name);
        Assert.Equal("Common names", NameListChoice.ForProvince(Library(), values, "pv-east").List!.Name);
        Assert.Equal("Common names", NameListChoice.ForProvince(Library(), values, "pv-none").List!.Name);
        Assert.Equal("Common names", NameListChoice.ForState(Library()).List!.Name);
    }
}
