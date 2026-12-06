// LineageTests.cs
//
// WHAT: lineages (dynasties and houses, format 1.14) in the book of
// characters: the rules (older lineages exist, no lineage comes from
// itself, a character's lineage exists), members and branches, removing a
// lineage, "found a new lineage from these two", the newborn rule, and the
// lineage commands with undo.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class LineageTests
{
    private static readonly MapColour Blue = new MapColour(20, 60, 200);

    private static Lineage Make(string id, string? first = null, string? second = null, LineageRule rule = LineageRule.Father)
    {
        return new Lineage(id, id.Substring(3), Blue) { FirstParentId = first, SecondParentId = second, Rule = rule };
    }

    private static CharacterBook Book(IEnumerable<Character> people, params Lineage[] lineages)
    {
        return new CharacterBook(people, new List<Marriage>(), lineages);
    }

    [Fact]
    public void Lineages_at_any_depth_from_none_one_or_two_older_lineages_are_accepted()
    {
        CharacterBook book = Book(
            new[] { new Character("ch-a", "A") { LineageId = "ln-valois" } },
            Make("ln-capet"), Make("ln-valois", "ln-capet"), Make("ln-anjou", "ln-valois"), Make("ln-iso"), Make("ln-mix", "ln-anjou", "ln-iso"));
        Assert.Equal(5, book.Lineages.Count);
        Assert.Equal(new[] { "ln-valois" }, book.BranchesOf("ln-capet").ConvertAll(l => l.Id));
        Assert.Equal(new[] { "ln-mix" }, book.BranchesOf("ln-iso").ConvertAll(l => l.Id));
        Assert.Equal("ch-a", Assert.Single(book.MembersOf("ln-valois")).Id);
        Assert.Equal("House valois", (book.FindLineage("ln-valois")! with { Label = "House" }).FullName);
    }

    [Theory]
    [InlineData("missing parent")]
    [InlineData("own parent")]
    [InlineData("same parent twice")]
    [InlineData("second without first")]
    [InlineData("circle")]
    [InlineData("member of a missing lineage")]
    [InlineData("same ID twice")]
    public void Broken_lineages_are_refused_with_a_reason(string what)
    {
        List<Character> people = new List<Character> { new Character("ch-a", "A") };
        Lineage[] lineages = what switch
        {
            "missing parent" => new[] { Make("ln-a", "ln-ghost") },
            "own parent" => new[] { Make("ln-a", "ln-a") },
            "same parent twice" => new[] { Make("ln-b"), Make("ln-a", "ln-b", "ln-b") },
            "second without first" => new[] { Make("ln-b"), Make("ln-a", null, "ln-b") },
            "circle" => new[] { Make("ln-a", "ln-c"), Make("ln-b", "ln-a"), Make("ln-c", "ln-b") },
            "same ID twice" => new[] { Make("ln-a"), Make("ln-a") },
            _ => new[] { Make("ln-a") },
        };
        if (what == "member of a missing lineage")
        {
            people[0] = people[0] with { LineageId = "ln-ghost" };
        }

        List<string> problems = CharacterRules.FindProblems(people, new List<Marriage>(), lineages);
        Assert.NotEmpty(problems);
        Assert.Throws<ArgumentException>(() => Book(people, lineages));
        if (what == "circle")
        {
            Assert.Contains("would come from itself", problems[0]);
        }
    }

    [Fact]
    public void Removing_a_lineage_frees_its_members_and_its_branches_keep_their_other_parent()
    {
        CharacterBook book = Book(
            new[] { new Character("ch-a", "A") { LineageId = "ln-a" }, new Character("ch-b", "B") { LineageId = "ln-mix" } },
            Make("ln-a"), Make("ln-b"), Make("ln-mix", "ln-a", "ln-b"), Make("ln-branch", "ln-a"));
        CharacterBook after = book.WithoutLineage("ln-a");
        Assert.Null(after.FindLineage("ln-a"));
        Assert.Null(after.Find("ch-a")!.LineageId);
        Assert.Equal("ln-mix", after.Find("ch-b")!.LineageId);
        Assert.Equal("ln-b", after.FindLineage("ln-mix")!.FirstParentId);   // the second parent moved up
        Assert.Null(after.FindLineage("ln-mix")!.SecondParentId);
        Assert.Null(after.FindLineage("ln-branch")!.FirstParentId);
        Assert.Same(book, book.WithoutLineage("ln-nothing"));
    }

    [Fact]
    public void Founding_a_lineage_from_two_moves_the_chosen_characters_into_it()
    {
        CharacterBook book = Book(
            new[] { new Character("ch-a", "A") { LineageId = "ln-a" }, new Character("ch-b", "B"), new Character("ch-c", "C") { LineageId = "ln-a" } },
            Make("ln-a"), Make("ln-b"));
        MapEditor editor = new MapEditor();
        foreach (Lineage lineage in book.Lineages)
        {
            Assert.True(editor.Execute(new AddLineageCommand(lineage)).WasDone);
        }

        foreach (Character person in book.Characters)
        {
            Assert.True(editor.Execute(new AddCharacterCommand(person)).WasDone);
        }

        Lineage mix = Make("ln-mix", "ln-a", "ln-b");
        Assert.True(editor.Execute(new FoundLineageCommand(mix, new[] { "ch-a", "ch-b" })).WasDone);
        Assert.Equal("ln-mix", editor.Characters.Find("ch-a")!.LineageId);
        Assert.Equal("ln-mix", editor.Characters.Find("ch-b")!.LineageId);
        Assert.Equal("ln-a", editor.Characters.Find("ch-c")!.LineageId);
        Assert.Equal("Found lineage", editor.Undo());
        Assert.Null(editor.Characters.FindLineage("ln-mix"));
        Assert.Equal("ln-a", editor.Characters.Find("ch-a")!.LineageId);

        CommandResult refused = editor.Execute(new FoundLineageCommand(Make("ln-x"), new[] { "ch-ghost" }));
        Assert.False(refused.WasDone);
        Assert.Contains("ch-ghost", refused.RefusalReason);
    }

    [Fact]
    public void Lineage_commands_are_undoable_and_refusals_change_nothing()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddLineageCommand(Make("ln-a"))).WasDone);
        Assert.True(editor.Execute(new AddLineageCommand(Make("ln-b", "ln-a"))).WasDone);
        CommandResult circle = editor.Execute(new ChangeLineageCommand(editor.Characters.FindLineage("ln-a")! with { FirstParentId = "ln-b" }));
        Assert.False(circle.WasDone);
        Assert.Contains("would come from itself", circle.RefusalReason);
        Assert.False(editor.Execute(new ChangeLineageCommand(editor.Characters.FindLineage("ln-a")!)).WasDone);  // nothing changed
        Assert.True(editor.Execute(new ChangeLineageCommand(editor.Characters.FindLineage("ln-a")! with { Name = "Capet" })).WasDone);
        Assert.True(editor.Execute(new RemoveLineageCommand("ln-a")).WasDone);
        Assert.Null(editor.Characters.FindLineage("ln-b")!.FirstParentId);
        Assert.Equal("Remove lineage", editor.Undo());
        Assert.Equal("ln-a", editor.Characters.FindLineage("ln-b")!.FirstParentId);
        Assert.Equal("Capet", editor.Characters.FindLineage("ln-a")!.Name);

        Character person = new Character("ch-a", "A");
        Assert.True(editor.Execute(new AddCharacterCommand(person)).WasDone);
        Assert.True(editor.Execute(new ChangeCharacterCommand(person with { LineageId = "ln-b" }, "Set lineage")).WasDone);
        Assert.Equal("ln-b", editor.Characters.Find("ch-a")!.LineageId);
        Assert.False(editor.Execute(new ChangeCharacterCommand(person with { LineageId = "ln-ghost" })).WasDone);
    }

    [Theory]
    [InlineData(LineageRule.Father, LineageRule.Father, "ln-f")]       // only the father's lineage claims
    [InlineData(LineageRule.Mother, LineageRule.Mother, "ln-m")]       // only the mother's lineage claims
    [InlineData(LineageRule.Father, LineageRule.Mother, "ln-f")]       // both claim: the higher-ranked (father) wins
    [InlineData(LineageRule.Mother, LineageRule.Father, "ln-f")]       // neither claims: the higher-ranked (father) wins
    [InlineData(LineageRule.HigherRanked, LineageRule.HigherRanked, "ln-f")]
    [InlineData(LineageRule.Mother, LineageRule.HigherRanked, "ln-f")] // neither claims (mother ranks lower)
    public void The_newborn_rule_mixes_both_parents_lineages(LineageRule fatherRule, LineageRule motherRule, string expected)
    {
        CharacterBook book = Book(
            new[] { new Character("ch-f", "F") { LineageId = "ln-f" }, new Character("ch-m", "M") { LineageId = "ln-m" } },
            Make("ln-f", rule: fatherRule), Make("ln-m", rule: motherRule));
        Assert.Equal(expected, LineageInheritance.LineageOfChild(book, "ch-f", "ch-m"));
    }

    [Fact]
    public void A_child_gets_a_lineage_whenever_a_parent_has_one()
    {
        CharacterBook book = Book(
            new[] { new Character("ch-f", "F"), new Character("ch-m", "M") { LineageId = "ln-m" }, new Character("ch-s", "S") { LineageId = "ln-m" } },
            Make("ln-m", rule: LineageRule.Father));
        Assert.Equal("ln-m", LineageInheritance.LineageOfChild(book, "ch-f", "ch-m"));
        Assert.Equal("ln-m", LineageInheritance.LineageOfChild(book, null, "ch-m"));
        Assert.Equal("ln-m", LineageInheritance.LineageOfChild(book, "ch-s", "ch-m"));  // same lineage
        Assert.Null(LineageInheritance.LineageOfChild(book, "ch-f", null));
        Assert.Null(LineageInheritance.LineageOfChild(book, null, null));
        Character child = new Character("ch-c", "C") { MotherId = "ch-m" };
        Assert.Equal("ln-m", LineageInheritance.LineageByRule(book, child));
    }
}
