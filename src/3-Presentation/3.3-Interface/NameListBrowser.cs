// NameListBrowser.cs (subset 3.3 Interface)
//
// WHAT: the list of the NAME LISTS, described for the common list control
// (ObjectBrowser, subset 3.5; 0.59.0): the left side of the Name lists
// window, which gives it what it needs through INameListOwner. What the
// actions change is in NameListsWindowList.cs.
//
// WHY A LIST'S NAME IS ITS ID HERE: a name list has no other one; names are
// unique (NameLibrary.cs) and maps point to lists by name too.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the list of name lists needs from its window: the folders, the actions, and the lists as they are now.</summary>
public interface INameListOwner : IListFolders, IObjectActions
{
    /// <summary>The lists as they are in the window now.</summary>
    NameLibrary Lists { get; }
}

/// <summary>Makes the list of name lists (see the file header).</summary>
public static class NameListBrowser
{
    /// <summary>The list of the Name lists window.</summary>
    /// <param name="owner">The window.</param>
    /// <param name="parts">The parts of a name list, with their words, for example "Male first names".</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(INameListOwner owner, IReadOnlyList<(NameKind Kind, string Words)> parts, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(parts);
        ObjectListKind kind = new ObjectListKind("list", () => Rows(owner.Lists, parts))
        {
            SearchHint = "Search a list or a name in it...",
            Several = true,
            HasTags = false,
            Orders = new[] { ListOrder.Made, ListOrder.NameAToZ, ListOrder.NameZToA },
            Groupings = () => new[] { new ListGrouping("Kind of names", row => PartsHeld(owner.Lists.Find(row.Id), parts)) },
            Folders = owner,
            FolderKey = FolderLists.NameLists,
            Actions = owner,
            Memory = owner.MemoryOf(FolderLists.NameLists),
            Report = report,
        };
        List<FilterChoice> choices = new List<FilterChoice>();
        foreach ((NameKind part, string words) in parts)
        {
            string shown = words.ToLower(CultureInfo.InvariantCulture);
            choices.Add(new FilterChoice(shown, row => owner.Lists.Find(row.Id)?.Names(part).Count > 0));
        }

        return new ObjectBrowser(kind, new ChoiceFilter("Holding", "any names", choices));
    }

    private static List<ObjectRow> Rows(NameLibrary lists, IReadOnlyList<(NameKind Kind, string Words)> parts)
    {
        List<ObjectRow> rows = new List<ObjectRow>();
        NameList? first = lists.DefaultList();
        foreach (NameList list in lists.Lists)
        {
            List<string> names = new List<string>();
            foreach ((NameKind part, string words) in parts)
            {
                names.AddRange(list.Names(part));
            }

            string count = names.Count + (names.Count == 1 ? " name" : " names");
            rows.Add(new ObjectRow(list.Name, list.Name, count, list == first ? "default" : "", string.Join(" ", names)));
        }

        return rows;
    }

    // One heading for each part the list has names for: it lies under each of them.
    private static IReadOnlyList<IReadOnlyList<ListStep>> PartsHeld(NameList? list, IReadOnlyList<(NameKind Kind, string Words)> parts)
    {
        List<IReadOnlyList<ListStep>> paths = new List<IReadOnlyList<ListStep>>();
        foreach ((NameKind part, string words) in parts)
        {
            if (list != null && list.Names(part).Count > 0)
            {
                paths.Add(new[] { new ListStep(words, words) });
            }
        }

        return paths;
    }
}
