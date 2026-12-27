// NamePickerTests.cs
//
// WHAT: picking names (subset 1.10, spec 5.1): first names follow the sex
// (both parts for an unknown sex); a son is named after his father or a
// grandfather as often as each share says; a list picked by hand replaces
// the automatic choice; Generate avoids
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
        NameLibrary library = NameListChoiceTests.Library().WithNameShares(0, 0);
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
    public void A_son_is_named_after_his_father_or_grandfather_as_often_as_each_share_says()
    {
        CharacterBook book = Family();
        Character son = book.Find("ch-son")!;
        SeededRandom random = new SeededRandom(2);
        NameLibrary lists = NameListChoiceTests.Library();
        for (int i = 0; i < 100; i++)
        {
            // The women of the family are not offered to a son.
            Assert.Equal("after his father Harold", NamePicker.FirstName(lists.WithNameShares(100, 0), book, son, 0, random).Reason);
            Assert.Equal("after his grandfather Godwin", NamePicker.FirstName(lists.WithNameShares(0, 100), book, son, 0, random).Reason);
            Assert.Equal("John", NamePicker.FirstName(lists.WithNameShares(0, 0), book, son, 0, random).Name);

            // The name drawn is the father's, but it is in the box already: the list, not a grandfather.
            Assert.Equal("John", NamePicker.FirstName(lists.WithNameShares(100, 0), book, son, 0, random, avoid: "Harold").Name);
        }

        Dictionary<string, int> counts = new Dictionary<string, int> { ["Harold"] = 0, ["Godwin"] = 0, ["John"] = 0 };
        for (int i = 0; i < 10_000; i++)
        {
            counts[NamePicker.FirstName(lists.WithNameShares(20, 50), book, son, 0, random).Name!]++;
        }

        Assert.InRange(counts["Harold"], 1_800, 2_200);
        Assert.InRange(counts["Godwin"], 4_700, 5_300);
        Assert.InRange(counts["John"], 2_700, 3_300);
        Assert.Equal(new[] { "his father", "his grandfather" }, NamePicker.Namesakes(book, son).ConvertAll(n => n.Relation));
        Assert.Equal(4, NamePicker.Namesakes(book, book.Find("ch-child")!).Count);  // unknown sex: everyone
        Assert.Single(NamePicker.Namesakes(book, son, avoid: "Harold"));

        // A number typed in the father's name is his own: his son is not a second Harold IV.
        CharacterBook numbered = book.WithChanged(book.Find(son.FatherId)! with { Name = "Harold IV" });
        Assert.Equal("Harold", NamePicker.Namesakes(numbered, son)[0].Name);
    }

    [Fact]
    public void A_list_picked_by_hand_replaces_the_automatic_choice_but_not_the_shares()
    {
        CharacterBook book = Family();
        Character mother = book.Find("ch-mother")!;
        NameLibrary lists = NameListChoiceTests.Library();
        NameList runian = lists.Find("Runian names")!;
        GeneratedName made = NamePicker.FirstName(lists, book, mother, 0, new SeededRandom(5), pickedList: runian);
        Assert.Contains(made.Name, new[] { "Matilda", "Wenna" });
        Assert.Equal("'Runian names', picked by you", made.Reason);
        made = NamePicker.FirstName(lists, book, mother, 0, new SeededRandom(5), pickedList: lists.Find("River names"));
        Assert.Null(made.Name);
        Assert.Equal("The list 'River names' has no female first names yet (picked by you).", made.Reason);
        made = NamePicker.FirstName(lists.WithNameShares(100, 0), book, book.Find("ch-son")!, 0, new SeededRandom(5), pickedList: runian);
        Assert.Equal("Harold", made.Name);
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
