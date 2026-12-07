// FlagTests.cs
//
// WHAT: flags of states in the model (format 1.20): the flag in use at a
// number (a later start wins, "from the start" is the earliest); setting,
// replacing and clearing one entry; the rules (two flags of one state with
// one start, a file name with a folder or another ending); the command, one
// undo step; removing a state removes its flags in the same undo step; and
// the plain file name check shared with background images.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class FlagTests
{
    private const string Lily = "flag-111111111111.svg";
    private const string Eagle = "flag-222222222222.png";
    private const string Tricolour = "flag-333333333333.jpg";

    // France: the lily from the start, the eagle from 1300, the tricolour from 1789.
    private static CharacterBook Book()
    {
        return CharacterBook.Empty.WithFlag("st-france", 1789, Tricolour).WithFlag("st-france", null, Lily).WithFlag("st-france", 1300, Eagle);
    }

    [Fact]
    public void The_flag_in_use_is_the_one_with_the_latest_start_at_or_before_the_number()
    {
        CharacterBook book = Book();
        Assert.Equal(Lily, book.FlagAt("st-france", double.NegativeInfinity)!.FileName);
        Assert.Equal(Lily, book.FlagAt("st-france", 1299.5)!.FileName);
        Assert.Equal(Eagle, book.FlagAt("st-france", 1300)!.FileName);
        Assert.Equal(Tricolour, book.FlagAt("st-france", 2000)!.FileName);
        Assert.Null(book.FlagAt("st-savoy", 2000));
        Assert.Equal(new double?[] { null, 1300, 1789 }, book.FlagsOf("st-france").ConvertAll(flag => flag.From));
    }

    [Fact]
    public void A_flag_with_a_later_start_only_is_not_in_use_before_it()
    {
        CharacterBook book = CharacterBook.Empty.WithFlag("st-savoy", 1400, Eagle);
        Assert.Null(book.FlagAt("st-savoy", 1399));
        Assert.Null(book.FlagAt("st-savoy", double.NegativeInfinity));
    }

    [Fact]
    public void Setting_a_flag_at_a_start_that_has_one_replaces_it_and_null_clears_it()
    {
        CharacterBook book = Book().WithFlag("st-france", 1300, Lily);
        Assert.Equal(3, book.Flags.Count);
        Assert.Equal(Lily, book.FlagAt("st-france", 1300)!.FileName);
        book = book.WithFlag("st-france", 1300, null);
        Assert.Equal(2, book.Flags.Count);
        Assert.Equal(Lily, book.FlagAt("st-france", 1500)!.FileName);
        Assert.False(book.IsEmpty);
        Assert.True(book.WithFlag("st-france", null, null).WithFlag("st-france", 1789, null).IsEmpty);
    }

    [Fact]
    public void Two_flags_of_one_state_with_one_start_are_refused()
    {
        List<StateFlag> flags = new List<StateFlag> { new StateFlag("st-a", 5, Lily), new StateFlag("st-a", 5, Eagle), new StateFlag("st-b", 5, Eagle) };
        ArgumentException error = Assert.Throws<ArgumentException>(() => new CharacterBook(new Character[0], new Marriage[0], new Lineage[0],
            new StateFunction[0], new Holding[0], new AttributeDefinition[0], new AttributeDefinition[0], new StateValue[0],
            new RelationKind[0], new StateRelation[0], new League[0], flags));
        Assert.Contains("two flags from 5", error.Message);
    }

    [Theory]
    [InlineData("flag.svg", true)]
    [InlineData("FLAG.PNG", true)]
    [InlineData("flag.jpeg", true)]
    [InlineData("flag.gif", false)]
    [InlineData("../flag.png", false)]
    [InlineData("maps/flag.png", false)]
    [InlineData("C:flag.png", false)]
    [InlineData("NUL.svg", false)]
    [InlineData("a|b.png", false)]
    [InlineData("", false)]
    public void Only_plain_svg_png_and_jpeg_names_can_name_a_flag(string name, bool allowed)
    {
        Assert.Equal(allowed, StateFlag.IsFlagFileName(name));
        if (!allowed)
        {
            Assert.Throws<ArgumentException>(() => new StateFlag("st-a", null, name));
        }
    }

    [Fact]
    public void Background_images_and_flags_share_the_plain_name_check_with_their_own_endings()
    {
        Assert.True(BackgroundImage.IsPlainFileName("map.background.webp"));
        Assert.False(BackgroundImage.IsPlainFileName("map.background.svg"));
        Assert.False(StateFlag.IsFlagFileName("flag.webp"));
        Assert.False(PlainFileName.IsPlain("..", new[] { ".png" }));
        Assert.True(PlainFileName.HasEnding("x.PnG", new[] { ".png" }));
    }

    [Fact]
    public void The_command_sets_and_removes_a_flag_as_one_undo_step_each()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new SetStateFlagCommand("st-france", null, Lily)).WasDone);
        Assert.True(editor.Execute(new SetStateFlagCommand("st-france", 1300, Eagle)).WasDone);
        Assert.Equal(Eagle, editor.Characters.FlagAt("st-france", 1400)!.FileName);

        // The same picture again changes nothing; removing a missing flag is refused.
        Assert.False(editor.Execute(new SetStateFlagCommand("st-france", 1300, Eagle)).WasDone);
        Assert.Contains("no flag", editor.Execute(new SetStateFlagCommand("st-france", 1500, null)).RefusalReason);
        Assert.Contains("picture", editor.Execute(new SetStateFlagCommand("st-france", null, "../x.png")).RefusalReason);
        Assert.Contains("number", editor.Execute(new SetStateFlagCommand("st-france", double.NaN, Lily)).RefusalReason);

        Assert.True(editor.Execute(new SetStateFlagCommand("st-france", 1300, null)).WasDone);
        Assert.Equal(Lily, editor.Characters.FlagAt("st-france", 1400)!.FileName);
        Assert.Equal("Remove flag", editor.Undo());
        Assert.Equal(Eagle, editor.Characters.FlagAt("st-france", 1400)!.FileName);
        Assert.Equal("Set flag", editor.Undo());
        Assert.Single(editor.Characters.Flags);
    }

    [Fact]
    public void Removing_a_state_removes_its_flags_in_the_same_undo_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        Assert.True(editor.Execute(new CreateAttributeCommand(StateModelTests.Realms())).WasDone);
        Assert.True(editor.Execute(new SetStateFlagCommand("st-paris", null, Lily)).WasDone);
        Assert.True(editor.Execute(new SetStateFlagCommand("st-france", null, Eagle)).WasDone);
        Assert.True(editor.Execute(new SetStateFlagCommand("st-missing-already", null, Tricolour)).WasDone);

        Assert.True(editor.Execute(new RemoveStateCommand("at-states", "st-paris")).WasDone);
        Assert.Null(editor.Characters.FlagAt("st-paris", 0));
        Assert.NotNull(editor.Characters.FlagAt("st-france", 0));
        Assert.NotNull(editor.Characters.FlagAt("st-missing-already", 0));  // never removed by the app
        Assert.Equal("Remove state", editor.Undo());
        Assert.Equal(Lily, editor.Characters.FlagAt("st-paris", 0)!.FileName);
    }
}
