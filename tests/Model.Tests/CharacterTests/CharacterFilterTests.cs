// CharacterFilterTests.cs
//
// WHAT: the filter of the Characters window (CharacterFilter), the people
// of a family (FamilyMembers), and the removal of several characters at
// once (RemoveCharactersCommand, RemovalEffects), on one small family:
//   Odo + Berta -> Hugh (Capet), Anna (Capet)
//   Hugh + Clara -> Louis;  Anna + Prince Emil (son of King Karl) -> Eva
// Clara has no relatives elsewhere; Emil has a father, so he and Karl
// belong to another family.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class CharacterFilterTests
{
    private static readonly AttributeDefinition Religion = AttributeDefinition.MakeCategory("at-religion", "Religion", new[]
    {
        new CategoryChoice("cc-pagan", "Pagan", new MapColour(1, 2, 3)),
        new CategoryChoice("cc-catholic", "Catholic", new MapColour(4, 5, 6)),
    });

    [Fact]
    public void A_family_is_its_descendants_and_the_spouses_without_other_relatives()
    {
        CharacterBook book = Family();
        Assert.Equal(new[] { "anna", "berta", "clara", "eva", "hugh", "louis", "odo" }, Sorted(FamilyMembers.DescendantsAndSpouses(book, "odo")));
        Assert.Equal(new[] { "clara", "hugh", "louis" }, Sorted(FamilyMembers.DescendantsAndSpouses(book, "hugh")));
        Assert.Empty(FamilyMembers.DescendantsAndSpouses(book, "nobody"));

        // Clara had a child with someone else: she belongs elsewhere too. An adopted child of Louis is family.
        CharacterBook more = book.WithAdded(new Character("tom", "Tom") { MotherId = "clara" })
            .WithAdded(new Character("ada", "Ada") { AdoptiveParentIds = new List<string> { "louis" } });
        Assert.Equal(new[] { "ada", "hugh", "louis" }, Sorted(FamilyMembers.DescendantsAndSpouses(more, "hugh")));

        // Clara married again, outside the family: she is not only Hugh's wife.
        CharacterBook widow = book.WithMany(new[] { new Character("ivo", "Ivo") }, new[] { new Marriage("mg-9", "ivo", "clara") });
        Assert.DoesNotContain("clara", FamilyMembers.DescendantsAndSpouses(widow, "hugh"));
    }

    [Fact]
    public void The_filter_keeps_a_lineage_with_or_without_spouses_or_the_people_without_one()
    {
        CharacterBook book = Family();
        Assert.True(new CharacterFilter { WithSpouses = true }.KeepsEveryone);
        Assert.Equal(9, new CharacterFilter().Matching(book).Count);
        Assert.Equal(new[] { "anna", "hugh", "louis", "odo" }, Sorted(new CharacterFilter { LineageIds = new[] { "ln-capet" } }.Matching(book)));
        // Berta and Clara have children in the lineage only. Emil has a father of his own: he is left out.
        Assert.Equal(new[] { "anna", "berta", "clara", "hugh", "louis", "odo" }, Sorted(new CharacterFilter { LineageIds = new[] { "ln-capet" }, WithSpouses = true }.Matching(book)));
        Assert.Equal(new[] { "berta", "clara", "emil", "eva", "karl" }, Sorted(new CharacterFilter { NoLineage = true }.Matching(book)));

        // "No lineage" never brings in a spouse who has one.
        CharacterBook couple = CharacterBook.Empty.WithLineage(Capet).WithMany(
            new[] { new Character("odo", "Odo") { LineageId = "ln-capet" }, new Character("berta", "Berta") },
            new[] { new Marriage("mg-1", "odo", "berta") });
        Assert.Equal(new[] { "berta" }, Sorted(new CharacterFilter { NoLineage = true, WithSpouses = true }.Matching(couple)));
    }

    [Fact]
    public void The_date_keeps_the_people_alive_then_and_unknown_dates_count_as_alive()
    {
        CharacterBook book = CharacterBook.Empty.WithLineage(Capet).WithMany(
            new[]
            {
                new Character("odo", "Odo") { Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1050, ""), LineageId = "ln-capet" },
                new Character("hugh", "Hugh") { Birth = new CharacterDate(1030, ""), LineageId = "ln-capet" },
                new Character("old", "Old") { Death = new CharacterDate(1010, "") },
                new Character("vague", "Vague"),
            },
            new List<Marriage>());
        Assert.False(new CharacterFilter { AliveAt = 1000 }.KeepsEveryone);
        Assert.Equal(new[] { "old", "vague" }, Sorted(new CharacterFilter { AliveAt = 999 }.Matching(book)));
        Assert.Equal(new[] { "odo", "old", "vague" }, Sorted(new CharacterFilter { AliveAt = 1000 }.Matching(book)));
        Assert.Equal(new[] { "hugh", "odo", "vague" }, Sorted(new CharacterFilter { AliveAt = 1049 }.Matching(book)));
        Assert.Equal(new[] { "hugh", "vague" }, Sorted(new CharacterFilter { AliveAt = 1050 }.Matching(book)));  // the year of the death is excluded
        Assert.Equal(new[] { "hugh" }, Sorted(new CharacterFilter { AliveAt = 1050, LineageIds = new[] { "ln-capet" } }.Matching(book)));
    }

    [Fact]
    public void Several_lineages_and_the_people_without_one_are_kept_together()
    {
        Lineage valois = new Lineage("ln-valois", "Valois", new MapColour(1, 1, 200));
        CharacterBook book = CharacterBook.Empty.WithLineage(Capet).WithLineage(valois).WithMany(
            new[]
            {
                new Character("odo", "Odo") { LineageId = "ln-capet" },
                new Character("ada", "Ada") { LineageId = "ln-valois" },
                new Character("zoe", "Zoe"),
                new Character("tom", "Tom"),
                new Character("tess", "Tess") { LineageId = "ln-capet" },
            },
            new[] { new Marriage("mg-1", "ada", "zoe"), new Marriage("mg-2", "tom", "tess") });
        string[] both = { "ln-capet", "ln-valois" };
        Assert.Equal(new[] { "ada", "odo", "tess" }, Sorted(new CharacterFilter { LineageIds = both }.Matching(book)));
        Assert.Equal(new[] { "ada", "odo", "tess", "tom", "zoe" }, Sorted(new CharacterFilter { LineageIds = both, WithSpouses = true }.Matching(book)));
        Assert.Equal(new[] { "ada", "tom", "zoe" }, Sorted(new CharacterFilter { LineageIds = new[] { "ln-valois" }, NoLineage = true }.Matching(book)));

        // Tom has no lineage: his wife Tess (Capet) is not brought in by "with spouses", which is about the lineages chosen.
        Assert.Equal(new[] { "ada", "tom", "zoe" }, Sorted(new CharacterFilter { LineageIds = new[] { "ln-valois" }, NoLineage = true, WithSpouses = true }.Matching(book)));
    }

    [Fact]
    public void Ages_are_whole_years_of_the_living_whose_birth_is_known()
    {
        CharacterBook book = CharacterBook.Empty.WithMany(
            new[]
            {
                new Character("odo", "Odo") { Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1050, "") },
                new Character("hugh", "Hugh") { Birth = new CharacterDate(1014.5, "") },
                new Character("eva", "Eva") { Birth = new CharacterDate(1060, "") },
                new Character("vague", "Vague"),
            },
            new List<Marriage>());
        Assert.False(new CharacterFilter { YoungestAge = 10, AgesAt = 1049 }.KeepsEveryone);
        Assert.Equal(new[] { "hugh", "odo" }, Sorted(new CharacterFilter { YoungestAge = 0, AgesAt = 1049 }.Matching(book)));
        Assert.Equal(new[] { "hugh" }, Sorted(new CharacterFilter { YoungestAge = 34, OldestAge = 34, AgesAt = 1049 }.Matching(book)));  // 34.5 is 34
        Assert.Equal(new[] { "odo" }, Sorted(new CharacterFilter { YoungestAge = 49, AgesAt = 1049 }.Matching(book)));
        Assert.Equal(new[] { "hugh" }, Sorted(new CharacterFilter { YoungestAge = 20, AgesAt = 1050 }.Matching(book)));  // Odo is dead
        Assert.Equal(new[] { "eva" }, Sorted(new CharacterFilter { OldestAge = 0, AgesAt = 1060 }.Matching(book)));

        // Without a date, ages cannot be told: no limit.
        Assert.True(new CharacterFilter { YoungestAge = 20 }.KeepsEveryone);
        Assert.Equal(4, new CharacterFilter { YoungestAge = 20 }.Matching(book).Count);
    }

    [Fact]
    public void Attribute_conditions_look_at_any_value_or_at_the_one_in_force()
    {
        CharacterBook book = Family()
            .WithCharacterAttribute(Religion)
            .WithCharacterAttribute(AttributeDefinition.MakeNumber("at-wealth", "Wealth", new NumberScale(0, 100, new MapColour(0, 0, 0), new MapColour(9, 9, 9))))
            .WithCharacterAttribute(AttributeDefinition.MakeText("at-nick", "Nickname"))
            .WithCharacterValue("hugh", "at-religion", null, AttributeValue.FromChoice("cc-pagan"))
            .WithCharacterValue("hugh", "at-religion", 1080, AttributeValue.FromChoice("cc-catholic"))
            .WithCharacterValue("karl", "at-religion", null, AttributeValue.FromChoice("cc-catholic"))
            .WithCharacterValue("karl", "at-wealth", null, AttributeValue.FromNumber(10))
            .WithCharacterValue("eva", "at-wealth", null, AttributeValue.FromNumber(20))
            .WithCharacterValue("eva", "at-nick", null, AttributeValue.FromText("The Wise"));
        AttributeCondition catholic = new AttributeCondition("at-religion") { Is = AttributeValue.FromChoice("cc-catholic") };
        AttributeCondition pagan = new AttributeCondition("at-religion") { Is = AttributeValue.FromChoice("cc-pagan") };

        Assert.Equal(new[] { "hugh", "karl" }, Meeting(book, null, catholic));
        Assert.Equal(new[] { "karl" }, Meeting(book, 1066, catholic));
        Assert.Equal(new[] { "hugh" }, Meeting(book, 1066, pagan));
        Assert.Empty(Meeting(book, 1090, pagan));
        Assert.Equal(new[] { "hugh", "karl" }, Meeting(book, null, new AttributeCondition("at-religion")));
        Assert.Equal(7, Meeting(book, null, new AttributeCondition("at-religion") { NoValue = true }).Length);
        Assert.Equal(new[] { "karl" }, Meeting(book, null, new AttributeCondition("at-wealth") { Highest = 10 }));
        Assert.Equal(new[] { "eva" }, Meeting(book, null, new AttributeCondition("at-wealth") { Lowest = 10.5 }));
        Assert.Equal(new[] { "eva" }, Meeting(book, null, new AttributeCondition("at-nick") { TextPart = "wise" }));

        // Every condition must be met, and the lineage too.
        Assert.Equal(new[] { "karl" }, Meeting(book, null, catholic, new AttributeCondition("at-wealth")));
        CharacterFilter capetCatholics = new CharacterFilter { LineageIds = new[] { "ln-capet" }, Conditions = new[] { catholic } };
        Assert.Equal(new[] { "hugh" }, Sorted(capetCatholics.Matching(book)));
    }

    [Fact]
    public void Several_characters_and_their_empty_lineage_go_in_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddLineageCommand(Capet));
        editor.Execute(new AddFamilyCommand(Family().Characters, Family().Marriages));
        CharacterBook before = editor.Characters;
        HashSet<string> removed = FamilyMembers.DescendantsAndSpouses(before, "odo");
        removed.Remove("eva");  // the user kept her with Ctrl+click

        RemovalEffects effects = RemovalEffects.Of(before, removed);
        Assert.Equal(1, effects.ChildrenLosingParent);  // Eva loses Anna
        Assert.Equal(1, effects.MarriagesLost);         // Anna and Emil
        Assert.Equal(0, effects.HoldingsLost);
        Assert.Equal("ln-capet", Assert.Single(effects.EmptiedLineages).Id);

        Assert.True(editor.Execute(new RemoveCharactersCommand(removed, new[] { "ln-capet" })).WasDone);
        Assert.Equal(new[] { "emil", "eva", "karl" }, Sorted(editor.Characters.Characters.Select(person => person.Id)));
        Assert.Null(editor.Characters.Find("eva")!.MotherId);
        Assert.Equal("emil", editor.Characters.Find("eva")!.FatherId);
        Assert.Empty(editor.Characters.Marriages);
        Assert.Empty(editor.Characters.Lineages);
        Assert.False(editor.Execute(new RemoveCharactersCommand(removed)).WasDone);

        Assert.Equal("Remove 6 characters", editor.Undo());
        Assert.Same(before, editor.Characters);
    }

    [Fact]
    public void A_lineage_that_still_has_members_or_branches_is_not_called_empty()
    {
        CharacterBook book = Family();
        Assert.Empty(RemovalEffects.Of(book, new HashSet<string> { "odo", "hugh" }).EmptiedLineages);
        CharacterBook withBranch = book.WithLineage(new Lineage("ln-valois", "Valois", new MapColour(9, 9, 9)) { FirstParentId = "ln-capet" });
        Assert.Empty(RemovalEffects.Of(withBranch, new HashSet<string> { "odo", "hugh", "anna", "louis" }).EmptiedLineages);

        // The younger house loses its only member in the same removal: both are left empty.
        CharacterBook both = withBranch.WithAdded(new Character("jean", "Jean") { LineageId = "ln-valois" });
        RemovalEffects all = RemovalEffects.Of(both, new HashSet<string> { "odo", "hugh", "anna", "louis", "jean" });
        Assert.Equal(new[] { "ln-valois", "ln-capet" }, all.EmptiedLineages.Select(lineage => lineage.Id));
    }

    [Fact]
    public void Functions_held_by_the_removed_people_go_and_are_counted()
    {
        CharacterBook book = Family().WithFunction(new StateFunction("fn-king", "st-1", "King"))
            .WithHolding(new Holding("hd-1", "odo", "fn-king"))
            .WithHolding(new Holding("hd-2", "hugh", "fn-king"))
            .WithHolding(new Holding("hd-3", "karl", "fn-king"));
        HashSet<string> removed = new HashSet<string> { "odo", "hugh" };
        Assert.Equal(2, RemovalEffects.Of(book, removed).HoldingsLost);
        Assert.Equal("hd-3", Assert.Single(book.WithRemoved(removed).Holdings).Id);
    }

    // The project owner's example: a family made by the generator by
    // mistake is found whole, with any lineage of the spouses.
    [Theory]
    [InlineData(null)]
    [InlineData("ln-capet")]
    public void A_generated_family_is_found_whole(string? spouseLineageId)
    {
        CharacterBook book = CharacterBook.Empty.WithLineage(Capet)
            .WithAdded(new Character("founder", "Founder") { Sex = Sex.Male, Birth = new CharacterDate(1000, "") })
            .WithAdded(new Character("stranger", "Stranger"));
        LineageRequest request = new LineageRequest(book, "founder", LineageSettings.Medieval, 5, NameLibrary.Empty) 
        {
            Spouses = spouseLineageId == null
                ? SpouseChoices.WithoutDynasty
                : new SpouseChoices { Percent = 100, Source = SpouseSource.Chosen, DynastyIds = new List<string> { spouseLineageId } },
        };
        GeneratedFamily made = LineageGenerator.Generate(request);
        CharacterBook grown = book.WithMany(made.People, made.Marriages);
        Assert.True(grown.Characters.Count > 10);
        HashSet<string> family = FamilyMembers.DescendantsAndSpouses(grown, "founder");
        Assert.Equal(grown.Characters.Count - 1, family.Count);
        Assert.DoesNotContain("stranger", family);
    }

    private static readonly Lineage Capet = new Lineage("ln-capet", "Capet", new MapColour(7, 7, 7));

    private static string[] Meeting(CharacterBook book, double? at, params AttributeCondition[] conditions)
    {
        return Sorted(new CharacterFilter { At = at, Conditions = conditions }.Matching(book));
    }

    [Fact]
    public void Married_children_and_office_are_looked_at_on_the_date_or_over_the_whole_life()
    {
        CharacterBook book = Family();
        Character odo = book.Find("odo")! with { Death = new CharacterDate(1070, "") };
        Character louis = book.Find("louis")! with { Birth = new CharacterDate(1060, "") };
        book = book.WithChanged(odo).WithChanged(louis)
            .WithFunction(new StateFunction("fn-king", "st-1", "King"))
            .WithHolding(new Holding("hd-1", "odo", "fn-king") { Start = 1040, End = 1070 });

        Assert.Equal(new[] { "eva", "karl", "louis" }, Sorted(new CharacterFilter { Married = false }.Matching(book)));
        Assert.Contains("berta", new CharacterFilter { Married = true, AliveAt = 1069 }.Matching(book));
        Assert.DoesNotContain("berta", new CharacterFilter { Married = true, AliveAt = 1071 }.Matching(book));  // a widow
        Assert.Equal(new[] { "eva", "louis" }, Sorted(new CharacterFilter { WithChildren = false }.Matching(book)));
        Assert.Contains("hugh", new CharacterFilter { WithChildren = false, AliveAt = 1050 }.Matching(book));  // Louis is born in 1060
        Assert.Equal(new[] { "odo" }, Sorted(new CharacterFilter { WithOffice = true }.Matching(book)));
        Assert.Empty(new CharacterFilter { WithOffice = true, AliveAt = 1030 }.Matching(book));
        Assert.Equal(8, new CharacterFilter { WithOffice = false }.Matching(book).Count);
        Assert.False(new CharacterFilter { WithOffice = false }.KeepsEveryone);
    }

    private static string[] Sorted(IEnumerable<string> ids)
    {
        return ids.OrderBy(id => id, System.StringComparer.Ordinal).ToArray();
    }

    private static CharacterBook Family()
    {
        return CharacterBook.Empty.WithLineage(Capet).WithMany(
            new[]
            {
                new Character("odo", "Odo") { LineageId = "ln-capet" },
                new Character("berta", "Berta"),
                new Character("hugh", "Hugh") { FatherId = "odo", MotherId = "berta", LineageId = "ln-capet" },
                new Character("anna", "Anna") { FatherId = "odo", MotherId = "berta", LineageId = "ln-capet" },
                new Character("clara", "Clara"),
                new Character("louis", "Louis") { FatherId = "hugh", MotherId = "clara", LineageId = "ln-capet" },
                new Character("karl", "Karl"),
                new Character("emil", "Emil") { FatherId = "karl" },
                new Character("eva", "Eva") { FatherId = "emil", MotherId = "anna" },
            },
            new[]
            {
                new Marriage("mg-1", "odo", "berta"),
                new Marriage("mg-2", "hugh", "clara"),
                new Marriage("mg-3", "emil", "anna"),
            });
    }
}
