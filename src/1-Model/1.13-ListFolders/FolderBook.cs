// FolderBook.cs
//
// WHAT: every folder of a map's lists (format 1.30), and which object lies
// in which folder. The rules:
//   - a folder may lie in another folder of the SAME list, never in itself
//     or in a folder inside it;
//   - an object lies in one folder at most;
//   - removing a folder moves what is in it to the folder above.
//
// PLACES OF OBJECTS THAT ARE GONE ARE KEPT, and not used: the book does not
// know the objects, only their IDs. So Ctrl+Z on "Remove 50 characters"
// brings each one back into its folder without any work here.
//
// NEVER CHANGED IN PLACE: each change gives a new book (undo keeps the old one).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.ListFolders;

/// <summary>The folders of a map's lists (see the file header). Example: <c>book.WithFolder(folder).WithPlaced(new[] { "ch-1" }, folder.Id)</c>.</summary>
public sealed class FolderBook
{
    /// <summary>A book without folders.</summary>
    public static readonly FolderBook Empty = new FolderBook(new List<ListFolder>(), new Dictionary<string, string>());

    private readonly List<ListFolder> folders;
    private readonly Dictionary<string, ListFolder> foldersById = new Dictionary<string, ListFolder>(StringComparer.Ordinal);
    private readonly Dictionary<string, string> places;  // object ID to folder ID

