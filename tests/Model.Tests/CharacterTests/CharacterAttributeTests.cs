// CharacterAttributeTests.cs
//
// WHAT: character attributes (format 1.16): a person's dated values (the
// latest start at or before the number wins), the book's rules (only the
// four kinds, values that fit, one value per start), changes that keep or
// drop values (a removed choice, a removed attribute), the commands with
// undo, and hiding by tag.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class CharacterAttributeTests
{
    internal static AttributeDefinition Faith()
    {
        return AttributeDefinition.MakeCategory("at-faith", "Faith", new[]
        {
            new CategoryChoice("cf-pagan", "Pagan", new MapColour(120, 80, 40)),
            new CategoryChoice("cf-sun", "Sun Church", new MapColour(250, 200, 40)),
        }).WithLabels(new[] { "religion" }, false);
    }

    // Robert: Pagan from the start, Sun Church from 1080, prestige 40 from 1050.
    internal static CharacterBook Book()
    {
        AttributeDefinition prestige = AttributeDefinition.MakeNumber("at-prestige", "Prestige",
            new NumberScale(0, 100, new MapColour(255, 255, 255), new MapColour(0, 0, 0)));
        return CharacterBook.Empty.WithAdded(new Character("ch-robert", "Robert"))
            .WithAdded(new Character("ch-hugh", "Hugh"))
            .WithCharacterAttribute(Faith())
            .WithCharacterAttribute(prestige)
            .WithCharacterValue("ch-robert", "at-faith", null, AttributeValue.FromChoice("cf-pagan"))
            .WithCharacterValue("ch-robert", "at-faith", 1080, AttributeValue.FromChoice("cf-sun"))
            .WithCharacterValue("ch-robert", "at-prestige", 1050, AttributeValue.FromNumber(40));
    }

    [Fact]
    public void The_latest_value_that_has_begun_holds()
    {
        Character robert = Book().Find("ch-robert")!;
        Assert.Equal("cf-pagan", robert.ValueAt("at-faith", double.NegativeInfinity)!.ChoiceId);
        Assert.Equal("cf-pagan", robert.ValueAt("at-faith", 1079.5)!.ChoiceId);
        Assert.Equal("cf-sun", robert.ValueAt("at-faith", 1080)!.ChoiceId);
        Assert.Null(robert.ValueAt("at-prestige", 1049));
        Assert.Equal(40, robert.ValueAt("at-prestige", 2000)!.Number);
        Assert.Null(robert.ValueAt("at-prestige", double.NegativeInfinity));
        Assert.Equal(new double?[] { null, 1080 }, robert.ValuesOf("at-faith").ConvertAll(v => v.From));
        Assert.Equal("from the start", robert.ValuesOf("at-faith")[0].FromInWords);
        Assert.Equal("from 1080", robert.ValuesOf("at-faith")[1].FromInWords);
    }

    [Fact]
    public void Setting_at_the_same_start_replaces_and_null_clears()
    {
        CharacterBook book = Book().WithCharacterValue("ch-robert", "at-faith", 1080, AttributeValue.FromChoice("cf-pagan"));
        Assert.Equal(3, book.Find("ch-robert")!.Values.Count);
        Assert.Equal("cf-pagan", book.Find("ch-robert")!.ValueAt("at-faith", 1100)!.ChoiceId);
        book = book.WithCharacterValue("ch-robert", "at-faith", 1080, null);
        Assert.Single(book.Find("ch-robert")!.ValuesOf("at-faith"));
    }

    [Fact]
    public void The_book_refuses_broken_values_and_kinds()
    {
        CharacterBook book = Book();
        Assert.Throws<System.ArgumentException>(() => book.WithCharacterValue("ch-hugh", "at-faith", null, AttributeValue.FromNumber(3)));
        Assert.Throws<System.ArgumentException>(() => book.WithCharacterValue("ch-hugh", "at-faith", null, AttributeValue.FromChoice("cf-gone")));
        Assert.Throws<System.ArgumentException>(() => book.WithCharacterValue("ch-hugh", "at-missing", null, AttributeValue.FromText("x")));
        Assert.Throws<System.ArgumentException>(() => book.WithCharacterAttribute(StateModelTestsRealms()));
        Assert.Throws<System.ArgumentException>(() => book.WithCharacterAttribute(Faith()));  // the same ID twice

        // Two values of one attribute with the same start (written by hand, for example).
        Character twice = book.Find("ch-hugh")! with
        {
            Values = new[]
            {
                new CharacterValue("at-faith", 1000, AttributeValue.FromChoice("cf-sun")),
                new CharacterValue("at-faith", 1000, AttributeValue.FromChoice("cf-pagan")),
            },
        };
        System.ArgumentException error = Assert.Throws<System.ArgumentException>(() => book.WithChanged(twice));
        Assert.Contains("two values of 'Faith' from 1000", error.Message);
    }

    [Fact]
    public void Other_changes_keep_the_attributes_and_removals_drop_their_values()
    {
        CharacterBook book = Book().WithAdded(new Character("ch-anna", "Anna")).WithRemoved("ch-hugh")
            .WithFunction(new StateFunction("fn-king", "st-1", "King") { IsHeadOfState = true });
        Assert.Equal(2, book.CharacterAttributes.Count);
        Assert.False(book.IsEmpty);

        // The choice "Sun Church" removed: Robert keeps only "Pagan".
        AttributeDefinition fewer = Faith().WithChoices(new[] { Faith().Choices[0] });
        CharacterBook changed = book.WithCharacterAttributeChanged(fewer);
        Assert.Single(changed.Find("ch-robert")!.ValuesOf("at-faith"));
        Assert.Equal(new[] { "religion" }, changed.FindCharacterAttribute("at-faith")!.Tags);

        CharacterBook removed = book.WithoutCharacterAttribute("at-faith");
        Assert.Null(removed.FindCharacterAttribute("at-faith"));
        Assert.Single(removed.Find("ch-robert")!.Values);
        Assert.Same(removed, removed.WithoutCharacterAttribute("at-faith"));
    }

    [Fact]
    public void Commands_are_one_undo_step_each()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert"))).WasDone);
        Assert.True(editor.Execute(new AddCharacterAttributeCommand(Faith())).WasDone);
        Assert.False(editor.Execute(new AddCharacterAttributeCommand(StateModelTestsRealms())).WasDone);
        Assert.True(editor.Execute(new SetCharacterValueCommand("ch-robert", "at-faith", 1080, AttributeValue.FromChoice("cf-sun"))).WasDone);
        CommandResult same = editor.Execute(new SetCharacterValueCommand("ch-robert", "at-faith", 1080, AttributeValue.FromChoice("cf-sun")));
        Assert.Equal("Nothing changed.", same.RefusalReason);
        Assert.False(editor.Execute(new SetCharacterValueCommand("ch-robert", "at-faith", null, AttributeValue.FromYesNo(true))).WasDone);
        Assert.False(editor.Execute(new SetCharacterValueCommand("ch-gone", "at-faith", null, AttributeValue.FromChoice("cf-sun"))).WasDone);

        Assert.True(editor.Execute(new ChangeCharacterAttributeCommand(Faith().WithChoices(new[] { Faith().Choices[0] }))).WasDone);
        Assert.Empty(editor.Characters.Find("ch-robert")!.Values);
        editor.Undo();
        Assert.Single(editor.Characters.Find("ch-robert")!.Values);  // the choice and Robert's value come back together

        Assert.False(editor.Execute(new ChangeCharacterAttributeCommand(AttributeDefinition.MakeText("at-faith", "Faith"))).WasDone);
        Assert.True(editor.Execute(new RemoveCharacterAttributeCommand("at-faith")).WasDone);
        Assert.Empty(editor.Characters.CharacterAttributes);
        editor.Undo();
        Assert.Equal("cf-sun", editor.Characters.Find("ch-robert")!.ValueAt("at-faith", 1080)!.ChoiceId);

        Assert.True(editor.Execute(new SetCharacterValueCommand("ch-robert", "at-faith", 1080, null)).WasDone);
        Assert.Empty(editor.Characters.Find("ch-robert")!.Values);
    }

    [Fact]
    public void Hiding_by_tag_reaches_character_attributes()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddCharacterAttributeCommand(Faith())).WasDone);
        Assert.Equal(new[] { "religion" }, editor.Characters.CharacterAttributeTags());
        Assert.True(editor.Execute(new HideCharacterAttributesByTagCommand("Religion", true)).WasDone);
        Assert.True(editor.Characters.FindCharacterAttribute("at-faith")!.Hidden);
        Assert.False(editor.Execute(new HideCharacterAttributesByTagCommand("religion", true)).WasDone);
        Assert.False(editor.Execute(new HideCharacterAttributesByTagCommand("draft", false)).WasDone);
    }

    [Fact]
    public void Hiding_a_tag_on_both_books_is_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        AttributeDefinition notes = AttributeDefinition.MakeText("at-notes", "Notes").WithLabels(new[] { "religion" }, false);
        Assert.True(editor.Execute(new CreateAttributeCommand(notes)).WasDone);
        Assert.True(editor.Execute(new AddCharacterAttributeCommand(Faith())).WasDone);
        Assert.True(editor.HideOrShowTag("religion", true).WasDone);
        Assert.True(editor.Attributes.Find("at-notes")!.Hidden);
        Assert.True(editor.Characters.FindCharacterAttribute("at-faith")!.Hidden);
        Assert.Equal("Hide tag", editor.Undo());
        Assert.False(editor.Attributes.Find("at-notes")!.Hidden);
        Assert.False(editor.Characters.FindCharacterAttribute("at-faith")!.Hidden);  // both came back with ONE undo
        Assert.False(editor.HideOrShowTag("religion", false).WasDone);  // already shown

        // Only a character attribute has the tag: still done, still one step.
        Assert.True(editor.Execute(new ChangeAttributeCommand(notes.WithLabels(new string[0], false))).WasDone);
        Assert.True(editor.HideOrShowTag("religion", true).WasDone);
        Assert.True(editor.Characters.FindCharacterAttribute("at-faith")!.Hidden);
        Assert.Equal("Hide tag", editor.Undo());
    }

    private static AttributeDefinition StateModelTestsRealms()
    {
        return Worldbuilder.Model.Tests.AttributeTests.StateModelTests.Realms();
    }
}
