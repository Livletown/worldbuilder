// NamePickerTests.cs
//
// WHAT: picking names (subset 1.10, spec 5.1): first names follow the sex
// (both parts for an unknown sex); at a share of 100 % a son is always
// named after his father or a grandfather, at 0 % never; Generate avoids
// the name already in the box; an empty part of a list is said in words;
// the same seed picks the same names.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class NamePickerTests
{
    private static CharacterBook Family()
    {
        return CharacterBook.Empty
            .WithAdded(new Character("ch-grandpa", "Godwin") { Sex = Sex.Male })
            .WithAdded(new Character("ch-grandma", "Gytha") { Sex = Sex.Female })
            .WithAdded(new Character("ch-father", "Harold") { Sex = Sex.Male, FatherId = "ch-grandpa", MotherId = "ch-grandma" })
            .WithAdded(new Character("ch-mother", "Edith") { Sex = Sex.Female })
            .WithAdded(new Character("ch-son", "") { Sex = Sex.Male, FatherId = "ch-father", MotherId = "ch-mother" })
            .WithAdded(new Character("ch-child", "") { FatherId = "ch-father", MotherId = "ch-mother" });
    }

    [Fact]
    public void First_names_follow_the_sex()
    {
        NameLibrary library = NameListChoiceTests.Library().WithAncestorShare(0);
        CharacterBook book = Family();
        SeededRandom random = new SeededRandom(1);
        HashSet<string> forSon = new HashSet<string>();
        HashSet<string> forChild = new HashSet<string>();
        for (int i = 0; i < 200; i++)
        {
            forSon.Add(NamePicker.FirstName(library, book, book.Find("ch-son")!, 0, random).Name!);
            forChild.Add(NamePicker.FirstName(library, book, book.Find("ch-child")!, 0, random).Name!);
        }

        Assert.Equal(new HashSet<string> { "John" }, forSon);  // the default list's male names
        Assert.Equal(new HashSet<string> { "John", "Jane" }, forChild);  // unknown sex: male and female names
    }

    [Fact]
    public void At_100_percent_a_son_is_named_after_his_father_or_grandfather_and_at_0_never()
    {
        CharacterBook book = Family();
        Character son = book.Find("ch-son")!;
        SeededRandom random = new SeededRandom(2);
        HashSet<string> names = new HashSet<string>();
        for (int i = 0; i < 100; i++)
        {
            GeneratedName made = NamePicker.FirstName(NameListChoiceTests.Library().WithAncestorShare(100), book, son, 0, random);
            names.Add(made.Name!);
            Assert.StartsWith("after his ", made.Reason);
            Assert.DoesNotContain("after", NamePicker.FirstName(NameListChoiceTests.Library().WithAncestorShare(0), book, son, 0, random).Reason);
        }

        Assert.Equal(new HashSet<string> { "Harold", "Godwin" }, names);  // the women of the family are not offered to a son
        Assert.Equal(new[] { "his father", "his grandfather" }, NamePicker.Namesakes(book, son).ConvertAll(n => n.Relation));
        Assert.Equal(4, NamePicker.Namesakes(book, book.Find("ch-child")!).Count);  // unknown sex: everyone
        Assert.Single(NamePicker.Namesakes(book, son, avoid: "Harold"));
    }

    [Fact]
    public void Generate_again_gives_another_name_when_the_list_has_one()
    {
        NameList list = NameList.Empty("Two").With(NameKind.StateName, new[] { "Runios", "Estval" });
        SeededRandom random = new SeededRandom(3);
        for (int i = 0; i < 50; i++)
        {
            Assert.Equal("Estval", NamePicker.Pick(list, NameKind.StateName, random, "Runios"));
        }

        NameList one = NameList.Empty("One").With(NameKind.StateName, new[] { "Runios" });
        Assert.Equal("Runios", NamePicker.Pick(one, NameKind.StateName, random, "Runios"));  // no other name to give
        Assert.Null(NamePicker.Pick(one, NameKind.ProvinceName, random));
    }

    [Fact]
    public void An_empty_part_or_no_list_is_said_in_words()
    {
        NameListPick pick = NameListChoice.ForState(NameLibrary.Empty.WithList(NameList.Empty("Bare")));
        GeneratedName made = NamePicker.Name(pick, NameKind.StateName, new SeededRandom(4));
        Assert.Null(made.Name);
        Assert.Equal("The list 'Bare' has no state names yet (from the default list).", made.Reason);
        Assert.Equal(NameListChoice.NoListYet, NamePicker.Name(NameListChoice.ForState(NameLibrary.Empty), NameKind.StateName, new SeededRandom(4)).Reason);
        made = NamePicker.Name(NameListChoice.ForState(NameListChoiceTests.Library()), NameKind.StateName, new SeededRandom(4));
        Assert.Equal("Kingdom", made.Name);
        Assert.Equal("'Common names', from the default list", made.Reason);
    }

    [Fact]
    public void The_same_seed_picks_the_same_names()
    {
        CharacterBook book = Family();
        List<string> first = Picks(book, 77);
        Assert.Equal(first, Picks(book, 77));
    }

    private static List<string> Picks(CharacterBook book, long seed)
    {
        SeededRandom random = new SeededRandom(seed);
        List<string> names = new List<string>();
        for (int i = 0; i < 20; i++)
        {
            names.Add(NamePicker.FirstName(NameListChoiceTests.Library(), book, book.Find("ch-child")!, 0, random).Name!);
        }

        return names;
    }
}
