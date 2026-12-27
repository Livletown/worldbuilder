// CharacterNamesTests.cs
//
// WHAT: how the whole name of a person is written, with the nickname
// between the name and the dynasty (CharacterNames.cs), and that a copy, a
// change and the map modes of rulers keep the nickname.
// WHY: the project owner's example must read as: Charles “The Bold” Karling.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class CharacterNamesTests
{
    [Theory]
    [InlineData("Charles", "The Bold", "Karling", "Charles “The Bold” Karling")]
    [InlineData("Charles", "The Bold", "", "Charles “The Bold”")]
    [InlineData("Charles", "", "Karling", "Charles")]
    [InlineData("Charles Karling", "The Bold", "Karling", "Charles “The Bold” Karling")]
    [InlineData("Charles McKarling", "The Bold", "Karling", "Charles McKarling “The Bold” Karling")]
    [InlineData("Karling", "The Bold", "Karling", "Karling “The Bold”")]
    [InlineData("Philippe de Valois", "The Fortunate", "Valois", "Philippe “The Fortunate” de Valois")]
    [InlineData("Anna von der Aue", "The Wise", "Aue", "Anna “The Wise” von der Aue")]
    [InlineData("anna Aue", "The Wise", "Aue", "anna “The Wise” Aue")]
    [InlineData("Charles", "The Bold", "of Charles", "Charles “The Bold”")]
    [InlineData("", "The Bold", "Karling", "“The Bold” Karling")]
    [InlineData("", "The Bold", "", "“The Bold”")]
    [InlineData("", "", "Karling", "(no name)")]
    public void A_name_is_written_with_its_nickname(string name, string nickname, string dynasty, string expected)
    {
        Assert.Equal(expected, CharacterNames.Write(name, nickname, dynasty));
    }

    [Theory]
    [InlineData(" The Bold ")]
    [InlineData("\"The Bold\"")]
    [InlineData("“The Bold”")]
    [InlineData("« The Bold »")]
    public void Quotation_marks_typed_around_a_nickname_are_taken_off(string typed)
    {
        Assert.Equal("The Bold", new Character("ch-1", "Charles") { Nickname = typed }.Nickname);
    }

    [Theory]
    [InlineData("the \"Bold\"")]
    [InlineData("\"Bold\" the Great")]
    public void Quotation_marks_inside_a_nickname_stay(string typed)
    {
        Assert.Equal(typed, CharacterNames.CleanNickname(typed));
    }

    [Fact]
    public void Rulers_are_shown_with_their_whole_name()
    {
        CharacterBook book = Book();
        Character charles = book.Find("ch-1")!;
        Assert.Equal("Charles “The Bold”", charles.ShownName);
        Assert.Equal("Charles “The Bold” Karling", book.WholeNameOf(charles));
        Assert.Equal("Charles “The Bold” Karling",
            RulerSummaries.Make(charles, "fn-king", book, 1100, new HashSet<string>()).Name);
        Assert.Equal("Charles “The Bold” Karling",
            FunctionMapModes.InWords(new List<Character> { charles }, book, FunctionMapModes.RulersKey, 1100));
    }

    [Fact]
    public void Changing_only_the_nickname_is_a_change_and_a_copy_keeps_it()
    {
        CharacterBook book = Book();
        Character charles = book.Find("ch-1")!;
        CharacterEdit edit = new ChangeCharacterCommand(charles with { Nickname = "The Bald" }).Apply(book);
        Assert.Equal("The Bald", edit.Book!.Find("ch-1")!.Nickname);

        List<Character> copies = CharacterCopies.OfCharacters(book, new[] { "ch-1" }, book, out List<Marriage> _, out Dictionary<string, string> _);
        Assert.Equal("The Bold", Assert.Single(copies).Nickname);
    }

    private static CharacterBook Book()
    {
        return CharacterBook.Empty
            .WithLineage(new Lineage("ln-1", "Karling", new MapColour(170, 70, 60)) { Label = "House" })
            .WithAdded(new Character("ch-1", "Charles") { Nickname = "The Bold", LineageId = "ln-1" });
    }
}
