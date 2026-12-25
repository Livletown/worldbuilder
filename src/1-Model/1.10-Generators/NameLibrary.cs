// NameLibrary.cs
//
// WHAT: all the name lists of this computer, plus a few settings (spec 5.1
// and 5.3):
//   - DefaultListName: the list used when no culture value or lineage
//     names one ("" = the first list);
//   - ParentSharePercent and GrandparentSharePercent: how often a child is
//     named after a parent, and how often after a grandparent, for example
//     10 (%) and 20 (%); the other children get a name from a list.
// The app keeps one library in its own settings file (subset 4.3), so the
// lists are there for every map on this computer; export and import give
// them to friends or another computer.
//
// WHY LIST NAMES ARE UNIQUE: maps point to lists by name, so two lists
// with the same name would make "which list?" impossible to answer. Names
// are compared exactly as typed, but "Runian" and "runian" are refused as
// a pair too (OrdinalIgnoreCase), since a user would not tell them apart.
//
// IMPORT KEEPS BOTH (inferred, as the spec does for characters): a list
// whose name is already used comes in as "Runian names (2)", so nothing
// the user had is replaced without asking.
//
// WHY 10 AND 20 AT FIRST: until 0.51.0 there was ONE share, 30 %, spread
// evenly over the father and the two grandfathers of a boy (the mother and
// the two grandmothers of a girl), so 10 % parent and 20 % grandparent give
// the same shares as before when the grandparents are known. SplitOldShare
// does this for any old share.
//
// WHY THE TWO SHARES TOGETHER NEVER PASS 100 %: each child gets one name, so
// "80 % after a parent and 50 % after a grandparent" cannot both be true.
//
// FOLDERS (0.59.0): the user's folders in the Name lists window, a FolderBook
// (subset 1.13) as for the lists of a map. A list has no ID, so its NAME
// says which folder it lies in: renaming moves the place, removing drops it.
//
// A library is never changed: "With..." methods return a changed copy.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Model.Generators;

/// <summary>
/// The name lists of this computer and the naming settings (see the file header).
/// Example: <c>NameLibrary.Empty.WithList(NameList.Empty("Runian names"))</c>.
/// </summary>
public sealed class NameLibrary
{
    /// <summary>The share of children named after a parent before the user sets one (see the file header).</summary>
    public const int DefaultParentShare = 10;

    /// <summary>The share of children named after a grandparent before the user sets one.</summary>
    public const int DefaultGrandparentShare = 20;

    private NameLibrary(IReadOnlyList<NameList> lists, string defaultListName, int parentShare, int grandparentShare, FolderBook folders)
    {
        Lists = lists;
        DefaultListName = defaultListName;
        ParentSharePercent = parentShare;
        GrandparentSharePercent = grandparentShare;
        Folders = folders;
    }

    /// <summary>A library without lists (what a new computer starts with).</summary>
    public static NameLibrary Empty { get; } = new NameLibrary(new List<NameList>(), "", DefaultParentShare, DefaultGrandparentShare, FolderBook.Empty);

    /// <summary>The lists, in the order the user sees them.</summary>
    public IReadOnlyList<NameList> Lists { get; }

    /// <summary>The name of the default list, or "" for "the first list".</summary>
    public string DefaultListName { get; }

    /// <summary>How often (0 to 100 %) a child is named after a parent.</summary>
    public int ParentSharePercent { get; }

    /// <summary>How often (0 to 100 %) a child is named after a grandparent; with ParentSharePercent, 100 % at most.</summary>
    public int GrandparentSharePercent { get; }

    /// <summary>The user's folders of lists (see the file header).</summary>
    public FolderBook Folders { get; }

    /// <summary>Finds a list by its name.</summary>
    /// <param name="name">The name, for example "Runian names" (null or "" finds nothing).</param>
    /// <returns>The list, or null when there is none of that name.</returns>
    public NameList? Find(string? name)
    {
        string wanted = (name ?? "").Trim();
        foreach (NameList list in Lists)
        {
            if (string.Equals(list.Name, wanted, StringComparison.OrdinalIgnoreCase))
            {
                return list;
            }
        }

        return null;
    }

