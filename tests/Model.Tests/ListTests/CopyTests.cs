// CopyTests.cs
//
// WHAT: copies of the objects of the lists (0.58.0): new IDs, links that
// follow the copies, what is left out, and pasting as one undo step, also
// into another map.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.ListTests;

public sealed class CopyTests
{
    private static readonly MapColour Blue = new MapColour(0, 0, 200);

    private static CharacterBook Family()
    {
        return new CharacterBook(
            new[]
            {
                new Character("ch-dad", "Dad") { LineageId = "ln-a", Tags = new[] { "old" } },
                new Character("ch-mum", "Mum"),
                new Character("ch-son", "Son") { FatherId = "ch-dad", MotherId = "ch-mum", Notes = "Tall" },
            },
            new[] { new Marriage("mg-1", "ch-dad", "ch-mum") { Married = new CharacterDate(1050, "") } },
            new[] { new Lineage("ln-a", "Alba", Blue), new Lineage("ln-b", "Branch", Blue) { FirstParentId = "ln-a" } });
    }

    [Fact]
    public void A_copied_family_has_its_own_links_and_marriages()
    {
        CharacterBook book = Family();
        List<Character> copies = CharacterCopies.OfCharacters(book, new[] { "ch-dad", "ch-son", "ch-gone" }, book,
            out List<Marriage> marriages, out Dictionary<string, string> newIds);
        Assert.Equal(2, copies.Count);
        Assert.Empty(marriages);  // Mum was not copied
        Character son = copies.Single(one => one.Name == "Son");
        Assert.Equal(newIds["ch-dad"], son.FatherId);
        Assert.Equal("ch-mum", son.MotherId);
        Assert.Equal("Tall", son.Notes);
        Assert.Equal(new[] { "old" }, copies.Single(one => one.Name == "Dad").Tags);
        Assert.Equal("ln-a", copies.Single(one => one.Name == "Dad").LineageId);

        CharacterCopies.OfCharacters(book, new[] { "ch-dad", "ch-mum" }, book, out marriages, out newIds);
        Marriage marriage = Assert.Single(marriages);
        Assert.Equal(newIds["ch-dad"], marriage.FirstId);
        Assert.Equal(1050, marriage.Married!.Number);
    }

    [Fact]
    public void Copies_for_another_map_drop_the_links_it_does_not_have()
    {
        CharacterBook empty = new CharacterBook(new List<Character>(), new List<Marriage>());
        Character son = Assert.Single(CharacterCopies.OfCharacters(Family(), new[] { "ch-son" }, empty, out _, out _));
        Assert.Null(son.FatherId);
        Assert.Null(son.MotherId);
    }

