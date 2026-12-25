// FolderTests.cs
//
// WHAT: the folders of the lists (format 1.30, subset 1.13): their rules,
// and the folder commands, each one undo step.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.ListTests;

public sealed class FolderTests
{
    private static ListFolder Folder(string id, string? parent = null, string list = FolderLists.Characters)
    {
        return new ListFolder(id, list, id) { ParentId = parent };
    }

    [Fact]
    public void Folders_that_break_a_rule_are_refused_with_a_reason()
    {
        Assert.Empty(FolderBook.FindProblems(new[] { Folder("fd-1", "fd-2"), Folder("fd-2") }));
        Assert.Contains("does not exist", Assert.Single(FolderBook.FindProblems(new[] { Folder("fd-1", "fd-9") })));
        Assert.Contains("another list", Assert.Single(FolderBook.FindProblems(new[] { Folder("fd-1", "fd-2"), Folder("fd-2", null, FolderLists.Lineages) })));
        Assert.Contains("two folders", FolderBook.FindProblems(new[] { Folder("fd-1"), Folder("fd-1") })[0], StringComparison.OrdinalIgnoreCase);
        List<string> circle = FolderBook.FindProblems(new[] { Folder("fd-1", "fd-2"), Folder("fd-2", "fd-1"), Folder("fd-3", "fd-1") });
        Assert.Equal(2, circle.Count);
        Assert.Contains("lie in itself", circle[0]);
        Assert.Throws<ArgumentException>(() => new FolderBook(new[] { Folder("fd-1") }, new Dictionary<string, string> { ["ch-1"] = "fd-9" }));
    }

    [Fact]
    public void An_object_lies_in_one_folder_and_moves_up_when_it_is_removed()
    {
        FolderBook book = FolderBook.Empty.WithFolder(Folder("fd-1")).WithFolder(Folder("fd-2", "fd-1")).WithFolder(Folder("fd-3", "fd-2"));
        book = book.WithPlaced(new[] { "ch-a", "ch-b" }, "fd-1").WithPlaced(new[] { "ch-a" }, "fd-2");
        Assert.Equal("fd-2", book.PlaceOf("ch-a"));
        Assert.Equal("fd-1", book.PlaceOf("ch-b"));
        Assert.Same(book, book.WithPlaced(new[] { "ch-a" }, "fd-2"));

        FolderBook without = book.WithoutFolder("fd-2");
        Assert.Equal("fd-1", without.PlaceOf("ch-a"));
        Assert.Equal("fd-1", without.Find("fd-3")!.ParentId);
        Assert.Null(without.WithoutFolder("fd-1").PlaceOf("ch-a"));
    }

    [Fact]
    public void Folder_commands_are_undoable_steps()
    {
        MapEditor editor = new MapEditor();
        int heard = 0;
        editor.FoldersChanged += (sender, e) => heard++;
        Assert.True(editor.Execute(new AddFolderCommand(Folder("fd-1"), new[] { "ch-a" })).WasDone);
        Assert.True(editor.Execute(new AddFolderCommand(Folder("fd-2", "fd-1"))).WasDone);
        Assert.True(editor.Execute(new PlaceInFolderCommand(new[] { "ch-a" }, "fd-2")).WasDone);
        Assert.True(editor.Execute(new ChangeFolderCommand(editor.Folders.Find("fd-2")! with { Hidden = true }, "Hide folder")).WasDone);
        Assert.False(editor.Execute(new ChangeFolderCommand(Folder("fd-1", "fd-2"))).WasDone);
        Assert.Equal("Nothing changed.", editor.Execute(new PlaceInFolderCommand(new[] { "ch-a" }, "fd-2")).RefusalReason);
        Assert.True(editor.Execute(new RemoveFolderCommand("fd-1")).WasDone);
        Assert.Equal(5, heard);
        Assert.Equal("fd-2", editor.ToDocument().Folders.PlaceOf("ch-a"));

        Assert.Equal("Remove folder", editor.Undo());
        Assert.Equal("Hide folder", editor.Undo());
        Assert.False(editor.Folders.Find("fd-2")!.Hidden);
        Assert.Equal("Put in folder", editor.Undo());
        Assert.Equal("fd-1", editor.Folders.PlaceOf("ch-a"));
        Assert.Equal("Put in folder", editor.Redo());
        Assert.Equal("fd-2", editor.Folders.PlaceOf("ch-a"));
    }

    [Fact]
    public void Folders_do_not_change_in_view_mode()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddFolderCommand(Folder("fd-1")));
        editor.SetViewMode(true);
        Assert.False(editor.Execute(new RemoveFolderCommand("fd-1")).WasDone);
        Assert.NotNull(editor.Folders.Find("fd-1"));
    }

    [Fact]
    public void A_removed_character_comes_back_in_its_folder()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddCharacterCommand(new Character("ch-a", "A")));
        editor.Execute(new AddFolderCommand(Folder("fd-1"), new[] { "ch-a" }));
        editor.Execute(new RemoveCharacterCommand("ch-a"));
        editor.Undo();
        Assert.NotNull(editor.Characters.Find("ch-a"));
        Assert.Equal("fd-1", editor.Folders.PlaceOf("ch-a"));
    }

    [Fact]
    public void Pasting_with_folders_is_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddFolderCommand(Folder("fd-1")));
        int steps = editor.History.UndoCount;
        CommandResult result = editor.ExecuteThenPlace(
            () => editor.Execute(new AddCharacterCommand(new Character("ch-new", "New"))),
            folders => folders.WithPlaced(new[] { "ch-new" }, "fd-1"));
        Assert.True(result.WasDone);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal("fd-1", editor.Folders.PlaceOf("ch-new"));

        editor.Undo();
        Assert.Null(editor.Characters.Find("ch-new"));
        Assert.Null(editor.Folders.PlaceOf("ch-new"));
        editor.Redo();
        Assert.Equal("fd-1", editor.Folders.PlaceOf("ch-new"));

        // A refused command puts nothing in folders.
        Assert.False(editor.ExecuteThenPlace(
            () => editor.Execute(new AddCharacterCommand(new Character("ch-new", "Again"))),
            folders => throw new InvalidOperationException("must not run")).WasDone);
    }
}
