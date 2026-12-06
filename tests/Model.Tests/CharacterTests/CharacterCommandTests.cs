// CharacterCommandTests.cs
//
// WHAT: character and marriage commands through the map editor (subset
// 1.5): each is one undo step, refusals say why and change nothing,
// undo and redo bring the book back, and the saved picture of the map
// (ToDocument) holds the characters.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class CharacterCommandTests
{
    [Fact]
    public void Adding_changing_and_removing_are_undoable_steps()
    {
        MapEditor editor = new MapEditor();
        int heard = 0;
        editor.CharactersChanged += (sender, e) => heard++;
        Character robert = new Character("ch-robert", "Robert");
        Assert.True(editor.Execute(new AddCharacterCommand(robert)).WasDone);
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-hugh", "Hugh") { FatherId = "ch-robert" }, "Add child")).WasDone);
        Assert.True(editor.Execute(new ChangeCharacterCommand(robert with { Name = "Robert the Wise", Sex = Sex.Male })).WasDone);
        Assert.Equal("Robert the Wise", editor.Characters.Find("ch-robert")!.Name);
        Assert.True(editor.Execute(new RemoveCharacterCommand("ch-robert")).WasDone);
        Assert.Null(editor.Characters.Find("ch-hugh")!.FatherId);
        Assert.Equal(4, heard);

        Assert.Equal("Remove character", editor.Undo());
        Assert.Equal("ch-robert", editor.Characters.Find("ch-hugh")!.FatherId);
        Assert.Equal("Change character", editor.Undo());
        Assert.Equal("Robert", editor.Characters.Find("ch-robert")!.Name);
        Assert.Equal("Add child", editor.Undo());
        Assert.Null(editor.Characters.Find("ch-hugh"));
        Assert.Equal("Add child", editor.Redo());
        Assert.NotNull(editor.Characters.Find("ch-hugh"));
        Assert.Equal(8, heard);
    }

    [Fact]
    public void Refused_commands_say_why_and_change_nothing()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddCharacterCommand(new Character("ch-a", "A")));
        editor.Execute(new AddCharacterCommand(new Character("ch-b", "B") { FatherId = "ch-a" }));
        CharacterBook before = editor.Characters;
        int steps = editor.History.UndoCount;

        CommandResult circle = editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("ch-a")! with { FatherId = "ch-b" }));
        Assert.False(circle.WasDone);
        Assert.Contains("own ancestor", circle.RefusalReason);
        Assert.False(editor.Execute(new AddCharacterCommand(new Character("ch-a", "Again"))).WasDone);
        Assert.False(editor.Execute(new RemoveCharacterCommand("ch-gone")).WasDone);
        Assert.Equal("Nothing changed.", editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("ch-b")! with { AdoptiveParentIds = new List<string>() })).RefusalReason);
        Assert.False(editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-a", "ch-nobody"))).WasDone);
        Assert.Same(before, editor.Characters);
        Assert.Equal(steps, editor.History.UndoCount);
    }

    [Fact]
    public void Marriages_are_added_changed_and_removed()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddCharacterCommand(new Character("ch-a", "A")));
        editor.Execute(new AddCharacterCommand(new Character("ch-b", "B")));
        Marriage marriage = new Marriage("mg-1", "ch-a", "ch-b") { Married = new CharacterDate(1050, "") };
        Assert.True(editor.Execute(new AddMarriageCommand(marriage)).WasDone);
        Assert.True(editor.Execute(new ChangeMarriageCommand(marriage with { Divorced = new CharacterDate(1060, "") })).WasDone);
        Assert.False(editor.Execute(new ChangeMarriageCommand(marriage with { Divorced = new CharacterDate(1040, "") })).WasDone);
        Assert.Equal(1060, editor.Characters.FindMarriage("mg-1")!.Divorced.Number);
        Assert.True(editor.Execute(new RemoveMarriageCommand("mg-1")).WasDone);
        Assert.Empty(editor.Characters.Marriages);
        editor.Undo();
        Assert.Single(editor.Characters.MarriagesOf("ch-b"));
    }

    [Fact]
    public void The_saved_map_holds_the_characters_and_other_steps_leave_them_alone()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddCharacterCommand(new Character("ch-a", "A")));
        MapDocument.MapDocument saved = editor.ToDocument();
        Assert.Single(saved.Characters.Characters);
        Assert.Single(new MapEditor(saved).Characters.Characters);

        // A shape step's undo must not bring back an older book of characters.
        editor.Execute(new DrawLineCommand(new List<Geometry.Position> { new(0, 0), new(10, 0), new(10, 10), new(0, 0) }, 1));
        editor.Undo();
        Assert.Single(editor.Characters.Characters);
    }
}
