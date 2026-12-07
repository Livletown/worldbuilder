// StateAttributeTests.cs
//
// WHAT: state attributes (format 1.18): a state's dated values (the latest
// start at or before the number wins), the book's rules (only the four
// kinds, values that fit, one value per state and start), changes that
// keep or drop values (a removed choice, a removed attribute, other
// changes of the book), the commands with undo, removing a state removes
// its values in the same undo step, and hiding by tag.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class StateAttributeTests
{
    internal static AttributeDefinition PoliticalSystem()
    {
        return AttributeDefinition.MakeCategory("at-system", "Political system", new[]
        {
            new CategoryChoice("cs-monarchy", "Monarchy", new MapColour(140, 40, 170)),
            new CategoryChoice("cs-republic", "Republic", new MapColour(60, 160, 70)),
        }).WithLabels(new[] { "laws" }, false);
    }

    // France: Monarchy from the start, Republic from 1300; Burgundy: levy 500 from 1100.
    internal static CharacterBook Book()
    {
        AttributeDefinition levy = AttributeDefinition.MakeNumber("at-levy", "Levy",
            new NumberScale(0, 1000, new MapColour(255, 255, 255), new MapColour(0, 0, 0)));
        return CharacterBook.Empty
            .WithStateAttribute(PoliticalSystem())
            .WithStateAttribute(levy)
            .WithStateValue("st-france", "at-system", null, AttributeValue.FromChoice("cs-monarchy"))
            .WithStateValue("st-france", "at-system", 1300, AttributeValue.FromChoice("cs-republic"))
            .WithStateValue("st-burgundy", "at-levy", 1100, AttributeValue.FromNumber(500));
    }

    [Fact]
    public void The_latest_value_that_has_begun_holds()
    {
        CharacterBook book = Book();
        Assert.Equal("cs-monarchy", book.StateValueAt("st-france", "at-system", double.NegativeInfinity)!.ChoiceId);
        Assert.Equal("cs-monarchy", book.StateValueAt("st-france", "at-system", 1299.5)!.ChoiceId);
        Assert.Equal("cs-republic", book.StateValueAt("st-france", "at-system", 1300)!.ChoiceId);
        Assert.Null(book.StateValueAt("st-burgundy", "at-levy", 1099));
        Assert.Equal(500, book.StateValueAt("st-burgundy", "at-levy", 2000)!.Number);
        Assert.Null(book.StateValueAt("st-burgundy", "at-system", 2000));
        Assert.Equal(new double?[] { null, 1300 }, book.StateValuesOf("st-france", "at-system").ConvertAll(v => v.From));
        Assert.Equal("from 1300", book.StateValuesOf("st-france", "at-system")[1].FromInWords);
        Assert.Empty(book.StateValuesOf("st-paris", "at-system"));
        Assert.False(book.IsEmpty);
        Assert.Equal(new[] { "laws" }, book.StateAttributeTags());
    }

    [Fact]
    public void Setting_at_the_same_start_replaces_and_null_clears()
    {
        CharacterBook book = Book().WithStateValue("st-france", "at-system", 1300, AttributeValue.FromChoice("cs-monarchy"));
        Assert.Equal(3, book.StateValues.Count);
        Assert.Equal("cs-monarchy", book.StateValueAt("st-france", "at-system", 1400)!.ChoiceId);
        book = book.WithStateValue("st-france", "at-system", 1300, null);
        Assert.Single(book.StateValuesOf("st-france", "at-system"));
    }

    [Fact]
    public void The_book_refuses_broken_values_and_kinds()
    {
        CharacterBook book = Book();
        Assert.Throws<System.ArgumentException>(() => book.WithStateValue("st-paris", "at-system", null, AttributeValue.FromNumber(3)));
        Assert.Throws<System.ArgumentException>(() => book.WithStateValue("st-paris", "at-system", null, AttributeValue.FromChoice("cs-gone")));
        Assert.Throws<System.ArgumentException>(() => book.WithStateValue("st-paris", "at-missing", null, AttributeValue.FromText("x")));
        Assert.Throws<System.ArgumentException>(() => book.WithStateAttribute(StateModelTests.Realms()));
        Assert.Throws<System.ArgumentException>(() => book.WithStateAttribute(PoliticalSystem()));  // the same ID twice

        // Two values of one state and attribute with the same start (written by hand, for example).
        System.ArgumentException error = Assert.Throws<System.ArgumentException>(() => new CharacterBook(new Character[0], new Marriage[0],
            new Lineage[0], new StateFunction[0], new Holding[0], new AttributeDefinition[0], new[] { PoliticalSystem() }, new[]
            {
                new StateValue("st-a", "at-system", 1000, AttributeValue.FromChoice("cs-monarchy")),
                new StateValue("st-a", "at-system", 1000, AttributeValue.FromChoice("cs-republic")),
            }));
        Assert.Contains("two values of 'Political system' from 1000", error.Message);

        // A value of a state that does not exist is accepted (kept from a file, ignored).
        Assert.NotNull(book.WithStateValue("st-nowhere", "at-system", null, AttributeValue.FromChoice("cs-monarchy")));
    }

    [Fact]
    public void Other_changes_keep_the_state_attributes_and_removals_drop_their_values()
    {
        CharacterBook book = Book().WithAdded(new Character("ch-anna", "Anna"))
            .WithCharacterAttribute(CharacterAttributeTests.Faith())
            .WithFunction(new StateFunction("fn-king", "st-france", "King") { IsHeadOfState = true })
            .WithoutCharacterAttribute("at-faith");
        Assert.Equal(2, book.StateAttributes.Count);
        Assert.Equal(3, book.StateValues.Count);

        // The choice "Republic" removed: France keeps only "Monarchy".
        AttributeDefinition fewer = PoliticalSystem().WithChoices(new[] { PoliticalSystem().Choices[0] });
        CharacterBook changed = book.WithStateAttributeChanged(fewer);
        Assert.Single(changed.StateValuesOf("st-france", "at-system"));
        Assert.Equal(new[] { "laws" }, changed.FindStateAttribute("at-system")!.Tags);

        CharacterBook removed = book.WithoutStateAttribute("at-system");
        Assert.Null(removed.FindStateAttribute("at-system"));
        Assert.Single(removed.StateValues);
        Assert.Same(removed, removed.WithoutStateAttribute("at-system"));

        CharacterBook noBurgundy = book.WithoutStateValuesOfStates(new[] { "st-burgundy" });
        Assert.Equal(2, noBurgundy.StateValues.Count);
        Assert.Same(noBurgundy, noBurgundy.WithoutStateValuesOfStates(new[] { "st-burgundy" }));
    }

    [Fact]
    public void Commands_are_one_undo_step_each()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
        Assert.False(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
        Assert.False(editor.Execute(new AddStateAttributeCommand(StateModelTests.Realms())).WasDone);
        Assert.True(editor.Execute(new SetStateValueCommand("st-france", "at-system", 1300, AttributeValue.FromChoice("cs-republic"))).WasDone);
        CommandResult same = editor.Execute(new SetStateValueCommand("st-france", "at-system", 1300, AttributeValue.FromChoice("cs-republic")));
        Assert.Equal("Nothing changed.", same.RefusalReason);
        Assert.False(editor.Execute(new SetStateValueCommand("st-france", "at-system", null, AttributeValue.FromYesNo(true))).WasDone);
        Assert.False(editor.Execute(new SetStateValueCommand("st-france", "at-gone", null, AttributeValue.FromYesNo(true))).WasDone);
        Assert.False(editor.Execute(new SetStateValueCommand("st-france", "at-system", double.NaN, AttributeValue.FromChoice("cs-republic"))).WasDone);

        Assert.True(editor.Execute(new ChangeStateAttributeCommand(PoliticalSystem().WithChoices(new[] { PoliticalSystem().Choices[0] }))).WasDone);
        Assert.Empty(editor.Characters.StateValues);
        editor.Undo();
        Assert.Single(editor.Characters.StateValues);  // the choice and France's value come back together

        Assert.False(editor.Execute(new ChangeStateAttributeCommand(AttributeDefinition.MakeText("at-system", "System"))).WasDone);
        Assert.True(editor.Execute(new RemoveStateAttributeCommand("at-system")).WasDone);
        Assert.Empty(editor.Characters.StateAttributes);
        Assert.Equal("Remove state attribute", editor.Undo());
        Assert.Equal("cs-republic", editor.Characters.StateValueAt("st-france", "at-system", 1300)!.ChoiceId);

        Assert.True(editor.Execute(new SetStateValueCommand("st-france", "at-system", 1300, null)).WasDone);
        Assert.Empty(editor.Characters.StateValues);
        Assert.False(editor.Execute(new RemoveStateAttributeCommand("at-gone")).WasDone);
    }

    [Fact]
    public void Removing_a_state_removes_its_values_in_the_same_undo_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        Assert.True(editor.Execute(new CreateAttributeCommand(StateModelTests.Realms())).WasDone);
        Assert.True(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
        Assert.True(editor.Execute(new SetStateValueCommand("st-burgundy", "at-system", null, AttributeValue.FromChoice("cs-monarchy"))).WasDone);
        Assert.True(editor.Execute(new SetStateValueCommand("st-france", "at-system", null, AttributeValue.FromChoice("cs-monarchy"))).WasDone);

        Assert.True(editor.Execute(new RemoveStateCommand("at-states", "st-burgundy")).WasDone);
        Assert.Equal("st-france", Assert.Single(editor.Characters.StateValues).StateId);
        Assert.Equal("Remove state", editor.Undo());
        Assert.Equal(2, editor.Characters.StateValues.Count);
    }

    [Fact]
    public void Hiding_a_tag_reaches_state_attributes_in_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
        Assert.True(editor.Execute(new AddCharacterAttributeCommand(CharacterAttributeTests.Faith().WithLabels(new[] { "laws" }, false))).WasDone);
        Assert.True(editor.HideOrShowTag("Laws", true).WasDone);
        Assert.True(editor.Characters.FindStateAttribute("at-system")!.Hidden);
        Assert.True(editor.Characters.FindCharacterAttribute("at-faith")!.Hidden);
        Assert.Equal("Hide tag", editor.Undo());
        Assert.False(editor.Characters.FindStateAttribute("at-system")!.Hidden);
        Assert.False(editor.Characters.FindCharacterAttribute("at-faith")!.Hidden);
        Assert.False(editor.HideOrShowTag("laws", false).WasDone);  // already shown
    }

    [Fact]
    public void Hiding_by_tag_with_only_state_attributes_tagged_still_works()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
        Assert.True(editor.Execute(new HideCharacterAttributesByTagCommand("laws", true)).WasDone);
        Assert.True(editor.Characters.FindStateAttribute("at-system")!.Hidden);
        CommandResult again = editor.Execute(new HideCharacterAttributesByTagCommand("laws", true));
        Assert.Contains("No character or state attribute has the tag 'laws'", again.RefusalReason);
    }

    [Fact]
    public void An_infinite_start_is_refused_and_minus_zero_is_zero()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddStateAttributeCommand(PoliticalSystem())).WasDone);
        Assert.False(editor.Execute(new SetStateValueCommand("st-a", "at-system", double.PositiveInfinity, AttributeValue.FromChoice("cs-monarchy"))).WasDone);

        // 0 and -0 are the same start: two such values are refused, as Matches finds them the same.
        Assert.Throws<System.ArgumentException>(() => new CharacterBook(new Character[0], new Marriage[0],
            new Lineage[0], new StateFunction[0], new Holding[0], new AttributeDefinition[0], new[] { PoliticalSystem() }, new[]
            {
                new StateValue("st-a", "at-system", 0.0, AttributeValue.FromChoice("cs-monarchy")),
                new StateValue("st-a", "at-system", -0.0, AttributeValue.FromChoice("cs-republic")),
            }));
    }
}
