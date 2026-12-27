// FamilySetGeneratorTests.cs
//
// WHAT: the generator of several families (subset 1.10): the same seed
// makes the same families; each has its own lineage, name and founder;
// marriages between families happen as often as asked; no spouses are
// closer relatives than allowed; ages are respected; the mother's rule;
// values and names; the limit; "Keep" is one undo step.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class FamilySetGeneratorTests
{
    private static NameLibrary Library()
    {
        return NameLibrary.Empty.WithList(NameList.Empty("Common names")
            .With(NameKind.MaleFirstName, new[] { "Aldric", "Edwin", "Osric" })
            .With(NameKind.FemaleFirstName, new[] { "Matilda", "Wenna" })
            .With(NameKind.LineageName, new[] { "Alding", "Beorning", "Capet", "Dunmore" }));
    }

    // Few families and many generations: cousins are everywhere.
    private static FamilySetRequest Tangled(long seed)
    {
        LineageSettings settings = LineageSettings.Medieval with { Generations = 6, ChildrenMin = 2, ChildrenMax = 4, MarryPercent = 100, ChildDeathPercent = 0 };
        return new FamilySetRequest(CharacterBook.Empty, settings, seed, Library()) { Families = 3, Start = 1000, BetweenFamiliesPercent = 100 };
    }

    private static List<string> Shape(FamilySet set)
    {
        return set.People.Select(person => person.Name + " " + person.Sex + " " + person.Birth.Number + "-" + person.Death.Number + " "
            + set.Preview.FindLineage(person.LineageId)?.Name + " " + set.Preview.MarriagesOf(person.Id).Count).ToList();
    }

    // The kinship of two spouses, worked out here from the whole book.
    private static int? KinshipOf(FamilySet set, Marriage marriage)
    {
        return Kinship.SharedAncestor(Kinship.AncestorsOf(set.Preview, marriage.FirstId, 50), Kinship.AncestorsOf(set.Preview, marriage.SecondId, 50));
    }

    [Fact]
    public void The_same_seed_makes_the_same_families_and_another_seed_others()
    {
        List<string> first = Shape(FamilySetGenerator.Generate(Tangled(42)));
        Assert.Equal(first, Shape(FamilySetGenerator.Generate(Tangled(42))));
        Assert.NotEqual(first, Shape(FamilySetGenerator.Generate(Tangled(43))));
    }

    [Fact]
    public void Families_noted_by_their_seed_stay_the_same_in_later_versions()
    {
        // "Fingerprints" (a sum over every word of the families) taken from version 0.69.0.
        List<uint> prints = new List<uint>();
        foreach (long seed in new long[] { 42, 7, 3 })
        {
            uint hash = 2166136261;
            foreach (char letter in string.Join("|", Shape(FamilySetGenerator.Generate(Tangled(seed) with { BetweenFamiliesPercent = 60, AvoidedKinship = (int)(seed % 4) }))))
            {
                hash ^= letter;
                hash = unchecked(hash * 16777619);
            }

            prints.Add(hash);
        }

        Assert.Equal(new[] { 1941947492u, 2049216148u, 1806502548u }, prints);
    }

    [Fact]
    public void Each_family_has_its_own_lineage_with_a_founder()
    {
        FamilySet set = FamilySetGenerator.Generate(Tangled(1) with { Families = 4, Label = "Clan" });
        Assert.Equal(4, set.Families.Count);
        Assert.Equal(4, set.Lineages().Select(lineage => lineage.Name).Distinct().Count());
        foreach (FamilyOfSet family in set.Families)
        {
            Character founder = set.Preview.Find(family.FounderId)!;
            Assert.Equal(family.Lineage!.Id, founder.LineageId);
            Assert.Equal(Sex.Male, founder.Sex);
            Assert.Equal("Clan", family.Lineage!.Label);
            Assert.NotEmpty(set.Preview.ChildrenOf(founder.Id, false));
        }
    }

    [Fact]
    public void No_marriage_joins_two_families_when_the_share_is_zero()
    {
        for (long seed = 0; seed < 10; seed++)
        {
            FamilySet set = FamilySetGenerator.Generate(Tangled(seed) with { BetweenFamiliesPercent = 0 });
            Assert.Empty(set.Between);
            Assert.All(set.Marriages, marriage => Assert.Null(KinshipOf(set, marriage)));
        }
    }

    [Fact]
    public void Relatives_marry_when_allowed_but_never_brother_and_sister()
    {
        int betweenRelatives = 0;
        for (long seed = 0; seed < 8; seed++)
        {
            FamilySet set = FamilySetGenerator.Generate(Tangled(seed));
            Assert.NotEmpty(set.Between);
            betweenRelatives += set.CountBetweenRelatives();
            foreach (MarriageBetweenFamilies marriage in set.Between)
            {
                Assert.Equal(KinshipOf(set, marriage.Marriage), marriage.SharedAncestor);
                Assert.True(marriage.SharedAncestor is null or > 1);
                Assert.NotEqual(set.Preview.Find(marriage.Marriage.FirstId)!.LineageId, set.Preview.Find(marriage.Marriage.SecondId)!.LineageId);
            }
        }

        Assert.True(betweenRelatives > 8, "only " + betweenRelatives + " marriages between relatives");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(20)]
    public void Avoiding_consanguinity_keeps_relatives_apart(int generations)
    {
        int marriages = 0;
        for (long seed = 0; seed < 8; seed++)
        {
            FamilySet set = FamilySetGenerator.Generate(Tangled(seed) with { AvoidedKinship = generations });
            marriages += set.Between.Count;
            foreach (Marriage marriage in set.Marriages)
            {
                int? shared = KinshipOf(set, marriage);
                Assert.True(set.ClosestKinship() == null || set.ClosestKinship() > generations);
                Assert.True(shared == null || shared > generations, "spouses share an ancestor " + shared + " generations back");
            }
        }

        Assert.True(marriages > 0, "the families still marry each other");
    }

    [Fact]
    public void Everyone_marries_once_at_a_marriage_age_and_alive()
    {
        for (long seed = 0; seed < 8; seed++)
        {
            FamilySetRequest request = Tangled(seed) with { BetweenFamiliesPercent = 70 };
            FamilySet set = FamilySetGenerator.Generate(request);
            Assert.All(set.People, person => Assert.True(set.Preview.MarriagesOf(person.Id).Count <= 1));
            foreach (Marriage marriage in set.Marriages)
            {
                foreach (string id in new[] { marriage.FirstId, marriage.SecondId })
                {
                    Character spouse = set.Preview.Find(id)!;
                    double married = marriage.Married.Number!.Value;
                    Assert.InRange(married - spouse.Birth.Number!.Value, request.Settings.MarriageAgeMin, request.Settings.MarriageAgeMax);
                    Assert.True(married < spouse.Death.Number!.Value);
                }

                Assert.Equal(Sex.Male, set.Preview.Find(marriage.FirstId)!.Sex);
                Assert.Equal(Sex.Female, set.Preview.Find(marriage.SecondId)!.Sex);
            }
        }
    }

    [Theory]
    [InlineData(LineageRule.Father)]
    [InlineData(LineageRule.Mother)]
    public void Children_of_two_families_join_the_family_of_the_rule(LineageRule rule)
    {
        FamilySet set = FamilySetGenerator.Generate(Tangled(5) with { Rule = rule });
        Assert.All(set.Families, family => Assert.Equal(rule == LineageRule.Mother ? Sex.Female : Sex.Male, set.Preview.Find(family.FounderId)!.Sex));
        int children = 0;
        foreach (MarriageBetweenFamilies marriage in set.Between)
        {
            string giverId = rule == LineageRule.Mother ? marriage.Marriage.SecondId : marriage.Marriage.FirstId;
            foreach (Character child in set.Preview.ChildrenOf(giverId, false).Concat(set.Preview.ChildrenOf(giverId, true)))
            {
                Assert.Equal(set.Preview.Find(giverId)!.LineageId, child.LineageId);
                children++;
            }
        }

        Assert.True(children > 0);
    }

    [Fact]
    public void Every_child_belongs_to_a_family()
    {
        for (long seed = 0; seed < 10; seed++)
        {
            FamilySetRequest request = Tangled(seed) with { BetweenFamiliesPercent = 50 };
            request = new FamilySetRequest(request.Book, request.Settings with { OutOfWedlockPercent = 40, AdoptionPercent = 20 }, seed, request.Names);
            FamilySet set = FamilySetGenerator.Generate(request);
            Assert.All(set.People.Where(person => person.AllParentIds().Count > 0), child => Assert.NotNull(child.LineageId));
        }
    }

    [Fact]
    public void Families_take_the_values_picked_and_their_names_come_from_that_culture()
    {
        CharacterBook book = CharacterBook.Empty.WithCharacterAttribute(NameListChoiceTests.Culture());
        FamilySetRequest request = new FamilySetRequest(book, LineageSettings.Medieval, 3, NameListChoiceTests.Library())
        {
            Values = new[] { new FamilySetValue("at-culture", "cu-runian") },
        };
        FamilySet set = FamilySetGenerator.Generate(request);
        Assert.All(set.People, person => Assert.Equal("cu-runian", person.ValueAt("at-culture", 2000)!.ChoiceId));
        Assert.All(set.People, person => Assert.Contains(person.Name, new[] { "Aldric", "Edwin", "Osric", "Matilda", "Wenna" }));

        // Drawn for each family: a family shares one culture, twenty families do not.
        FamilySet drawn = FamilySetGenerator.Generate(request with { Families = 20, Values = new[] { new FamilySetValue("at-culture", null) } });
        foreach (FamilyOfSet family in drawn.Families)
        {
            Assert.Single(drawn.Preview.MembersOf(family.Lineage!.Id).Select(person => person.ValueAt("at-culture", 2000)!.ChoiceId).Distinct());
        }

        Assert.True(drawn.People.Select(person => person.ValueAt("at-culture", 2000)!.ChoiceId).Distinct().Count() > 1);
    }

    [Fact]
    public void Families_without_a_listed_name_are_named_after_their_founder()
    {
        CharacterBook book = CharacterBook.Empty.WithLineage(new Lineage("ln-old", "Alding", new MapColour(1, 2, 3)));
        FamilySet set = FamilySetGenerator.Generate(new FamilySetRequest(book, LineageSettings.Medieval, 1, Library()) { Families = 8 });
        List<string> names = set.Lineages().Select(lineage => lineage.Name).ToList();
        Assert.Equal(8, names.Distinct().Count());
        Assert.DoesNotContain("Alding", names);  // the map has one already
        Assert.Equal(3, names.Count(name => !name.StartsWith("of ")));
        Assert.Contains("named after their founder", set.Note);
    }

    [Fact]
    public void Without_name_lists_or_a_word_the_families_still_get_different_names()
    {
        FamilySetRequest request = new FamilySetRequest(CharacterBook.Empty, LineageSettings.Medieval, 1, NameLibrary.Empty) { Label = "" };
        FamilySet set = FamilySetGenerator.Generate(request);
        Assert.Equal(new[] { "the founder", "the founder (2)", "the founder (3)", "the founder (4)" }, set.Lineages().Select(lineage => lineage.FullName));
        Assert.Contains("The families have no name of their own: " + NameListChoice.NoListYet, set.Note);
    }

    [Fact]
    public void A_huge_set_stops_at_the_limit_and_says_so()
    {
        FamilySetRequest request = Tangled(3) with { Families = 50 };
        request = new FamilySetRequest(request.Book, request.Settings with { Generations = 20, ChildrenMin = 5, ChildrenMax = 5 }, 3, request.Names)
        {
            Families = 50, BetweenFamiliesPercent = 100, AvoidedKinship = 3,
        };
        FamilySet set = FamilySetGenerator.Generate(request);
        Assert.InRange(set.People.Count, FamilySetGenerator.MostPeople / 2, FamilySetGenerator.MostPeople);
        Assert.Contains("Stopped at 5,000 people", set.Note);
    }

    [Fact]
    public void Keep_adds_the_lineages_and_people_as_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        FamilySet set = FamilySetGenerator.Generate(new FamilySetRequest(editor.Characters, LineageSettings.Medieval, 9, Library()));
        Assert.True(editor.Execute(new AddFamilyCommand(set.People, set.Marriages, "Generate families", set.Lineages())).WasDone);
        Assert.Equal(set.People.Count, editor.Characters.Characters.Count);
        Assert.Equal(4, editor.Characters.Lineages.Count);
        Assert.False(editor.Execute(new AddFamilyCommand(new List<Character>(), new List<Marriage>(), "Again", set.Lineages())).WasDone);
        editor.Undo();
        Assert.True(editor.Characters.IsEmpty);
    }
}
