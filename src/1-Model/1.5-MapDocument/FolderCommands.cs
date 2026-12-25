// FolderCommands.cs
//
// WHAT: the commands on the folders of the lists (format 1.30, subset
// 1.13), each ONE undo step:
//   - AddFolderCommand: a new folder, and the objects to put in it;
//   - ChangeFolderCommand: its name, the folder it lies in, hidden or not;
//   - RemoveFolderCommand: removes a folder; what is in it moves up;
//   - PlaceInFolderCommand: puts objects in a folder, or in none.
// None of them changes the objects themselves. Every refusal says why in
// plain words, from FolderBook.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds a folder with objects in it. Example: <c>new AddFolderCommand(new ListFolder(StableIds.NewFolderId(), FolderLists.Characters, "Exiled"), selectedIds)</c>.</summary>
public sealed class AddFolderCommand : IFolderCommand
{
    private readonly ListFolder folder;
    private readonly List<string> objectIds;

    /// <summary>Creates the command.</summary>
    /// <param name="folder">The new folder (a new ID).</param>
    /// <param name="objectIds">The objects to put in it (copied), or null for none.</param>
    public AddFolderCommand(ListFolder folder, IEnumerable<string>? objectIds = null)
    {
        ArgumentNullException.ThrowIfNull(folder);
        this.folder = folder;
        this.objectIds = new List<string>(objectIds ?? Array.Empty<string>());
    }

    /// <inheritdoc />
    public string Name => "New folder";

    /// <inheritdoc />
    public FolderBook Apply(FolderBook folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        return folders.WithFolder(folder).WithPlaced(objectIds, folder.Id);
    }
}

/// <summary>Changes a folder. Example: <c>new ChangeFolderCommand(folder with { Hidden = true }, "Hide folder")</c>.</summary>
public sealed class ChangeFolderCommand : IFolderCommand
{
    private readonly ListFolder folder;

    /// <summary>Creates the command.</summary>
    /// <param name="folder">The folder as it should be (same ID as an existing one).</param>
    /// <param name="name">The step's name, for example "Rename folder".</param>
    public ChangeFolderCommand(ListFolder folder, string name = "Change folder")
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(name);
        this.folder = folder;
        Name = name;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public FolderBook Apply(FolderBook folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        return folders.WithFolderChanged(folder);
    }
}

/// <summary>Removes a folder, never what is in it. Example: <c>new RemoveFolderCommand("fd-1")</c>.</summary>
public sealed class RemoveFolderCommand : IFolderCommand
{
    private readonly string folderId;

    /// <summary>Creates the command.</summary>
    /// <param name="folderId">The folder's ID.</param>
    public RemoveFolderCommand(string folderId)
    {
        ArgumentException.ThrowIfNullOrEmpty(folderId);
        this.folderId = folderId;
    }

    /// <inheritdoc />
    public string Name => "Remove folder";

    /// <inheritdoc />
    public FolderBook Apply(FolderBook folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        return folders.WithoutFolder(folderId);
    }
}

/// <summary>Puts objects in a folder, or in none. Example: <c>new PlaceInFolderCommand(new[] { "ch-1", "ch-2" }, "fd-1")</c>.</summary>
public sealed class PlaceInFolderCommand : IFolderCommand
{
    private readonly List<string> objectIds;
    private readonly string? folderId;

    /// <summary>Creates the command.</summary>
    /// <param name="objectIds">The objects' IDs (copied).</param>
    /// <param name="folderId">The folder, or null to take them out of their folders.</param>
    public PlaceInFolderCommand(IEnumerable<string> objectIds, string? folderId)
    {
        ArgumentNullException.ThrowIfNull(objectIds);
        this.objectIds = new List<string>(objectIds);
        this.folderId = folderId;
    }

    /// <inheritdoc />
    public string Name => folderId == null ? "Take out of folder" : "Put in folder";

    /// <inheritdoc />
    public FolderBook Apply(FolderBook folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        return folders.WithPlaced(objectIds, folderId);
    }
}
