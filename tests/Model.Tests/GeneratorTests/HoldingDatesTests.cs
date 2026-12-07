// HoldingDatesTests.cs
//
// WHAT: the date generator of the functions (HoldingDates.cs): a random
// end between the previous holder's last year and the holder's death,
// "until death", the chain of "Generate all", the problems it reports,
// and the one-step command that saves the result (ChangeHoldingsCommand).

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class HoldingDatesTests
{
    // Three kings: Robert (dies 1050) from 1000, Hugh (dies 1080) from 1040 and Odo (dies 1100) from 1080, with no ends; Anna has no death.
    private static CharacterBook Kings()
    {
        Character robert = new Character("ch-robert", "Robert") { Death = new CharacterDate(1050, "") };
        Character hugh = new Character("ch-hugh", "Hugh") { Death = new CharacterDate(1080, "") };
        Character odo = new Character("ch-odo", "Odo") { Death = new CharacterDate(1100, "") };
        Character anna = new Character("ch-anna", "Anna");
        return new CharacterBook(new[] { robert, hugh, odo, anna }, new List<Marriage>(), new List<Lineage>())
            .WithFunction(new StateFunction("fn-king", "st-france", "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-council", "st-france", "Council") { Seats = 3 })
            .WithHolding(new Holding("hd-robert", "ch-robert", "fn-king") { Start = 1000, End = 1040 })
            .WithHolding(new Holding("hd-hugh", "ch-hugh", "fn-king") { Start = 1040 })
            .WithHolding(new Holding("hd-odo", "ch-odo", "fn-king") { Start = 1080 });
    }

    [Fact]
    public void A_random_end_lies_after_the_start_and_no_later_than_the_death()
    {
        CharacterBook book = Kings();
        for (int seed = 1; seed <= 200; seed++)
        {
            GeneratedHolding made = HoldingDates.Generate(book, book.FindHolding("hd-hugh")!, false, new SeededRandom(seed));
            Assert.Null(made.Problem);
            Assert.Equal(1040, made.Holding!.Start);
            Assert.InRange(made.Holding.End!.Value, 1041, 1080);
            Assert.Equal(System.Math.Floor(made.Holding.End.Value), made.Holding.End.Value);  // whole years
        }
    }

    [Fact]
    public void The_same_seed_gives_the_same_year()
    {
        CharacterBook book = Kings();
        Holding hugh = book.FindHolding("hd-hugh")!;
        Assert.Equal(
            HoldingDates.Generate(book, hugh, false, new SeededRandom(42)).Holding!.End,
            HoldingDates.Generate(book, hugh, false, new SeededRandom(42)).Holding!.End);
    }

    [Fact]
    public void Until_death_takes_the_death_itself()
    {
        CharacterBook book = Kings();
        GeneratedHolding made = HoldingDates.Generate(book, book.FindHolding("hd-hugh")!, true, new SeededRandom(1));
        Assert.Equal(1080, made.Holding!.End);
    }

    [Fact]
    public void A_holding_with_no_start_starts_at_the_previous_holders_last_year()
    {
        // Two holdings with no start: they sort in the order they were made. Robert's has no end,
        // so his last year is his death (1050), and Hugh's starts there.
        CharacterBook book = Kings()
            .WithHoldingChanged(new Holding("hd-robert", "ch-robert", "fn-king"))
            .WithHoldingChanged(new Holding("hd-hugh", "ch-hugh", "fn-king"));
        GeneratedHolding hugh = HoldingDates.Generate(book, book.FindHolding("hd-hugh")!, true, new SeededRandom(1));
        Assert.Equal(1050, hugh.Holding!.Start);
        Assert.Equal(1080, hugh.Holding.End);

        // The first one has nobody before it: a random end needs a start.
        GeneratedHolding robert = HoldingDates.Generate(book, book.FindHolding("hd-robert")!, false, new SeededRandom(1));
        Assert.Contains("no start", robert.Problem);

        // "Until death" needs no start.
        Assert.Equal(1050, HoldingDates.Generate(book, book.FindHolding("hd-robert")!, true, new SeededRandom(1)).Holding!.End);
    }

    [Fact]
    public void Generate_all_builds_a_chain_of_reigns()
    {
        CharacterBook book = Kings();
        (List<Holding> changed, List<string> problems) = HoldingDates.GenerateAll(book, "fn-king", false, new SeededRandom(7));
        Assert.Empty(problems);
        Assert.Equal(new[] { "hd-robert", "hd-hugh", "hd-odo" }, changed.ConvertAll(holding => holding.Id));
        Assert.Equal(1000, changed[0].Start);
        Assert.InRange(changed[0].End!.Value, 1001, 1050);
        Assert.Equal(changed[0].End, changed[1].Start);
        Assert.InRange(changed[1].End!.Value, changed[1].Start!.Value + 1, 1080);
        Assert.Equal(changed[1].End, changed[2].Start);
        Assert.InRange(changed[2].End!.Value, changed[2].Start!.Value + 1, 1100);

        // Until death: each reign ends at the death, the next starts there.
        (List<Holding> deaths, _) = HoldingDates.GenerateAll(book, "fn-king", true, new SeededRandom(7));
        Assert.Equal(new double?[] { 1050, 1080, 1100 }, deaths.ConvertAll(holding => holding.End).ToArray());
        Assert.Equal(new double?[] { 1000, 1050, 1080 }, deaths.ConvertAll(holding => holding.Start).ToArray());

        // The command saves the whole chain as one step, and the seats are fine.
        CharacterEdit edit = new ChangeHoldingsCommand(changed).Apply(book);
        Assert.Null(edit.RefusalReason);
        Assert.Equal(changed[2].End, edit.Book!.FindHolding("hd-odo")!.End);
    }

    [Fact]
    public void A_holder_with_no_death_or_who_dies_too_early_is_reported_and_skipped()
    {
        CharacterBook book = Kings()
            .WithHolding(new Holding("hd-anna", "ch-anna", "fn-king") { Start = 1200 });
        GeneratedHolding anna = HoldingDates.Generate(book, book.FindHolding("hd-anna")!, false, new SeededRandom(1));
        Assert.Contains("no death year", anna.Problem);

        (List<Holding> changed, List<string> problems) = HoldingDates.GenerateAll(book, "fn-king", true, new SeededRandom(1));
        Assert.Single(problems);
        Assert.Equal(3, changed.Count);

        // Odo dies in 1100; a predecessor ruling until 1120 leaves him nothing.
        CharacterBook late = Kings()
            .WithHoldingChanged(new Holding("hd-hugh", "ch-hugh", "fn-king") { Start = 1040, End = 1120 })
            .WithHoldingChanged(new Holding("hd-odo", "ch-odo", "fn-king") { Start = 1120 });
        GeneratedHolding odo = HoldingDates.Generate(late, late.FindHolding("hd-odo")!, false, new SeededRandom(1));
        Assert.Contains("dies (1100)", odo.Problem);
    }

    [Fact]
    public void The_command_refuses_a_chain_that_overfills_the_seats()
    {
        CharacterBook book = Kings();
        Holding robert = book.FindHolding("hd-robert")! with { End = 1050 };  // overlaps Hugh from 1040
        CharacterEdit edit = new ChangeHoldingsCommand(new[] { robert }).Apply(book);
        Assert.NotNull(edit.RefusalReason);
    }

    [Fact]
    public void A_new_holder_of_a_one_seat_function_starts_where_the_last_one_ended()
    {
        CharacterBook book = Kings();
        Assert.Equal(1100, HoldingDates.StartForNewHolder(book, "fn-king", 1500));  // Odo has no end: his death
        book = book.WithHoldingChanged(new Holding("hd-odo", "ch-odo", "fn-king") { Start = 1080, End = 1095 });
        Assert.Equal(1095, HoldingDates.StartForNewHolder(book, "fn-king", 1500));
        Assert.Equal(1500, HoldingDates.StartForNewHolder(book, "fn-council", 1500));  // several seats: the date shown
        Assert.Null(HoldingDates.StartForNewHolder(book, "fn-council", null));
    }

    [Fact]
    public void Generate_all_moves_every_later_start_to_the_previous_end()
    {
        // Odo typed to start in 1090; with until death, Hugh's reign ends at his death in 1080, and Odo starts there.
        CharacterBook book = Kings().WithHoldingChanged(new Holding("hd-odo", "ch-odo", "fn-king") { Start = 1090 });
        (List<Holding> changed, _) = HoldingDates.GenerateAll(book, "fn-king", true, new SeededRandom(3));
        Assert.Equal(1080, changed.Find(holding => holding.Id == "hd-odo")!.Start);
    }

    [Fact]
    public void Holders_of_a_function_with_several_seats_are_dated_each_on_their_own()
    {
        CharacterBook book = Kings()
            .WithHolding(new Holding("hd-c1", "ch-robert", "fn-council") { Start = 1000 })
            .WithHolding(new Holding("hd-c2", "ch-hugh", "fn-council") { Start = 1010 });
        (List<Holding> changed, List<string> problems) = HoldingDates.GenerateAll(book, "fn-council", true, new SeededRandom(3));
        Assert.Empty(problems);
        Assert.Equal(1010, changed.Find(holding => holding.Id == "hd-c2")!.Start);  // not moved to Robert's death
        Assert.Equal(1080, changed.Find(holding => holding.Id == "hd-c2")!.End);
    }

    [Fact]
    public void A_new_king_starts_at_the_death_of_the_last_one_when_his_holding_has_no_end()
    {
        CharacterBook book = Kings();  // Odo, the last, has no end and dies in 1100
        Assert.Equal(1100, HoldingDates.StartForNewHolder(book, "fn-king", null));
    }
}
