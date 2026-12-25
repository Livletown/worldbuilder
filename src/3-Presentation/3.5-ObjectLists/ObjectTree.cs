// ObjectTree.cs (subset 3.5 Object lists)
//
// WHAT: turns the rows of a list into the lines shown: headings (folders,
// or automatic groups) with their rows indented under them, like a bullet
// list with sub-points:
//   ▾ France (3)
//       ▸ Exiled nobles (2)          (folded: its rows are not shown)
//       Philippe
//   Robert                           (in no group: at the bottom)
// The rules:
//   - there can be two groupings, one inside the other ("My folders, then
//     by lineage");
//   - a row lying in several groups (two tags) is shown in each, but
//     counted once in the headings above;
//   - headings are sorted by their number (ListStep.SortNumber) or by name, and come before the rows of the same place;
//   - the user's own folders are shown even when empty (not while a search
//     or a filter is on), so that objects can be put in them.
//
// WHY A FLAT LIST OF LINES instead of a tree control: the list builds only
// the lines on screen (thousands of objects stay quick), and selecting
// ranges works as in any list.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>One line of a list: a heading, or an object (see the file header).</summary>
public sealed class ListEntry
{
    internal ListEntry(string key, int depth, ObjectRow? row, string name, ListFolder? folder)
    {
        Key = key;
        Depth = depth;
        Row = row;
        Name = name;
        Folder = folder;
    }

    /// <summary>What makes the line unique in its list.</summary>
    public string Key { get; }

    /// <summary>How deep it lies: 0 at the edge, 1 under one heading...</summary>
    public int Depth { get; }

    /// <summary>The object, or null for a heading.</summary>
    public ObjectRow? Row { get; }

    /// <summary>A heading's name ("" for an object).</summary>
    public string Name { get; }

    /// <summary>The folder a heading stands for, or null for an automatic group or an object.</summary>
    public ListFolder? Folder { get; }

    /// <summary>True for a heading whose lines are not shown.</summary>
    public bool IsFolded { get; internal set; }

    /// <summary>For a heading: the IDs of every object under it, at any depth, each once.</summary>
    public IReadOnlyCollection<string> IdsInside
    {
        get { return Inside; }
    }

    internal HashSet<string> Inside { get; } = new HashSet<string>(StringComparer.Ordinal);
}

/// <summary>Builds the lines of a list (see the file header).</summary>
public sealed class ObjectTree
{
    private readonly ListGrouping? second;
    private readonly HashSet<string> folded;
    private readonly Heading top = new Heading(new ListEntry("", -1, null, "", null));

    private ObjectTree(ListGrouping? second, HashSet<string> folded)
    {
        this.second = second;
        this.folded = folded;
    }

    /// <summary>Builds the lines, from the top of the list to the bottom.</summary>
    /// <param name="rows">The rows to show, already searched and sorted.</param>
    /// <param name="first">The first grouping, or null for none.</param>
    /// <param name="second">The grouping inside it, or null for none.</param>
    /// <param name="folded">The keys of the folded headings.</param>
    /// <param name="alwaysShown">Folders shown even when empty.</param>
    /// <param name="book">The folders, to know the place of each; used with the grouping made by <see cref="ByFolder"/>.</param>
    /// <returns>The lines.</returns>
    public static List<ListEntry> Build(IReadOnlyList<ObjectRow> rows, ListGrouping? first, ListGrouping? second, HashSet<string> folded,
        IReadOnlyList<ListFolder> alwaysShown, FolderBook book)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(folded);
        ArgumentNullException.ThrowIfNull(alwaysShown);
        ArgumentNullException.ThrowIfNull(book);
        ObjectTree tree = new ObjectTree(second, folded);
        foreach (ListFolder folder in alwaysShown)
        {
            HeadingFor(tree.top, StepsTo(book, folder.Id), book, null);
        }

        foreach (ObjectRow row in rows)
        {
            tree.Add(row, first, book);
        }

