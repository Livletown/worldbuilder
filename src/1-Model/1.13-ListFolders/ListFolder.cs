// ListFolder.cs
//
// WHAT: one folder of a list of objects (format 1.30), for example "Exiled
// nobles" in the list of characters. It may lie in another folder of the
// same list, at any depth. Which objects are in it is in FolderBook.cs.
//
// WHY A RECORD WITH "init" PROPERTIES: a folder is never changed in place
// (undo keeps the old one); "with" makes a changed copy.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.ListFolders;

/// <summary>
/// One folder of a list (see the file header).
/// Example: <c>new ListFolder("fd-2", FolderLists.Characters, "Exiled nobles") { ParentId = "fd-1" }</c>.
/// </summary>
public sealed record ListFolder
{
    private readonly string name = "";

    /// <summary>Creates a folder that lies in no other one; set the other fields with an initializer.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewFolderId ("fd-...").</param>
    /// <param name="listKey">The list it belongs to (<see cref="FolderLists"/>).</param>
    /// <param name="name">The name; may be empty.</param>
    /// <exception cref="ArgumentException">When the ID or the list is empty.</exception>
    public ListFolder(string id, string listKey, string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(listKey);
        Id = id;
        ListKey = listKey;
        Name = name;
    }

    /// <summary>The folder's unique ID ("fd-...").</summary>
    public string Id { get; }

    /// <summary>The list it belongs to; it never changes.</summary>
    public string ListKey { get; }

    /// <summary>The name ("" when none was given).</summary>
    public string Name
    {
        get
        {
            return name;
        }

        init
        {
            ArgumentNullException.ThrowIfNull(value);
            name = value.Trim();
        }
    }

    /// <summary>The folder it lies in, or null for none.</summary>
    public string? ParentId { get; init; }

    /// <summary>True when the folder, and all that is in it, is left out of the list.</summary>
    public bool Hidden { get; init; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The name to show: the name, or "(a folder without a name)".</summary>
    public string ShownName
    {
        get { return Name.Length > 0 ? Name : "(a folder without a name)"; }
    }
}
