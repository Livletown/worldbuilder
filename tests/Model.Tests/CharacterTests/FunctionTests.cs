// FunctionTests.cs
//
// WHAT: functions of states and their holders (format 1.15): the book's
// rules (one head per state, a holding does not end before it starts),
// who holds a function at a number (a dead holder holds nothing), the
// seat check (a successor may start at the death, two at once are
// refused), the commands with undo, removing a character or a state
// removes what depends on it in the same undo step, and the higher-ranked
// parent of the lineage rule.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class FunctionTests
{
    // Robert (1000-1050) and Hugh (born 1020), with "King of France" (head) and "Chancellor".
    internal static CharacterBook Kingdom()
    {
        Character robert = new Character("ch-robert", "Robert") { Birth = new CharacterDate(970, ""), Death = new CharacterDate(1050, "") };
        Character hugh = new Character("ch-hugh", "Hugh") { Birth = new CharacterDate(1020, ""), FatherId = "ch-robert" };
        Character anna = new Character("ch-anna", "Anna");
        return new CharacterBook(new[] { robert, hugh, anna }, new List<Marriage>(), new List<Lineage>())
            .WithFunction(new StateFunction("fn-king", "st-france", "King of France") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-chancellor", "st-france", "Chancellor"))
            .WithHolding(new Holding("hd-1", "ch-robert", "fn-king") { Start = 1000 });
    }

    private static CharacterEdit Run(CharacterBook book, ICharacterCommand command)
    {
        return command.Apply(book);
    }

    [Fact]
    public void A_state_has_one_head_and_a_holding_never_ends_before_it_starts()
    {
        CharacterBook book = Kingdom();
        Assert.Throws<ArgumentException>(() => book.WithFunction(new StateFunction("fn-emperor", "st-france", "Emperor") { IsHeadOfState = true }));
        Assert.Throws<ArgumentException>(() => book.WithHolding(new Holding("hd-2", "ch-hugh", "fn-chancellor") { Start = 1060, End = 1050 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StateFunction("fn-x", "st-france", "X") { Seats = 0 });
        Assert.Throws<ArgumentException>(() => book.WithFunction(new StateFunction("fn-king", "st-paris", "Count")));

        // Another state may have its own head; loose holdings (a person gone) are kept and ignored.
        CharacterBook more = book.WithFunction(new StateFunction("fn-duke", "st-burgundy", "Duke") { IsHeadOfState = true })
            .WithHolding(new Holding("hd-ghost", "ch-gone", "fn-duke"));
        Assert.Equal("fn-duke", more.HeadOf("st-burgundy")!.Id);
        Assert.Empty(more.HoldersAt("fn-duke", 1000));
    }

    [Fact]
    public void A_holder_holds_from_the_start_until_the_end_or_their_death()
    {
        CharacterBook book = Kingdom();
        Assert.Empty(book.HoldersAt("fn-king", 999));
        Assert.Equal("ch-robert", Assert.Single(book.HoldersAt("fn-king", 1000)).Id);
        Assert.Equal("ch-robert", Assert.Single(book.HoldersAt("fn-king", 1049)).Id);
        Assert.Empty(book.HoldersAt("fn-king", 1050));  // dead in 1050: no end needed

        Holding ended = book.FindHolding("hd-1")! with { End = 1040 };
        Assert.Empty(book.WithHoldingChanged(ended).HoldersAt("fn-king", 1045));
        Assert.Equal("1000 to 1040", ended.NumbersInWords);
        Assert.Equal("from 1000", book.FindHolding("hd-1")!.NumbersInWords);
    }

    [Fact]
    public void Seats_let_a_successor_start_at_the_death_but_not_before()
    {
        CharacterBook book = Kingdom();
        CharacterEdit successor = Run(book, new AddHoldingCommand(new Holding("hd-2", "ch-hugh", "fn-king") { Start = 1050 }));
        Assert.Null(successor.RefusalReason);
        Assert.Equal("ch-hugh", Assert.Single(successor.Book!.HoldersAt("fn-king", 1050)).Id);

        CharacterEdit early = Run(book, new AddHoldingCommand(new Holding("hd-2", "ch-hugh", "fn-king") { Start = 1040 }));
        Assert.Contains("1 seat", early.RefusalReason);
        Assert.Contains("1040", early.RefusalReason);

        // Two seats: co-rulers.
        CharacterBook twoSeats = Run(book, new ChangeFunctionCommand(book.FindFunction("fn-king")! with { Seats = 2 })).Book!;
        CharacterBook coRulers = Run(twoSeats, new AddHoldingCommand(new Holding("hd-2", "ch-hugh", "fn-king") { Start = 1040 })).Book!;
        Assert.Equal(2, coRulers.HoldersAt("fn-king", 1045).Count);

        // Back to one seat would overfill it: refused.
        Assert.NotNull(Run(coRulers, new ChangeFunctionCommand(coRulers.FindFunction("fn-king")! with { Seats = 1 })).RefusalReason);
        Assert.Null(SeatCheck.Problem(coRulers, "fn-king"));
    }

    [Fact]
    public void An_overfilled_function_can_still_be_mended_step_by_step()
    {
        // Robert's death typed as 1060 after Hugh started in 1050: two kings from 1050 to 1060.
        CharacterBook book = Run(Kingdom(), new AddHoldingCommand(new Holding("hd-2", "ch-hugh", "fn-king") { Start = 1050 })).Book!;
        Character robert = book.Find("ch-robert")! with { Death = new CharacterDate(1060, "") };
        CharacterBook overfilled = book.WithChanged(robert);
        Assert.NotNull(SeatCheck.Problem(overfilled, "fn-king"));

        // Renaming the function is not blocked; ending Robert's holding mends it.
        Assert.Null(Run(overfilled, new ChangeFunctionCommand(overfilled.FindFunction("fn-king")! with { Name = "King of the Franks" })).RefusalReason);
        CharacterBook mended = Run(overfilled, new ChangeHoldingCommand(overfilled.FindHolding("hd-1")! with { End = 1050 })).Book!;
        Assert.Null(SeatCheck.Problem(mended, "fn-king"));

        // But a third king at the same time makes it worse: refused.
        Assert.Equal(2, SeatCheck.MostAtOnce(overfilled, "fn-king"));
        Assert.NotNull(Run(overfilled, new AddHoldingCommand(new Holding("hd-3", "ch-anna", "fn-king") { Start = 1055 })).RefusalReason);
    }

    [Fact]
    public void One_person_holding_a_function_twice_at_once_takes_one_seat()
    {
        CharacterBook book = Kingdom();
        CharacterEdit twice = Run(book, new AddHoldingCommand(new Holding("hd-2", "ch-robert", "fn-king") { Start = 1010, End = 1020 }));
        Assert.Null(twice.RefusalReason);
        Assert.Equal(1, SeatCheck.MostAtOnce(twice.Book!, "fn-king"));
        Assert.Single(twice.Book!.HoldersAt("fn-king", 1015));
    }

    [Fact]
    public void Marking_another_head_moves_the_mark_and_removing_cleans_up()
    {
        CharacterBook book = Kingdom();
        CharacterBook moved = Run(book, new ChangeFunctionCommand(book.FindFunction("fn-chancellor")! with { IsHeadOfState = true })).Book!;
        Assert.Equal("fn-chancellor", moved.HeadOf("st-france")!.Id);
        Assert.False(moved.FindFunction("fn-king")!.IsHeadOfState);

        CharacterBook noKing = Run(book, new RemoveFunctionCommand("fn-king")).Book!;
        Assert.Empty(noKing.Holdings);
        CharacterBook noRobert = book.WithRemoved("ch-robert");
        Assert.Empty(noRobert.Holdings);
        Assert.Equal(2, noRobert.Functions.Count);
        Assert.Equal("King of France", Assert.Single(book.FunctionsOf("st-france"), f => f.IsHeadOfState).Name);
    }

    [Fact]
    public void Removing_a_state_removes_its_functions_in_the_same_undo_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        Assert.True(editor.Execute(new CreateAttributeCommand(StateModelTests.Realms())).WasDone);
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert"))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-duke", "st-burgundy", "Duke") { IsHeadOfState = true })).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-france", "King") { IsHeadOfState = true })).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-robert", "fn-duke"))).WasDone);

        Assert.True(editor.Execute(new RemoveStateCommand("at-states", "st-burgundy")).WasDone);
        Assert.Null(editor.Characters.FindFunction("fn-duke"));
        Assert.Empty(editor.Characters.Holdings);
        Assert.NotNull(editor.Characters.FindFunction("fn-king"));

        Assert.Equal("Remove state", editor.Undo());
        Assert.NotNull(editor.Characters.FindFunction("fn-duke"));
        Assert.Single(editor.Characters.Holdings);
        editor.Redo();
        Assert.Null(editor.Characters.FindFunction("fn-duke"));

        // A step that removes no state leaves the characters alone.
        CharacterBook before = editor.Characters;
        Assert.True(editor.Execute(new ChangeStateCommand("at-states", editor.Attributes.Find("at-states")!.FindState("st-france")!.WithName("Francia"))).WasDone);
        Assert.Same(before, editor.Characters);
    }

    [Fact]
    public void The_higher_ranked_parent_is_the_one_holding_the_higher_function()
    {
        MapColour blue = new MapColour(0, 0, 200);
        Character father = new Character("ch-f", "Father") { LineageId = "ln-dad" };
        Character mother = new Character("ch-m", "Mother") { LineageId = "ln-mum" };
        CharacterBook book = new CharacterBook(new[] { father, mother }, new List<Marriage>(), new[]
        {
            new Lineage("ln-dad", "Dad", blue) { Rule = LineageRule.HigherRanked },
            new Lineage("ln-mum", "Mum", blue) { Rule = LineageRule.HigherRanked },
        });

        // Nobody holds anything: the father ranks higher.
        Assert.Equal("ln-dad", LineageInheritance.LineageOfChild(book, "ch-f", "ch-m"));

        // The mother is queen of a top state, the father duke of a state under it.
        CharacterBook ranked = book
            .WithFunction(new StateFunction("fn-queen", "st-france", "Queen") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-duke", "st-burgundy", "Duke") { IsHeadOfState = true })
            .WithHolding(new Holding("hd-1", "ch-m", "fn-queen") { Start = 1000 })
            .WithHolding(new Holding("hd-2", "ch-f", "fn-duke") { Start = 990 });
        Func<string, int> levels = FunctionRanks.StateLevelsOf(AttributeBook.Empty.WithNewAttribute(StateModelTests.Realms()));
        Assert.Equal("ln-mum", LineageInheritance.LineageOfChild(ranked, "ch-f", "ch-m", 1010, levels));
        Assert.Equal(1000, FunctionRanks.RankOf(ranked, "ch-m", 1010, levels));
        Assert.Equal(999, FunctionRanks.RankOf(ranked, "ch-f", 1010, levels));

        // Born before she became queen: the father (a duke) ranks higher.
        Assert.Equal("ln-dad", LineageInheritance.LineageOfChild(ranked, "ch-f", "ch-m", 995, levels));
    }
}