        List<ListEntry> lines = new List<ListEntry>();
        tree.Flatten(tree.top, lines);
        return lines;
    }

    /// <summary>The grouping by the user's own folders.</summary>
    /// <param name="book">The folders.</param>
    /// <param name="listKey">The list they belong to.</param>
    /// <returns>The grouping.</returns>
    public static ListGrouping ByFolder(FolderBook book, string listKey)
    {
        ArgumentNullException.ThrowIfNull(book);
        return new ListGrouping(ObjectListKind.MyFolders, row =>
        {
            string? folderId = book.PlaceOf(row.Id);
            return book.Find(folderId)?.ListKey == listKey ? new[] { StepsTo(book, folderId!) } : Array.Empty<IReadOnlyList<ListStep>>();
        });
    }

    /// <summary>The grouping by tag: a row stands under each of its tags.</summary>
    /// <returns>The grouping.</returns>
    public static ListGrouping ByTag()
    {
        return new ListGrouping("Tag", row =>
        {
            List<IReadOnlyList<ListStep>> paths = new List<IReadOnlyList<ListStep>>();
            foreach (string tag in row.Tags)
            {
                paths.Add(new[] { new ListStep(tag.ToLowerInvariant(), tag) });  // "Exiled" and "exiled" are one tag
            }

            return paths;
        });
    }

    // The folders from the outermost down to this one.
    private static List<ListStep> StepsTo(FolderBook book, string folderId)
    {
        List<ListStep> steps = new List<ListStep>();
        for (ListFolder? folder = book.Find(folderId); folder != null; folder = book.Find(folder.ParentId))
        {
            steps.Insert(0, new ListStep(folder.Id, folder.ShownName));
        }

        return steps;
    }

    // Puts a row under each of its headings, for the first grouping then the second.
    private void Add(ObjectRow row, ListGrouping? first, FolderBook book)
    {
        foreach (Heading outer in HeadingsFor(top, first, row, book))
        {
            foreach (Heading inner in HeadingsFor(outer, second, row, book))
            {
                inner.Rows.Add(row);
            }
        }
    }

    // The headings a row lies under, starting from another one; that one itself when the row is in no group.
    private List<Heading> HeadingsFor(Heading from, ListGrouping? grouping, ObjectRow row, FolderBook book)
    {
        List<Heading> found = new List<Heading>();
        if (grouping != null)
        {
            foreach (IReadOnlyList<ListStep> path in grouping.PathsOf(row))
            {
                Heading heading = HeadingFor(from, path, book, row.Id);
                if (!found.Contains(heading))
                {
                    found.Add(heading);
                }
            }
        }

        if (found.Count == 0)
        {
            found.Add(from);
        }

        return found;
    }

    // Goes down a path, making the headings that do not exist yet.
    // "rowId" is counted in each heading passed (null: nothing to count).
    private static Heading HeadingFor(Heading from, IReadOnlyList<ListStep> path, FolderBook book, string? rowId)
    {
        Heading at = from;
        foreach (ListStep step in path)
        {
            if (!at.Below.TryGetValue(step.Key, out Heading? next))
            {
                string key = at.Entry.Key + "/" + step.Key;
                next = new Heading(new ListEntry(key, at.Entry.Depth + 1, null, step.Name, book.Find(step.Key))) { SortNumber = step.SortNumber };
                at.Below.Add(step.Key, next);
            }

            at = next;
            if (rowId != null)
            {
                at.Entry.Inside.Add(rowId);
            }
        }

        return at;
    }

    // Writes the lines under a heading: smaller headings by name, then the rows.
    private void Flatten(Heading heading, List<ListEntry> lines)
    {
        List<Heading> below = new List<Heading>(heading.Below.Values);
        below.Sort((a, b) =>
        {
            int byNumber = Nullable.Compare(a.SortNumber, b.SortNumber);
            if (byNumber != 0)
            {
                return byNumber;
            }

            int byName = ObjectListing.CompareNames(a.Entry.Name, b.Entry.Name);
            return byName != 0 ? byName : string.CompareOrdinal(a.Entry.Key, b.Entry.Key);
        });
        foreach (Heading smaller in below)
        {
            lines.Add(smaller.Entry);
            smaller.Entry.IsFolded = folded.Contains(smaller.Entry.Key);
            if (!smaller.Entry.IsFolded)
            {
                Flatten(smaller, lines);
            }
        }

        foreach (ObjectRow row in heading.Rows)
        {
            lines.Add(new ListEntry(heading.Entry.Key + "/:" + row.Id, heading.Entry.Depth + 1, row, "", null));
        }
    }

    // A heading while the list is built: its line, the headings and the rows right under it.
    private sealed class Heading
    {
        public Heading(ListEntry entry)
        {
            Entry = entry;
        }

        public ListEntry Entry { get; }

        public double? SortNumber { get; init; }

        public Dictionary<string, Heading> Below { get; } = new Dictionary<string, Heading>(StringComparer.Ordinal);

        public List<ObjectRow> Rows { get; } = new List<ObjectRow>();
    }
}
