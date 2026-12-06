// CharacterBookTests.cs
//
// WHAT: the book of characters (subset 1.9): family questions (children,
// siblings, marriages, in birth order), its rules (nobody is their own
// ancestor, parents exist...), removing a character with every link to
// them, and who is alive and how old at a date (LifeSpan).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class CharacterBookTests
{
    // Robert and Adela, their sons Hugh (1058) and William (1055), Robert's
    // son Odo (1060) with another woman, Matilda adopted by Robert.
    internal static CharacterBook Family()
    {
        List<Character> people = new List<Character>
        {
            new Character("ch-robert", "Robert") { Sex = Sex.Male, Birth = new CharacterDate(1032, ""), Death = new CharacterDate(1080, "") },
            new Character("ch-adela", "Adela") { Sex = Sex.Female, Birth = new CharacterDate(1035, "") },
            new Character("ch-hugh", "Hugh") { FatherId = "ch-robert", MotherId = "ch-adela", Birth = new CharacterDate(1058, "") },
            new Character("ch-william", "William") { FatherId = "ch-robert", MotherId = "ch-adela", Birth = new CharacterDate(1055, "") },
            new Character("ch-odo", "Odo") { FatherId = "ch-robert", OutOfWedlock = true, Birth = new CharacterDate(1060, "") },
            new Character("ch-matilda", "Matilda") { AdoptiveParentIds = new[] { "ch-robert" } },
        };
        List<Marriage> marriages = new List<Marriage>
        {
            new Marriage("mg-2", "ch-hugh", "ch-matilda") { Married = new CharacterDate(1080, "") },
            new Marriage("mg-1", "ch-robert", "ch-adela") { Married = new CharacterDate(1054, "") },
        };
        return new CharacterBook(people, marriages);
    }

    [Fact]
    public void Children_and_siblings_come_in_birth_order()
    {
        CharacterBook book = Family();
        Assert.Equal(new[] { "William", "Hugh", "Odo" }, Names(book.ChildrenOf("ch-robert", false)));
        Assert.Equal(new[] { "Matilda" }, Names(book.ChildrenOf("ch-robert", true)));
        Assert.Equal(new[] { "William", "Hugh" }, Names(book.ChildrenOf("ch-adela", false)));
        // Half-brother Odo counts; an adopted child does not.
        Assert.Equal(new[] { "William", "Odo" }, Names(book.SiblingsOf("ch-hugh")));
        Assert.Empty(book.SiblingsOf("ch-matilda"));
    }

    [Fact]
    public void Marriages_are_found_from_either_spouse()
    {
        CharacterBook book = Family();
        Assert.Equal("ch-adela", book.MarriagesOf("ch-robert")[0].OtherThan("ch-robert"));
        Assert.Equal("ch-robert", book.MarriagesOf("ch-adela")[0].OtherThan("ch-adela"));
        Assert.Single(book.MarriagesOf("ch-matilda"));
        Assert.Empty(book.MarriagesOf("ch-odo"));
    }

    [Fact]
    public void Nobody_can_be_their_own_ancestor()
    {
        CharacterBook book = Family();
        Character robert = book.Find("ch-robert")!;
        ArgumentException error = Assert.Throws<ArgumentException>(() => book.WithChanged(robert with { FatherId = "ch-hugh" }));
        Assert.Contains("own ancestor", error.Message);
        // Through adoption too.
        Assert.Throws<ArgumentException>(() => book.WithChanged(robert with { AdoptiveParentIds = new[] { "ch-matilda" } }));
        Assert.Throws<ArgumentException>(() => book.WithChanged(robert with { MotherId = "ch-robert" }));
    }

    [Fact]
    public void Other_rules_are_checked()
    {
        CharacterBook book = Family();
        Assert.Contains("does not exist", Assert.Throws<ArgumentException>(() => book.WithAdded(new Character("ch-x", "X") { FatherId = "ch-none" })).Message);
        Assert.Contains("same ID", Assert.Throws<ArgumentException>(() => book.WithAdded(new Character("ch-hugh", "Again"))).Message);
        Assert.Contains("father and mother", Assert.Throws<ArgumentException>(
            () => book.WithAdded(new Character("ch-x", "X") { FatherId = "ch-hugh", MotherId = "ch-hugh" })).Message);
        Assert.Contains("dies before", Assert.Throws<ArgumentException>(
            () => book.WithAdded(new Character("ch-x", "X") { Birth = new CharacterDate(10, ""), Death = new CharacterDate(5, "") })).Message);
        Assert.Contains("themselves", Assert.Throws<ArgumentException>(() => book.WithMarriage(new Marriage("mg-x", "ch-odo", "ch-odo"))).Message);
        Assert.Contains("divorce before", Assert.Throws<ArgumentException>(() => book.WithMarriage(
            new Marriage("mg-x", "ch-odo", "ch-adela") { Married = new CharacterDate(1090, ""), Divorced = new CharacterDate(1085, "") })).Message);
        Assert.Contains("twice", Assert.Throws<ArgumentException>(
            () => book.WithAdded(new Character("ch-x", "X") { AdoptiveParentIds = new[] { "ch-odo", "ch-odo" } })).Message);
        // Rough data works: no sex, no dates, a "mother" without a sex given.
        Assert.Equal(7, book.WithAdded(new Character("ch-x", "") { MotherId = "ch-matilda" }).Characters.Count);
    }

    [Fact]
    public void Removing_a_character_takes_every_link_to_them_away()
    {
        CharacterBook book = Family().WithRemoved("ch-robert");
        Assert.Null(book.Find("ch-robert"));
        Assert.Null(book.Find("ch-hugh")!.FatherId);
        Assert.Equal("ch-adela", book.Find("ch-hugh")!.MotherId);
        Assert.Empty(book.Find("ch-matilda")!.AdoptiveParentIds);
        Assert.Empty(book.MarriagesOf("ch-adela"));
        Assert.Single(book.Marriages);
    }

    [Fact]
    public void A_long_family_line_is_checked_without_running_out_of_stack()
    {
        List<Character> line = new List<Character> { new Character("ch-0", "First") };
        for (int i = 1; i < 20000; i++)
        {
            line.Add(new Character("ch-" + i, "Heir " + i) { FatherId = "ch-" + (i - 1) });
        }

        CharacterBook book = new CharacterBook(line, new List<Marriage>());
        Character first = book.Find("ch-0")!;
        Assert.Throws<ArgumentException>(() => book.WithChanged(first with { FatherId = "ch-19999" }));
    }

    [Fact]
    public void Who_is_alive_and_how_old()
    {
        Character robert = Family().Find("ch-robert")!;   // 1032 - 1080
        Assert.False(LifeSpan.IsAliveAt(robert, 1031));
        Assert.True(LifeSpan.IsAliveAt(robert, 1032));
        Assert.True(LifeSpan.IsAliveAt(robert, 1079.5));
        Assert.False(LifeSpan.IsAliveAt(robert, 1080));
        Assert.Equal(34, LifeSpan.AgeAt(robert, 1066));
        Assert.Null(LifeSpan.AgeAt(robert, 1000));
        Assert.Equal("alive, 34", LifeSpan.InWords(robert, 1066.5));
        Assert.Equal("not yet born", LifeSpan.InWords(robert, 1000));
        Assert.Equal("dead (aged 48)", LifeSpan.InWords(robert, 1100));

        // Rough data: no birth = alive before the death; nothing = always alive.
        Character noBirth = new Character("ch-x", "X") { Death = new CharacterDate(900, "") };
        Assert.True(LifeSpan.IsAliveAt(noBirth, -5000));
        Assert.False(LifeSpan.IsAliveAt(noBirth, 900));
        Assert.Equal("dead", LifeSpan.InWords(noBirth, 950));
        Character nothing = new Character("ch-y", "Y") { Birth = new CharacterDate(null, "long ago") };
        Assert.True(LifeSpan.IsAliveAt(nothing, 3000));
        Assert.Equal("alive", LifeSpan.InWords(nothing, 3000));
    }

    [Fact]
    public void Dates_show_their_text_or_number()
    {
        Assert.Equal("c. 1032", new CharacterDate(1032, " c. 1032 ").Shown);
        Assert.Equal("1032.5", new CharacterDate(1032.5, "").Shown);
        Assert.Equal("?", CharacterDate.Unknown.Shown);
        Assert.Equal("1032 – 1080", Family().Find("ch-robert")!.YearsText);
        Assert.Equal("", Family().Find("ch-matilda")!.YearsText);
        Assert.Throws<ArgumentException>(() => new CharacterDate(double.NaN, ""));
        Assert.True(CharacterDate.TryReadNumber(" -250,5 ", out double? read));
        Assert.Equal(-250.5, read);
        Assert.True(CharacterDate.TryReadNumber("", out read));
        Assert.Null(read);
        Assert.False(CharacterDate.TryReadNumber("year 5", out _));
    }

    private static List<string> Names(List<Character> characters)
    {
        return characters.ConvertAll(character => character.Name);
    }
}
