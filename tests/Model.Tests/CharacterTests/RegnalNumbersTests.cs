// RegnalNumbersTests.cs
//
// WHAT: the numbers of rulers who share a name (RegnalNumbers.cs): counted in
// the order of time, for each office apart; a name held once has none; a number
// set by hand or typed in the name counts; and where the number is written
// (NumberedName.cs, RomanNumbers.cs).
// WHY: the project owner's example must read as: Harold I, Harold II.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class RegnalNumbersTests
{
    private const string King = "fn-king";

    // One king after another, ten years each from the year 1000: "ch-0", "ch-1"...
    private static CharacterBook Kings(params string[] names)
    {
        CharacterBook book = CharacterBook.Empty.WithFunction(new StateFunction(King, "st-1", "King") { IsHeadOfState = true });
        for (int i = 0; i < names.Length; i++)
        {
            book = book.WithAdded(new Character("ch-" + i, names[i])).WithHolding(Reign("hd-" + i, "ch-" + i, 1000 + (10 * i)));
        }

        return book;
    }

    private static Holding Reign(string id, string characterId, double start, string functionId = King)
    {
        return new Holding(id, characterId, functionId) { Start = start, End = start + 10 };
    }

    private static List<string> Names(CharacterBook book)
    {
        return book.HoldingsInOrder(King).ConvertAll(holding => book.WholeNameOf(book.Find(holding.CharacterId)!, King));
    }

    private static CharacterBook WithNumber(CharacterBook book, string holdingId, int? number)
    {
        return book.WithHoldingChanged(book.FindHolding(holdingId)! with { RegnalNumber = number });
    }

    [Fact]
    public void Kings_of_the_same_name_are_numbered_in_the_order_of_time()
    {
        Assert.Equal(new[] { "Harold I", "Edwin", "Harold II", "Harold III" }, Names(Kings("Harold", "Edwin", "harold", "Harold")).ConvertAll(Capital));

        static string Capital(string name)
        {
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }
    }

    [Fact]
    public void One_added_earlier_moves_the_others_up_and_one_removed_moves_them_down()
    {
        CharacterBook book = Kings("Harold", "Harold");
        CharacterBook more = book.WithAdded(new Character("ch-old", "Harold")).WithHolding(Reign("hd-old", "ch-old", 900));
        Assert.Equal(new[] { "Harold I", "Harold II", "Harold III" }, Names(more));
        Assert.Equal("Harold II", more.WholeNameOf(more.Find("ch-0")!));
        Assert.Equal(new[] { "Harold" }, Names(book.WithRemoved("ch-0")));
    }

    [Fact]
    public void Whoever_comes_back_to_the_throne_keeps_one_number()
    {
        CharacterBook book = Kings("Harold", "Harold").WithHolding(Reign("hd-again", "ch-0", 1050));
        Assert.Equal(new[] { "Harold I", "Harold II", "Harold I" }, Names(book));
    }

    [Fact]
    public void Someone_dead_before_their_reign_never_reigned()
    {
        CharacterBook book = Kings("Harold", "Harold", "Harold");
        book = book.WithChanged(book.Find("ch-1")! with { Death = new CharacterDate(1009, "") });
        Assert.Equal(new[] { "Harold I", "Harold", "Harold II" }, Names(book));

        // Dying in the very year still counts.
        book = book.WithChanged(book.Find("ch-1")! with { Death = new CharacterDate(1010, "") });
        Assert.Equal(new[] { "Harold I", "Harold II", "Harold III" }, Names(book));
    }

    [Fact]
    public void A_number_set_by_hand_counts_and_the_next_ones_go_on_from_it()
    {
        CharacterBook book = WithNumber(Kings("Harold", "Harold", "Harold"), "hd-1", 4);
        Assert.Equal(new[] { "Harold I", "Harold IV", "Harold V" }, Names(book));
        Assert.Equal(new Dictionary<string, int> { ["ch-1"] = 4 }, RegnalNumbers.SetByHand(book, King));

        // 0: a usurper whom nobody counts. A single name may be given its I.
        Assert.Equal(new[] { "Harold I", "Harold", "Harold II" }, Names(WithNumber(book, "hd-1", 0)));
        Assert.Equal(new[] { "Harold I" }, Names(WithNumber(Kings("Harold"), "hd-0", 1)));
        Assert.Equal(new[] { "Harold", "Harold" }, Names(WithNumber(Kings("Harold", "Harold"), "hd-1", 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Holding("hd-1", "ch-1", King) { RegnalNumber = -1 });
    }

    [Fact]
    public void A_number_set_by_hand_follows_to_a_second_reign()
    {
        CharacterBook book = WithNumber(Kings("Harold", "Edwin"), "hd-0", 6);
        book = new AddHoldingCommand(Reign("hd-again", "ch-0", 1050)).Apply(book).Book!;
        Assert.Equal(new[] { "Edwin", "Harold VI" }, Names(book.WithoutHolding("hd-0")));
    }

    [Fact]
    public void A_number_typed_in_the_name_counts_and_is_not_written_twice()
    {
        Assert.Equal(new[] { "Harold I", "Harold II", "Harold III" }, Names(Kings("Harold", "Harold II", "Harold")));
        CharacterBook book = Kings("Harold II");
        Assert.Equal(new[] { "Harold II" }, Names(book));
        Assert.Equal("Harold II", book.ShortNameOf(book.Find("ch-0")!));
    }

    [Fact]
    public void Each_office_counts_for_itself()
    {
        // James, sixth of Scotland in 1567, first of England in 1603, where a second one follows.
        CharacterBook book = CharacterBook.Empty
            .WithFunction(new StateFunction("fn-england", "st-e", "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-scotland", "st-s", "King") { IsHeadOfState = true })
            .WithAdded(new Character("ch-6", "James"))
            .WithAdded(new Character("ch-7", "James"))
            .WithHolding(Reign("hd-1", "ch-6", 1567, "fn-scotland") with { RegnalNumber = 6 })
            .WithHolding(Reign("hd-2", "ch-6", 1603, "fn-england"))
            .WithHolding(Reign("hd-3", "ch-7", 1685, "fn-england"));
        Character james = book.Find("ch-6")!;
        Assert.Equal("James VI", book.WholeNameOf(james, "fn-scotland"));
        Assert.Equal("James I", book.WholeNameOf(james, "fn-england"));
        Assert.Equal("James VI and I", book.WholeNameOf(james));
        Assert.Equal("James II", book.WholeNameOf(book.Find("ch-7")!));
        Assert.Equal("James 6", book.SortNameOf(james));
        Assert.Equal("James 1", book.SortNameOf(james, "fn-england"));
    }

    [Fact]
    public void Rulers_are_numbered_and_councillors_are_not_unless_the_user_decides()
    {
        CharacterBook book = Kings("Harold", "Harold");
        StateFunction king = book.FindFunction(King)!;
        Assert.True(king.NumbersNames);
        Assert.False((king with { IsHeadOfState = false }).NumbersNames);
        Assert.False((king with { Seats = 12 }).NumbersNames);
        Assert.True((king with { Seats = 12, NumbersNamesChoice = true }).NumbersNames);
        Assert.Equal(new[] { "Harold", "Harold" }, Names(book.WithFunctionChanged(king with { NumbersNamesChoice = false })));
    }

    [Theory]
    [InlineData("Charles", "The Bold", "Karling", "Charles II “The Bold” Karling")]
    [InlineData("Charles", "", "Karling", "Charles II")]
    [InlineData("Charles Karling", "", "Karling", "Charles II Karling")]
    [InlineData("Charles Karling", "The Bold", "Karling", "Charles II “The Bold” Karling")]
    [InlineData("Philippe de Valois", "", "Valois", "Philippe II de Valois")]
    [InlineData("Philippe de Valois", "The Fortunate", "Valois", "Philippe II “The Fortunate” de Valois")]
    [InlineData("Anna von der Aue", "", "", "Anna II von der Aue")]
    [InlineData("Aldric the Old", "", "", "Aldric II the Old")]
    [InlineData("John Paul", "", "", "John Paul II")]
    [InlineData("Charles", "The Bold", "of Charles", "Charles II “The Bold”")]
    [InlineData("Charles", "The Bold", "Charles", "Charles II “The Bold”")]
    [InlineData("Harold V", "", "", "Harold V")]
    [InlineData("", "The Bold", "", "“The Bold”")]
    public void The_number_comes_after_the_first_name(string name, string nickname, string dynasty, string expected)
    {
        Assert.Equal(expected, CharacterNames.Write(name, "II", nickname, dynasty));
    }

    [Theory]
    [InlineData("Harold", "Harold", null, "")]
    [InlineData("Harold IV Karling", "Harold", 4, "Karling")]
    [InlineData("Harold III of Dunmere", "Harold", 3, "of Dunmere")]
    [InlineData("Charles d'Anjou", "Charles", null, "d'Anjou")]
    [InlineData("Abd al-Rahman", "Abd al-Rahman", null, "")]
    [InlineData("Henry C", "Henry C", null, "")]
    [InlineData("X", "X", null, "")]
    [InlineData("Harold \"The Bold\"", "Harold", null, "\"The Bold\"")]
    [InlineData("Harold II “The Bold”", "Harold", 2, "“The Bold”")]
    [InlineData("Harold II Godwinson", "Harold", 2, "Godwinson")]
    [InlineData("Harold Godwinson", "Harold Godwinson", null, "")]
    [InlineData("Malcolm X Little", "Malcolm X Little", null, "")]
    [InlineData("The Raven", "The Raven", null, "")]
    [InlineData("Karling", "Karling", null, "")]
    [InlineData("", "", null, "")]
    public void A_name_is_cut_around_the_place_of_the_number(string name, string first, int? typed, string end)
    {
        Assert.Equal(new NumberedName(first, typed, end), NumberedName.Of(name, "Karling"));
    }

    [Theory]
    [InlineData(1, "I")]
    [InlineData(4, "IV")]
    [InlineData(9, "IX")]
    [InlineData(14, "XIV")]
    [InlineData(39, "XXXIX")]
    public void Small_roman_numbers_are_written_and_read(int number, string text)
    {
        Assert.Equal(text, RomanNumbers.Write(number));
        Assert.Equal(number, RomanNumbers.Read(text));
    }

    [Fact]
    public void Other_roman_numbers_are_written_only()
    {
        Assert.Equal("MCMXCIV", RomanNumbers.Write(1994));
        Assert.Null(RomanNumbers.Read("XL"));
        Assert.Null(RomanNumbers.Read("IIII"));
        Assert.Null(RomanNumbers.Read("iv"));
        Assert.Throws<ArgumentOutOfRangeException>(() => RomanNumbers.Write(0));
    }

    [Fact]
    public void The_timeline_and_a_copied_office_keep_the_numbers()
    {
        CharacterBook book = Kings("Harold", "Harold");
        Assert.Equal(new[] { "Harold I", "Harold II" }, Reigns.Of(book, "st-1").ConvertAll(reign => reign.Name));

        StateFunction plain = book.FindFunction(King)! with { NumbersNamesChoice = false };
        CharacterBook pasted = new PasteFunctionsCommand(new[] { plain }, "st-2").Apply(CharacterBook.Empty).Book!;
        Assert.False(Assert.Single(pasted.Functions).NumbersNames);
    }

    [Fact]
    public void Thousands_of_rulers_are_named_quickly()
    {
        // 3,000 kings of ten names: naming them all must not count them all again for each.
        string[] names = new string[3000];
        for (int i = 0; i < names.Length; i++)
        {
            names[i] = "Name" + (i % 10);
        }

        CharacterBook book = CharacterBook.Empty.WithFunction(new StateFunction(King, "st-1", "King") { IsHeadOfState = true });
        List<Character> people = new List<Character>();
        List<Holding> holdings = new List<Holding>();
        for (int i = 0; i < names.Length; i++)
        {
            people.Add(new Character("ch-" + i, names[i]));
            holdings.Add(Reign("hd-" + i, "ch-" + i, i));
        }

        book = new CharacterBook(people, new List<Marriage>(), new List<Lineage>(), book.Functions, holdings);
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal("Name9 CCC", people.ConvertAll(book.WholeNameOf)[2999]);
        Assert.True(watch.ElapsedMilliseconds < 2000, "Naming 3,000 rulers took " + watch.ElapsedMilliseconds + " ms.");
    }
}