    /// <summary>Creates a book (the lists are copied).</summary>
    /// <param name="folders">The folders, in the order they were made.</param>
    /// <param name="places">Which object (its ID) lies in which folder (its ID).</param>
    /// <exception cref="ArgumentException">When a rule is broken (<see cref="FindProblems"/>).</exception>
    public FolderBook(IEnumerable<ListFolder> folders, IEnumerable<KeyValuePair<string, string>> places)
    {
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(places);
        this.folders = new List<ListFolder>(folders);
        List<string> problems = FindProblems(this.folders);
        if (problems.Count > 0)
        {
            throw new ArgumentException(problems[0]);
        }

        foreach (ListFolder folder in this.folders)
        {
            foldersById.Add(folder.Id, folder);
        }

        this.places = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> place in places)
        {
            if (!foldersById.ContainsKey(place.Value))
            {
                throw new ArgumentException("There is no folder '" + place.Value + "'.");
            }

            this.places[place.Key] = place.Value;
        }
    }

    /// <summary>Every folder, in the order they were made.</summary>
    public IReadOnlyList<ListFolder> Folders
    {
        get { return folders; }
    }

    /// <summary>Which object lies in which folder (IDs); objects that no longer exist may be in it.</summary>
    public IReadOnlyDictionary<string, string> Places
    {
        get { return places; }
    }

    /// <summary>What is wrong with a list of folders, in plain words (an empty list when nothing is).</summary>
    /// <param name="folders">The folders.</param>
    /// <returns>The problems.</returns>
    public static List<string> FindProblems(IReadOnlyList<ListFolder> folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        List<string> problems = new List<string>();
        Dictionary<string, ListFolder> byId = new Dictionary<string, ListFolder>(StringComparer.Ordinal);
        foreach (ListFolder folder in folders)
        {
            if (!byId.TryAdd(folder.Id, folder))
            {
                problems.Add("Two folders have the ID '" + folder.Id + "'.");
            }
        }

        foreach (ListFolder folder in folders)
        {
            if (folder.ParentId == null)
            {
                continue;
            }

            if (!byId.TryGetValue(folder.ParentId, out ListFolder? parent))
            {
                problems.Add("The folder '" + folder.ShownName + "' lies in a folder '" + folder.ParentId + "' that does not exist.");
            }
            else if (parent.ListKey != folder.ListKey)
            {
                problems.Add("The folder '" + folder.ShownName + "' lies in a folder of another list.");
            }
            else if (LiesInItself(folder, byId))
            {
                problems.Add("The folder '" + folder.ShownName + "' would lie in itself.");
            }
        }

        return problems;
    }

    /// <summary>The folder with an ID, or null.</summary>
    /// <param name="folderId">The ID, or null.</param>
    /// <returns>The folder, or null when there is none.</returns>
    public ListFolder? Find(string? folderId)
    {
        return folderId != null && foldersById.TryGetValue(folderId, out ListFolder? folder) ? folder : null;
    }

    /// <summary>The folders of one list, in the order they were made.</summary>
    /// <param name="listKey">The list (<see cref="FolderLists"/>).</param>
    /// <returns>A new list.</returns>
    public List<ListFolder> FoldersOf(string listKey)
    {
        return folders.FindAll(folder => folder.ListKey == listKey);
    }

    /// <summary>The ID of the folder an object lies in, or null for none.</summary>
    /// <param name="objectId">The object's ID.</param>
    /// <returns>The folder's ID, or null.</returns>
    public string? PlaceOf(string objectId)
    {
        ArgumentNullException.ThrowIfNull(objectId);
        return places.TryGetValue(objectId, out string? folderId) ? folderId : null;
    }

    /// <summary>The book with one more folder.</summary>
    /// <param name="folder">The new folder.</param>
    /// <returns>A new book.</returns>
    /// <exception cref="ArgumentException">When a rule is broken.</exception>
    public FolderBook WithFolder(ListFolder folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        List<ListFolder> changed = new List<ListFolder>(folders);
        changed.Add(folder);
        return new FolderBook(changed, places);
    }

    /// <summary>The book with one folder replaced (another name, another folder above it, hidden or not).</summary>
    /// <param name="folder">The folder as it should be (same ID and list as an existing one).</param>
    /// <returns>A new book, or this one when nothing differs.</returns>
    /// <exception cref="ArgumentException">When there is no such folder or a rule is broken.</exception>
    public FolderBook WithFolderChanged(ListFolder folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ListFolder? old = Find(folder.Id);
        if (old == null)
        {
            throw new ArgumentException("This folder no longer exists.");
        }

        if (old == folder)
        {
            return this;
        }

        return new FolderBook(folders.ConvertAll(one => one.Id == folder.Id ? folder : one), places);
    }

    /// <summary>The book without one folder; the folders and objects in it move to the folder above, or to none.</summary>
    /// <param name="folderId">The folder's ID.</param>
    /// <returns>A new book.</returns>
    /// <exception cref="ArgumentException">When there is no such folder.</exception>
    public FolderBook WithoutFolder(string folderId)
    {
        ListFolder? removed = Find(folderId);
        if (removed == null)
        {
            throw new ArgumentException("This folder no longer exists.");
        }

        List<ListFolder> kept = new List<ListFolder>();
        foreach (ListFolder folder in folders)
        {
            if (folder.Id != folderId)
            {
                kept.Add(folder.ParentId == folderId ? folder with { ParentId = removed.ParentId } : folder);
            }
        }

        Dictionary<string, string> moved = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> place in places)
        {
            string? now = place.Value == folderId ? removed.ParentId : place.Value;
            if (now != null)
            {
                moved.Add(place.Key, now);
            }
        }

        return new FolderBook(kept, moved);
    }

    /// <summary>The book with some objects put in a folder (they leave the one they were in).</summary>
    /// <param name="objectIds">The objects' IDs.</param>
    /// <param name="folderId">The folder, or null to put them in none.</param>
    /// <returns>A new book, or this one when nothing differs.</returns>
    /// <exception cref="ArgumentException">When there is no such folder.</exception>
    public FolderBook WithPlaced(IEnumerable<string> objectIds, string? folderId)
    {
        ArgumentNullException.ThrowIfNull(objectIds);
        Dictionary<string, string> changed = new Dictionary<string, string>(places, StringComparer.Ordinal);
        bool any = false;
        foreach (string objectId in objectIds)
        {
            if (PlaceOf(objectId) == folderId)
            {
                continue;
            }

            any = true;
            if (folderId == null)
            {
                changed.Remove(objectId);
            }
            else
            {
                changed[objectId] = folderId;
            }
        }

        return any ? new FolderBook(folders, changed) : this;
    }

    // True when going up from a folder comes back to it. Stops at a missing
    // folder (another problem) and after as many steps as there are folders
    // (a circle further up, reported for the folders that form it).
    private static bool LiesInItself(ListFolder folder, Dictionary<string, ListFolder> byId)
    {
        ListFolder at = folder;
        for (int step = 0; step < byId.Count; step++)
        {
            if (at.ParentId == null || !byId.TryGetValue(at.ParentId, out ListFolder? above))
            {
                return false;
            }

            if (above.Id == folder.Id)
            {
                return true;
            }

            at = above;
        }

        return false;
    }
}
