// NameLibrary.cs
//
// WHAT: all the name lists of this computer, plus two settings (spec 5.1
// and 5.3):
//   - DefaultListName: the list used when no culture value or lineage
//     names one ("" = the first list);
//   - AncestorSharePercent: how often a child is named after a parent or
//     grandparent, for example 30 (%).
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
// A library is never changed: "With..." methods return a changed copy.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Generators;

/// <summary>
/// The name lists of this computer and the two naming settings (see the file header).
/// Example: <c>NameLibrary.Empty.WithList(NameList.Empty("Runian names"))</c>.
/// </summary>
public sealed class NameLibrary
{
    /// <summary>The share used before the user sets one (the spec's example).</summary>
    public const int DefaultAncestorShare = 30;

    private NameLibrary(IReadOnlyList<NameList> lists, string defaultListName, int ancestorShare)
    {
        Lists = lists;
        DefaultListName = defaultListName;
        AncestorSharePercent = ancestorShare;
    }

    /// <summary>A library without lists (what a new computer starts with).</summary>
    public static NameLibrary Empty { get; } = new NameLibrary(new List<NameList>(), "", DefaultAncestorShare);

    /// <summary>The lists, in the order the user sees them.</summary>
    public IReadOnlyList<NameList> Lists { get; }

    /// <summary>The name of the default list, or "" for "the first list".</summary>
    public string DefaultListName { get; }

    /// <summary>How often (0 to 100 %) a child is named after a parent or grandparent.</summary>
    public int AncestorSharePercent { get; }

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

        return new NameLibrary(copy, DefaultListName, AncestorSharePercent);
    }

    /// <summary>A copy without one list (the default goes back to "the first list" if it was this one).</summary>
    /// <param name="name">The list's name.</param>
    /// <returns>The changed copy (the same content when there is no such list).</returns>
    public NameLibrary WithoutList(string name)
    {
        List<NameList> copy = new List<NameList>(Lists);
        copy.RemoveAll(list => string.Equals(list.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        bool wasDefault = string.Equals(DefaultListName, name.Trim(), StringComparison.OrdinalIgnoreCase);
        return new NameLibrary(copy, wasDefault ? "" : DefaultListName, AncestorSharePercent);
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
        return new NameLibrary(copy, wasDefault ? newName.Trim() : DefaultListName, AncestorSharePercent);
    }

    /// <summary>A copy with another default list.</summary>
    /// <param name="name">The list's name, or "" for "the first list".</param>
    /// <returns>The changed copy.</returns>
    public NameLibrary WithDefaultList(string name)
    {
        return new NameLibrary(Lists, (name ?? "").Trim(), AncestorSharePercent);
    }

    /// <summary>A copy with another share of children named after an ancestor.</summary>
    /// <param name="percent">The share; below 0 counts as 0, above 100 as 100.</param>
    /// <returns>The changed copy.</returns>
    public NameLibrary WithAncestorShare(int percent)
    {
        return new NameLibrary(Lists, DefaultListName, Math.Clamp(percent, 0, 100));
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
    /// <param name="ancestorSharePercent">The share, 0 to 100 (outside values are brought back in).</param>
    /// <returns>The library.</returns>
    public static NameLibrary From(IEnumerable<NameList> lists, string defaultListName, int ancestorSharePercent)
    {
        NameLibrary library = Empty.WithImported(lists);
        return library.WithDefaultList(defaultListName).WithAncestorShare(ancestorSharePercent);
    }
}
