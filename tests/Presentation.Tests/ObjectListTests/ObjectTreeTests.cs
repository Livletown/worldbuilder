// ObjectTreeTests.cs
//
// WHAT: the plain rules of the common list (subset 3.5), without a window:
// search, order, and the headings and rows made from groupings and folders.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Presentation.ObjectLists;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ObjectListTests;

public sealed class ObjectTreeTests
{
    private static readonly HashSet<string> NothingFolded = new HashSet<string>();

    private static ObjectRow Row(string name, params string[] tags)
    {
        return new ObjectRow(name.ToLowerInvariant(), name, "", "", "") { Tags = tags };
    }

    // The lines as text: "▾France (2)", "  Philippe".
    private static string[] Lines(IEnumerable<ListEntry> entries)
    {
        return entries.Select(entry => new string(' ', entry.Depth * 2)
            + (entry.Row != null ? entry.Row.Name : (entry.IsFolded ? "▸" : "▾") + entry.Name + " (" + entry.IdsInside.Count + ")")).ToArray();
    }

    private static FolderBook Folders()
    {
        ListFolder france = new ListFolder("fd-1", "characters", "France");
        ListFolder exiled = new ListFolder("fd-2", "characters", "Exiled") { ParentId = "fd-1" };
        ListFolder empty = new ListFolder("fd-3", "characters", "Empty");
        return new FolderBook(new[] { france, exiled, empty }, new Dictionary<string, string> { ["philippe"] = "fd-1", ["hugh"] = "fd-2" });
    }

    [Fact]
    public void Folders_are_indented_and_ungrouped_rows_come_last()
    {
        FolderBook book = Folders();
        ObjectRow[] rows = { Row("Hugh"), Row("Philippe"), Row("Robert") };
        ListGrouping byFolder = ObjectTree.ByFolder(book, "characters");
        Assert.Equal(
            new[] { "▾Empty (0)", "▾France (2)", "  ▾Exiled (1)", "    Hugh", "  Philippe", "Robert" },
            Lines(ObjectTree.Build(rows, byFolder, null, NothingFolded, book.Folders, book)));

        // Without the always shown folders, an empty one is left out; a folded one keeps its count.
        List<ListEntry> all = ObjectTree.Build(rows, byFolder, null, NothingFolded, Array.Empty<ListFolder>(), book);
        HashSet<string> folded = new HashSet<string> { all[0].Key };
        Assert.Equal(new[] { "▸France (2)", "Robert" }, Lines(ObjectTree.Build(rows, byFolder, null, folded, Array.Empty<ListFolder>(), book)));
    }

    [Fact]
    public void A_row_with_two_tags_stands_under_both_and_two_groupings_nest()
    {
        FolderBook book = Folders();
        ObjectRow[] rows = { Row("Hugh", "old", "Poor"), Row("Philippe", "poor"), Row("Robert") };
        Assert.Equal(
            new[] { "▾old (1)", "  Hugh", "▾Poor (2)", "  Hugh", "  Philippe", "Robert" },
            Lines(ObjectTree.Build(rows, ObjectTree.ByTag(), null, NothingFolded, Array.Empty<ListFolder>(), book)));
        Assert.Equal(
            new[] { "▾old (1)", "  ▾France (1)", "    ▾Exiled (1)", "      Hugh", "▾Poor (2)", "  ▾France (2)", "    ▾Exiled (1)", "      Hugh", "    Philippe", "Robert" },
            Lines(ObjectTree.Build(rows, ObjectTree.ByTag(), ObjectTree.ByFolder(book, "characters"), NothingFolded, Array.Empty<ListFolder>(), book)));
    }

    [Fact]
    public void The_search_finds_every_word_without_accents_or_capitals()
    {
        ObjectRow[] rows =
        {
            new ObjectRow("1", "Éloïse", "1032 – 1080", "", "Nun") { Tags = new[] { "Exiled" }, LargerName = "Brittany" },
            new ObjectRow("2", "Robert", "", "", ""),
        };
        Assert.Equal("1", Assert.Single(ObjectListing.Matching(rows, "eloise 1032")).Id);
        Assert.Equal("1", Assert.Single(ObjectListing.Matching(rows, "exiled brittany nun")).Id);
        Assert.Empty(ObjectListing.Matching(rows, "eloise robert"));
        Assert.Equal(2, ObjectListing.Matching(rows, "  ").Count);
    }

    [Fact]
    public void Orders_keep_favourites_first_and_unknown_dates_last()
    {
        ObjectRow[] rows =
        {
            Row("County 10") with { Date = 5 }, Row("County 2"), Row("Alba") with { Date = 9 }, Row("Zoe") with { Favourite = true, Date = 20 },
        };
        Assert.Equal(new[] { "Zoe", "Alba", "County 2", "County 10" }, ObjectListing.Sorted(rows, ListOrder.NameAToZ).Select(row => row.Name));
        Assert.Equal(new[] { "Zoe", "County 10", "Alba", "County 2" }, ObjectListing.Sorted(rows, ListOrder.ByDate("Birth")).Select(row => row.Name));
        Assert.Equal(new[] { "Zoe", "County 10", "County 2", "Alba" }, ObjectListing.Sorted(rows, ListOrder.Made).Select(row => row.Name));
    }
}
