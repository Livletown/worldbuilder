// ManyObjectsTests.cs
//
// WHAT: the commands that change several objects at once (0.58.0): tags,
// and removing lineages, states and attributes, each one undo step.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Xunit;

namespace Worldbuilder.Model.Tests.ListTests;

public sealed class ManyObjectsTests
{
    private static readonly MapColour Blue = new MapColour(0, 0, 200);

    private static MapEditor Editor()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new CreateAttributeCommand(StateModelTests.Realms()));
        editor.Execute(new AddFamilyCommand(
            new[] { new Character("ch-a", "A") { LineageId = "ln-a" }, new Character("ch-b", "B") { Tags = new[] { "Exiled" } } },
            new List<Marriage>(), "Start",
            new[] { new Lineage("ln-a", "Alba", Blue), new Lineage("ln-b", "Branch", Blue) { FirstParentId = "ln-a" } }));
        return editor;
    }

    [Fact]
    public void A_list_of_tags_gains_and_loses_a_tag_without_caring_about_capitals()
    {
        string[] tags = { "Exiled", "noble" };
        Assert.Same(tags, TagList.WithTag(tags, " exiled ", true));
        Assert.Same(tags, TagList.WithTag(tags, "poor", false));
        Assert.Equal(new[] { "noble" }, TagList.WithTag(tags, "EXILED", false));
        Assert.Equal(new[] { "Exiled", "noble", "poor" }, TagList.WithTag(tags, "poor", true));
    }

    [Fact]
    public void One_step_tags_characters_and_lineages()
    {
        MapEditor editor = Editor();
        Assert.True(editor.Execute(new TagInCharacterBookCommand(new[] { "ch-a", "ch-b", "ln-a" }, "exiled", true)).WasDone);
        Assert.Equal(new[] { "exiled" }, editor.Characters.Find("ch-a")!.Tags);
        Assert.Equal(new[] { "Exiled" }, editor.Characters.Find("ch-b")!.Tags);
        Assert.Equal(new[] { "exiled" }, editor.Characters.FindLineage("ln-a")!.Tags);
        Assert.False(editor.Execute(new TagInCharacterBookCommand(new[] { "ch-a" }, "exiled", true)).WasDone);
        Assert.True(editor.Execute(new TagInCharacterBookCommand(new[] { "ch-a", "ch-b" }, "exiled", false)).WasDone);
        Assert.Empty(editor.Characters.Find("ch-b")!.Tags);
        editor.Undo();
        editor.Undo();
        Assert.Empty(editor.Characters.Find("ch-a")!.Tags);
    }

    [Fact]
    public void One_step_tags_attributes_and_states()
    {
        MapEditor editor = Editor();
        Assert.True(editor.Execute(new TagInAttributeBookCommand(new[] { "at-states", "st-paris", "st-savoy" }, "draft", true)).WasDone);
        AttributeDefinition states = editor.Timed.Starting.Find("at-states")!;
        Assert.Equal(new[] { "draft" }, states.Tags);
        Assert.Equal(new[] { "draft" }, states.FindState("st-paris")!.Tags);
        Assert.Empty(states.FindState("st-france")!.Tags);
        Assert.True(editor.Execute(new TagInAttributeBookCommand(new[] { "st-paris" }, "draft", false)).WasDone);
        Assert.Empty(editor.Timed.Starting.Find("at-states")!.FindState("st-paris")!.Tags);
    }

    [Fact]
    public void Removing_lineages_frees_their_members_and_branches()
    {
        MapEditor editor = Editor();
        Assert.True(editor.Execute(new RemoveLineagesCommand(new[] { "ln-a", "ln-gone" })).WasDone);
        Assert.Null(editor.Characters.Find("ch-a")!.LineageId);
        Assert.Null(Assert.Single(editor.Characters.Lineages).FirstParentId);
        editor.Undo();
        Assert.True(editor.Execute(new RemoveLineagesCommand(new[] { "ln-a", "ln-b" })).WasDone);
        Assert.Equal("Remove 2 dynasties", editor.Undo());
        Assert.Equal("ln-a", editor.Characters.FindLineage("ln-b")!.FirstParentId);
    }

    [Fact]
    public void Removing_states_removes_their_functions_too()
    {
        MapEditor editor = Editor();
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-1", "st-burgundy", "Duke")));
        Assert.True(editor.Execute(new RemoveStatesCommand("at-states", new[] { "st-burgundy", "st-savoy" })).WasDone);
        Assert.Equal(3, editor.Timed.Starting.Find("at-states")!.States.Count);
        Assert.Null(editor.Timed.Starting.Find("at-states")!.FindState("st-dijon")!.UpperId);
        Assert.Empty(editor.Characters.Functions);
        Assert.False(editor.Execute(new RemoveStatesCommand("at-states", new[] { "st-savoy" })).WasDone);
        Assert.Equal("Remove 2 states", editor.Undo());
        Assert.Single(editor.Characters.Functions);
    }

    [Fact]
    public void Several_attributes_are_deleted_in_one_step()
    {
        MapEditor editor = Editor();
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeText("at-t", "Notes")));
        Assert.True(editor.Execute(new DeleteAttributesCommand(new[] { "at-t", "at-states", "at-gone" })).WasDone);
        Assert.Empty(editor.Timed.Starting.Attributes);
        editor.Undo();
        Assert.Equal(2, editor.Timed.Starting.Attributes.Count);
        Assert.False(editor.Execute(new DeleteAttributesCommand(new[] { "at-gone" })).WasDone);
    }

    [Fact]
    public void Several_tags_are_added_at_once_with_commas()
    {
        Assert.Equal(new[] { "noble", "exiled", "poor" }, TagList.WithTag(new[] { "noble" }, "exiled, Noble, poor", true));
        string[] tags = { "noble", "exiled" };
        Assert.Same(tags, TagList.WithTag(tags, "NOBLE, exiled", true));  // nothing new
        Assert.Equal(new[] { "exiled" }, TagList.WithTag(tags, "Noble", false));
    }

    [Fact]
    public void Removing_both_older_lineages_at_once_leaves_a_founding_one()
    {
        CharacterBook book = CharacterBook.Empty.WithMany(new[] { new Character("ch-1", "Hugh") { LineageId = "ln-a" } }, new Marriage[0], new[]
        {
            new Lineage("ln-a", "A", new MapColour(1, 2, 3)), new Lineage("ln-b", "B", new MapColour(1, 2, 3)),
            new Lineage("ln-c", "C", new MapColour(1, 2, 3)) { FirstParentId = "ln-a", SecondParentId = "ln-b" },
        });
        CharacterBook after = book.WithoutLineages(new HashSet<string> { "ln-a", "ln-b", "ln-gone" });
        Assert.Empty(Assert.Single(after.Lineages).ParentIds());
        Assert.Null(after.Find("ch-1")!.LineageId);
        Assert.Same(after, after.WithoutLineages(new HashSet<string> { "ln-gone" }));
    }
}