    /// <summary>The default list: the one named DefaultListName, else the first list.</summary>
    /// <returns>The list, or null when the library has no list.</returns>
    public NameList? DefaultList()
    {
        NameList? chosen = Find(DefaultListName);
        if (chosen != null)
        {
            return chosen;
        }

        return Lists.Count > 0 ? Lists[0] : null;
    }

    /// <summary>The names of all lists, in order (for the windows' drop-down lists).</summary>
    /// <returns>A new list of names.</returns>
    public List<string> ListNames()
    {
        List<string> names = new List<string>();
        foreach (NameList list in Lists)
        {
            names.Add(list.Name);
        }

        return names;
    }

    /// <summary>A copy with a list added at the end, or put in place of the list of the same name.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The changed copy.</returns>
    public NameLibrary WithList(NameList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        List<NameList> copy = new List<NameList>(Lists);
        int index = copy.FindIndex(other => string.Equals(other.Name, list.Name, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
        {
            copy[index] = list;
        }
        else
        {
            copy.Add(list);
        }

        return new NameLibrary(copy, DefaultListName, ParentSharePercent, GrandparentSharePercent, Folders);
    }

    /// <summary>A copy without one list (the default goes back to "the first list" if it was this one).</summary>
    /// <param name="name">The list's name.</param>
    /// <returns>The changed copy (the same content when there is no such list).</returns>
    public NameLibrary WithoutList(string name)
    {
        List<NameList> copy = new List<NameList>(Lists);
        copy.RemoveAll(list => string.Equals(list.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        bool wasDefault = string.Equals(DefaultListName, name.Trim(), StringComparison.OrdinalIgnoreCase);
        return new NameLibrary(copy, wasDefault ? "" : DefaultListName, ParentSharePercent, GrandparentSharePercent, Moved(name, null));
    }

    /// <summary>A copy where one list has a new name (the default follows it).</summary>
    /// <param name="oldName">The list's current name.</param>
    /// <param name="newName">The new name.</param>
    /// <returns>The changed copy, or null when the new name is empty or used by another list.</returns>
    public NameLibrary? WithListRenamed(string oldName, string newName)
    {
        NameList? list = Find(oldName);
        NameList? other = Find(newName);
        if (list == null || newName.Trim().Length == 0 || (other != null && other != list))
        {
            return null;
        }

        List<NameList> copy = new List<NameList>(Lists);
        copy[copy.IndexOf(list)] = list.Renamed(newName);
        bool wasDefault = string.Equals(DefaultListName, list.Name, StringComparison.OrdinalIgnoreCase);
        return new NameLibrary(copy, wasDefault ? newName.Trim() : DefaultListName, ParentSharePercent, GrandparentSharePercent, Moved(list.Name, newName));
    }

    /// <summary>A copy with another default list.</summary>
    /// <param name="name">The list's name, or "" for "the first list".</param>
    /// <returns>The changed copy.</returns>
    public NameLibrary WithDefaultList(string name)
    {
        return new NameLibrary(Lists, (name ?? "").Trim(), ParentSharePercent, GrandparentSharePercent, Folders);
    }

    /// <summary>A copy with other shares of children named after a parent and after a grandparent.</summary>
    /// <param name="parentPercent">The parents' share; below 0 counts as 0, above 100 as 100.</param>
    /// <param name="grandparentPercent">The grandparents' share; brought down when both together pass 100.</param>
    /// <returns>The changed copy. Example: 80 and 50 become 80 and 20.</returns>
    public NameLibrary WithNameShares(int parentPercent, int grandparentPercent)
    {
        int parent = Math.Clamp(parentPercent, 0, 100);
        int grandparent = Math.Clamp(grandparentPercent, 0, 100 - parent);
        return new NameLibrary(Lists, DefaultListName, parent, grandparent, Folders);
    }

    /// <summary>A copy with other folders.</summary>
    /// <param name="folders">The folders; the places in them are list names.</param>
    /// <returns>The changed copy.</returns>
    public NameLibrary WithFolders(FolderBook folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        return new NameLibrary(Lists, DefaultListName, ParentSharePercent, GrandparentSharePercent, folders);
    }

    /// <summary>A copy with a list put back at a place in the order ("undo" of a removal).</summary>
    /// <param name="list">The list; its name must be free.</param>
    /// <param name="index">Its place, from 0; past the end, it comes last.</param>
    /// <returns>The changed copy (this one when the name is used again).</returns>
    public NameLibrary WithListAt(NameList list, int index)
    {
        ArgumentNullException.ThrowIfNull(list);
        if (Find(list.Name) != null)
        {
            return this;
        }

        List<NameList> copy = new List<NameList>(Lists);
        copy.Insert(Math.Clamp(index, 0, copy.Count), list);
        return new NameLibrary(copy, DefaultListName, ParentSharePercent, GrandparentSharePercent, Folders);
    }

    // The folders with a list's place given to its new name, or dropped (null).
    private FolderBook Moved(string oldName, string? newName)
    {
        string old = Find(oldName)?.Name ?? oldName;
        string? folderId = Folders.PlaceOf(old);
        FolderBook without = Folders.WithPlaced(new[] { old }, null);
        return newName == null ? without : without.WithPlaced(new[] { newName.Trim() }, folderId);
    }

    /// <summary>Splits the single share of versions before 0.52.0 into two (one third parent, the rest grandparent; see the file header).</summary>
    /// <param name="ancestorPercent">The old share, 0 to 100 (outside values are brought back in).</param>
    /// <returns>The two shares. Example: 30 gives 10 and 20.</returns>
    public static (int Parent, int Grandparent) SplitOldShare(int ancestorPercent)
    {
        int whole = Math.Clamp(ancestorPercent, 0, 100);
        int parent = (whole + 1) / 3;  // one third, rounded to the nearest whole number
        return (parent, whole - parent);
    }

    /// <summary>
    /// A copy with imported lists added at the end. A list whose name is
    /// taken comes in under a free name such as "Runian names (2)" (see the file header).
    /// </summary>
    /// <param name="imported">The lists read from an exported file.</param>
    /// <returns>The changed copy.</returns>
    public NameLibrary WithImported(IEnumerable<NameList> imported)
    {
        ArgumentNullException.ThrowIfNull(imported);
        NameLibrary result = this;
        foreach (NameList list in imported)
        {
            result = result.WithList(list.Renamed(result.FreeName(list.Name)));
        }

        return result;
    }

    /// <summary>The name itself when no list uses it, else the name with " (2)", " (3)"... added.</summary>
    /// <param name="wanted">The name wanted, for example "Runian names".</param>
    /// <returns>A name no list uses.</returns>
    public string FreeName(string wanted)
    {
        string name = wanted.Trim();
        int number = 2;
        string candidate = name;
        while (Find(candidate) != null)
        {
            candidate = name + " (" + number + ")";
            number++;
        }

        return candidate;
    }

    /// <summary>Builds a library from its parts (used when reading the settings file).</summary>
    /// <param name="lists">The lists; a later list whose name is taken is renamed (see FreeName).</param>
    /// <param name="defaultListName">The default list's name, or "".</param>
    /// <param name="parentShare">The share of children named after a parent (see WithNameShares).</param>
    /// <param name="grandparentShare">The share of children named after a grandparent.</param>
    /// <returns>The library.</returns>
    public static NameLibrary From(IEnumerable<NameList> lists, string defaultListName, int parentShare, int grandparentShare)
    {
        NameLibrary library = Empty.WithImported(lists);
        return library.WithDefaultList(defaultListName).WithNameShares(parentShare, grandparentShare);
    }
}
