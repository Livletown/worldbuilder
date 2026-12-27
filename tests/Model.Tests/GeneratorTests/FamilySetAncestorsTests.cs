// FamilySetAncestorsTests.cs
//
// WHAT: several families that begin with people of the map, the ancestors
// the user chose (FamilySetAncestors.cs and AncestorCouples.cs in subset
// 1.10): an oligarchy whose lords share their ancestors. The descendants
// intermarry, mixing them works, ancestors of other times join later, two
// married ancestors are one family, dynasties are founded, "Keep" is one
// undo step, and members of the map's families marry in.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class FamilySetAncestorsTests
{
    private static readonly LineageSettings Fertile = LineageSettings.Medieval with
    {
        Generations = 5, ChildrenMin = 3, ChildrenMax = 4, MarryPercent = 100, ChildDeathPercent = 0, OutOfWedlockPercent = 0, AdoptionPercent = 0,
    };

    // What the window starts with when several ancestors are chosen.
    private static readonly LineageSettings LargeFamilies = LineageSettings.Medieval with { Generations = 5, ChildrenMin = 3, ChildrenMax = 6 };

    private static Character Person(string id, Sex sex, double birth)
    {
        return new Character(id, id) { Sex = sex, Birth = new CharacterDate(birth, "") };
    }

    // Four unmarried men born from 1000 on, without dynasty: "a", "b", "c", "d".
    private static CharacterBook FourMen()
    {
        return CharacterBook.Empty.WithMany(
            new[] { "a", "b", "c", "d" }.Select((id, place) => Person(id, Sex.Male, 1000 + place)).ToList(), new List<Marriage>());
    }

    private static FamilySetRequest Request(CharacterBook book, long seed, params string[] ancestors)
    {
        return new FamilySetRequest(book, Fertile, seed, NameListChoiceTests.Library())
        {
            AncestorIds = ancestors, Families = 0, BetweenFamiliesPercent = 100, MixAncestors = true,
        };
    }

    [Fact]
    public void The_last_generation_descends_from_every_ancestor_when_mixed()
    {
        CharacterBook book = FourMen();
        int mixed = 0;
        int random = 0;
        for (long seed = 1; seed <= 5; seed++)
        {
            FamilySet set = FamilySetGenerator.Generate(Request(book, seed, "a", "b", "c", "d"));
            Assert.Equal(new[] { "a", "b", "c", "d" }, set.Families.Select(family => family.FounderId));
            Assert.All(set.Families, family => Assert.False(family.IsNew));
            Assert.Empty(set.Lineages());
            Assert.NotEmpty(set.Between);

            // Three generations are the fewest in which someone can descend from four people: chance rarely does it.
            FamilySetRequest quick = Request(book, seed, "a", "b", "c", "d") with { Settings = Fertile with { Generations = 3 } };
            FamilySet fast = FamilySetGenerator.Generate(quick);
            FamilySet unmixed = FamilySetGenerator.Generate(quick with { MixAncestors = false });
            mixed += fast.Ancestry.FromAll * 100 / fast.Ancestry.People;
            random += unmixed.Ancestry.FromAll * 100 / unmixed.Ancestry.People;

            // The count is right: worked out here from the whole book.
            int fromAll = set.People.Count(person => Descends(set.Preview, person, "a", "b", "c", "d") && IsLast(set, person));
            Assert.Equal(set.Ancestry.FromAll, fromAll);
            Assert.True(fromAll * 100 / set.Ancestry.People > 60, "only " + fromAll + " of " + set.Ancestry.People);
        }

        Assert.True(mixed > random * 3 / 2, mixed + " with mixing, " + random + " without");
    }

    private static bool Descends(CharacterBook book, Character person, params string[] ancestors)
    {
        Dictionary<string, int> found = Kinship.AncestorsOf(book, person, 50);
        return ancestors.All(found.ContainsKey);
    }

    // Of the last generation: five steps below an ancestor, by the longest way.
    private static bool IsLast(FamilySet set, Character person)
    {
        return set.FamilyIndexes.ContainsKey(person.Id) && StepsBelow(set.Preview, person) == 5;
    }

    private static int StepsBelow(CharacterBook book, Character person)
    {
        int steps = 0;
        foreach (string parentId in person.AllParentIds())
        {
            steps = System.Math.Max(steps, 1 + StepsBelow(book, book.Find(parentId)!));
        }

        return steps;
    }

    [Fact]
    public void Spouses_are_never_close_kin_and_the_avoided_kinship_is_kept()
    {
        for (long seed = 1; seed <= 5; seed++)
        {
            FamilySet set = FamilySetGenerator.Generate(Request(FourMen(), seed, "a", "b", "c", "d") with { AvoidedKinship = 2 });
            foreach (Marriage marriage in set.Marriages)
            {
                Dictionary<string, int> one = Kinship.AncestorsOf(set.Preview, marriage.FirstId, 50);
                Dictionary<string, int> other = Kinship.AncestorsOf(set.Preview, marriage.SecondId, 50);
                Assert.False(Kinship.AreCloseKin(one, other));
                Assert.False(Kinship.AreRelated(one, other, 2));
            }
        }
    }

    [Fact]
    public void Two_ancestors_married_to_each_other_are_one_family_and_existing_spouses_are_kept()
    {
        CharacterBook book = FourMen()
            .WithAdded(Person("wife", Sex.Female, 1003))
            .WithMarriage(new Marriage("mg-1", "a", "wife") { Married = new CharacterDate(1021, "") });
        FamilySet set = FamilySetGenerator.Generate(Request(book, 2, "a", "wife", "b"));
        Assert.Equal(new[] { "a", "b" }, set.Families.Select(family => family.FounderId));
        Assert.Single(set.Preview.MarriagesOf("a"));
        Assert.All(set.Preview.ChildrenOf("a", false), child => Assert.Equal("wife", child.MotherId));
        Assert.True(set.Preview.ChildrenOf("a", false).Count > 0);
    }

    [Fact]
    public void Ancestors_of_the_same_dynasty_or_of_none_still_begin_families_that_marry()
    {
        CharacterBook none = FourMen();
        Assert.NotEmpty(FamilySetGenerator.Generate(Request(none, 1, "a", "b")).Between);
        CharacterBook same = none.WithLineage(new Lineage("ln-1", "Alding", new MapColour(1, 2, 3)));
        same = same.WithChanged(same.Find("a")! with { LineageId = "ln-1" });
        same = same.WithChanged(same.Find("b")! with { LineageId = "ln-1" });
        FamilySet set = FamilySetGenerator.Generate(Request(same, 1, "a", "b"));
        Assert.NotEmpty(set.Between);
        Assert.All(set.People.Where(person => set.FamilyIndexes.ContainsKey(person.Id)), person => Assert.Equal("ln-1", person.LineageId));
    }

    [Theory]
    [InlineData(1024, 1040, 1048)]
    [InlineData(1000, 1012, 1060)]
    [InlineData(1000, 1000, 1000)]
    public void Ancestors_born_years_apart_still_share_their_descendants(int first, int second, int third)
    {
        CharacterBook book = CharacterBook.Empty.WithMany(
            new[] { Person("a", Sex.Male, first), Person("b", Sex.Male, second), Person("c", Sex.Female, third) }, new List<Marriage>());
        int people = 0;
        int fromAll = 0;
        int between = 0;
        int marriages = 0;
        for (long seed = 1; seed <= 20; seed++)
        {
            FamilySet set = FamilySetGenerator.Generate(new FamilySetRequest(book, LargeFamilies, seed, NameListChoiceTests.Library())
            {
                AncestorIds = new[] { "a", "b", "c" }, Families = 0, BetweenFamiliesPercent = 100, MixAncestors = true,
            });
            people += set.Ancestry.People;
            fromAll += set.Ancestry.FromAll;
            between += set.Between.Count;
            marriages += set.Marriages.Count;
        }

        string found = fromAll + " of " + people + " from all, " + between + " of " + marriages + " between";
        TestContext.Current.TestOutputHelper!.WriteLine(found);
        Assert.True(fromAll * 2 > people, found);
        Assert.True(between * 5 > marriages, found);
    }

    [Fact]
    public void An_ancestor_born_much_later_joins_later_and_all_end_together()
    {
        CharacterBook book = FourMen().WithAdded(Person("late", Sex.Male, 1070));
        FamilySet set = FamilySetGenerator.Generate(Request(book, 4, "a", "b", "late"));
        int late = 2;
        Assert.Contains(set.Between, marriage =>
            set.FamilyIndexes[marriage.Marriage.FirstId] == late || set.FamilyIndexes[marriage.Marriage.SecondId] == late);
        double LastBirthFrom(string id) => set.People.Where(person => Descends(set.Preview, person, id)).Max(person => person.Birth.Number!.Value);
        Assert.InRange(LastBirthFrom("late") - LastBirthFrom("a"), -45, 45);
        Assert.InRange(LastBirthFrom("late"), 1170, 1330);  // five generations after 1070
    }

    [Fact]
    public void Each_family_keeps_the_culture_of_its_ancestor()
    {
        CharacterBook book = FourMen().WithCharacterAttribute(NameListChoiceTests.Culture());
        book = book.WithCharacterValue("a", "at-culture", null, AttributeValue.FromChoice("cu-runian"))
            .WithCharacterValue("b", "at-culture", null, AttributeValue.FromChoice("cu-saxon"));
        FamilySet set = FamilySetGenerator.Generate(Request(book, 1, "a", "b"));
        foreach (Character person in set.People.Where(person => set.FamilyIndexes.ContainsKey(person.Id)))
        {
            string culture = set.FamilyIndexes[person.Id] == 0 ? "cu-runian" : "cu-saxon";
            Assert.Equal(culture, person.ValueAt("at-culture", 2000)!.ChoiceId);
        }
    }

    [Fact]
    public void Ancestors_without_a_dynasty_found_one_and_keep_is_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddFamilyCommand(FourMen().Characters, new List<Marriage>())).WasDone);
        FamilySetRequest request = Request(editor.Characters, 6, "a", "b");
        (CharacterBook book, List<FoundedDynasty> founded, _) = AncestorCouples.FoundDynasties(request);
        Assert.Equal(new[] { "a", "b" }, founded.Select(dynasty => dynasty.FounderId));
        Assert.Equal(2, founded.Select(dynasty => dynasty.Lineage.Name).Distinct().Count());
        FamilySet set = FamilySetGenerator.Generate((request with { Families = 1, Start = 1020 }).On(book));
        CommandResult result = editor.Execute(new AddFamilyCommand(set.People, set.Marriages, "Generate families", set.Lineages(), founded));
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(3, editor.Characters.Lineages.Count);
        Assert.Equal(founded[0].Lineage.Id, editor.Characters.Find("a")!.LineageId);
        Assert.True(editor.Characters.MembersOf(founded[0].Lineage.Id).Count > 3);
        editor.Undo();
        Assert.Empty(editor.Characters.Lineages);
        Assert.Null(editor.Characters.Find("a")!.LineageId);
        Assert.Equal(4, editor.Characters.Characters.Count);
    }

    [Fact]
    public void Members_of_the_families_ticked_marry_in_once()
    {
        CharacterBook book = FourMen().WithLineage(new Lineage("ln-m", "Map", new MapColour(1, 2, 3)));
        for (int year = 1000; year < 1150; year++)
        {
            book = book.WithAdded(Person("m" + year, year % 2 == 0 ? Sex.Male : Sex.Female, year) with { LineageId = "ln-m" });
        }

        FamilySet set = FamilySetGenerator.Generate(Request(book, 3, "a", "b") with { MapFamilyIds = new[] { "ln-m" }, MapFamiliesPercent = 100, BetweenFamiliesPercent = 50 });
        Assert.NotEmpty(set.Joined);
        Assert.Equal(set.Joined.Count, set.Joined.Select(person => person.Id).Distinct().Count());
        Assert.All(set.Joined, person => Assert.Single(set.Preview.MarriagesOf(person.Id)));
        Assert.All(set.Joined, person => Assert.DoesNotContain(set.People, made => made.Id == person.Id));
    }

    [Fact]
    public void Ancestors_with_little_known_about_them_still_have_children()
    {
        // "a" has a wife without a birth year, "x" has no sex, "d1" is divorced.
        CharacterBook book = FourMen()
            .WithAdded(new Character("wife", "wife") { Sex = Sex.Female })
            .WithAdded(new Character("x", "x") { Birth = new CharacterDate(1000, "") })
            .WithAdded(Person("d1", Sex.Male, 1000))
            .WithAdded(Person("d2", Sex.Female, 1000))
            .WithMarriage(new Marriage("mg-1", "a", "wife") { Married = new CharacterDate(1020, "") })
            .WithMarriage(new Marriage("mg-2", "d1", "d2") { Married = new CharacterDate(1018, ""), Divorced = new CharacterDate(1035, "") });
        int childrenOfWife = 0;
        for (long seed = 1; seed <= 10; seed++)
        {
            FamilySet set = FamilySetGenerator.Generate(Request(book, seed, "a", "x", "d1"));
            childrenOfWife += set.Preview.ChildrenOf("wife", false).Count;
            Assert.All(set.Preview.ChildrenOf("x", false), child => Assert.Equal("x", child.FatherId));
            Marriage second = Assert.Single(set.Marriages, marriage => marriage.FirstId == "d1" || marriage.SecondId == "d1");
            Assert.True(second.Married.Number > 1035);
        }

        Assert.True(childrenOfWife > 10);
    }

    [Fact]
    public void An_ancestor_who_died_a_child_begins_no_family()
    {
        CharacterBook book = FourMen().WithAdded(Person("child", Sex.Male, 1000) with { Death = new CharacterDate(1009, "") });
        FamilySet set = FamilySetGenerator.Generate(Request(book, 1, "child", "a"));
        Assert.Equal(new[] { "a" }, set.Families.Select(family => family.FounderId));
        Assert.Contains("child died before the youngest marriage age", set.Note);
        Assert.Empty(FamilySetGenerator.Generate(Request(book, 1, "child")).People);
        Assert.Equal("a", Assert.Single(AncestorCouples.FoundDynasties(Request(book, 1, "child", "a")).Founded).FounderId);
    }
}