    [Fact]
    public void Copied_lineages_follow_each_other_and_get_a_free_name()
    {
        CharacterBook book = Family();
        List<Lineage> copies = CharacterCopies.OfLineages(book, new[] { "ln-a", "ln-b" }, book, out Dictionary<string, string> newIds);
        Assert.Equal(new[] { "Alba (copy)", "Branch (copy)" }, copies.ConvertAll(one => one.Name));
        Assert.Equal(newIds["ln-a"], copies[1].FirstParentId);

        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddFamilyCommand(book.Characters, book.Marriages, "Start", book.Lineages)).WasDone);
        Assert.True(editor.Execute(new AddFamilyCommand(new List<Character>(), new List<Marriage>(), "Paste", copies)).WasDone);
        Assert.Equal(4, editor.Characters.Lineages.Count);
        Assert.Equal("Alba (copy 2)", CharacterCopies.OfLineages(editor.Characters, new[] { "ln-a" }, editor.Characters, out _)[0].Name);
    }

    [Fact]
    public void Pasted_states_follow_each_other_and_keep_functions_without_holders()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new CreateAttributeCommand(StateModelTests.Realms())).WasDone);
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-k", "King"))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-1", "st-france", "King") { IsHeadOfState = true })).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-k", "fn-1") { Start = 1000 })).WasDone);

        PasteStatesCommand paste = new PasteStatesCommand(editor.Timed.Starting.Find("at-states")!, editor.Characters, "at-states", new[] { "st-france", "st-paris", "st-dijon" });
        Assert.True(editor.Execute(paste).WasDone);
        AttributeDefinition after = editor.Timed.Starting.Find("at-states")!;
        Assert.Equal(8, after.States.Count);
        PoliticalState paris = after.FindState(paste.NewIds["st-paris"])!;
        Assert.Equal("Paris (copy)", paris.Name);
        Assert.Equal(paste.NewIds["st-france"], paris.UpperId);
        Assert.Equal("lk-sub", paris.KindId);
        Assert.Equal("st-burgundy", after.FindState(paste.NewIds["st-dijon"])!.UpperId);
        StateFunction king = Assert.Single(editor.Characters.Functions, one => one.StateId == paste.NewIds["st-france"]);
        Assert.True(king.IsHeadOfState);
        Assert.Single(editor.Characters.Holdings);

        editor.Undo();
        Assert.Equal(5, editor.Timed.Starting.Find("at-states")!.States.Count);
        Assert.Single(editor.Characters.Functions);
    }

    [Fact]
    public void States_pasted_in_another_map_find_the_kind_of_link_by_its_name()
    {
        MapEditor other = new MapEditor();
        Assert.True(other.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-other", "Realms",
            new[] { new LinkKind("lk-x", "Substate", true) }, new List<PoliticalState>()))).WasDone);
        CharacterBook nobody = new CharacterBook(new List<Character>(), new List<Marriage>());
        PasteStatesCommand paste = new PasteStatesCommand(StateModelTests.Realms(), nobody, "at-other", new[] { "st-france", "st-paris", "st-burgundy" });
        CommandResult result = other.Execute(paste);
        Assert.True(result.WasDone, result.RefusalReason);
        AttributeDefinition after = other.Timed.Starting.Find("at-other")!;
        Assert.Equal("lk-x", after.FindState(paste.NewIds["st-paris"])!.KindId);

        // "Vassal" does not exist there: Burgundy stands alone rather than under an invented link.
        Assert.Null(after.FindState(paste.NewIds["st-burgundy"])!.UpperId);
    }

    [Fact]
    public void Pasted_attributes_get_new_ids_everywhere()
    {
        MapEditor editor = new MapEditor();
        AttributeDefinition family = AttributeDefinition.MakeGroups("at-g", "Culture",
            new[] { new GroupLevel("lv-1", "Culture"), new GroupLevel("lv-2", "Family") },
            new[] { new ProvinceGroup("gr-1", "Breton", Blue, "lv-1", "gr-2"), new ProvinceGroup("gr-2", "Celtic", Blue, "lv-2", null) });
        AttributeDefinition kind = AttributeDefinition.MakeCategory("at-c", "Climate", new[] { new CategoryChoice("cc-1", "Cold", Blue) });
        editor.Execute(new CreateAttributeCommand(family));
        editor.Execute(new CreateAttributeCommand(kind));
        editor.Execute(new CreateAttributeCommand(StateModelTests.Realms()));

        PasteAttributesCommand paste = new PasteAttributesCommand(editor.Timed.Starting.Attributes);
        CommandResult result = editor.Execute(paste);
        Assert.True(result.WasDone, result.RefusalReason);
        AttributeBook book = editor.Timed.Starting;
        Assert.Equal(6, book.Attributes.Count);
        AttributeDefinition copy = book.Find(paste.NewIds["at-g"])!;
        Assert.Equal("Culture (copy)", copy.Name);
        Assert.Equal(copy.Groups[1].Id, copy.Groups[0].ParentId);
        Assert.Equal(copy.Levels[0].Id, copy.Groups[0].LevelId);
        Assert.NotEqual("gr-2", copy.Groups[1].Id);
        Assert.NotEqual("cc-1", book.Find(paste.NewIds["at-c"])!.Choices[0].Id);
        AttributeDefinition states = book.Find(paste.NewIds["at-states"])!;
        Assert.Equal(states.States[0].Id, states.States[1].UpperId);

        editor.Undo();
        Assert.Equal(3, editor.Timed.Starting.Attributes.Count);
    }
}
