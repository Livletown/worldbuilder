// NameListTests.cs
//
// WHAT: name lists and the library of this computer (subset 1.10): names
// are trimmed and blank lines dropped (a name typed twice stays twice);
// list names are unique (case ignored), renaming moves the default along,
// removing the default falls back to the first list, an import keeps both
// lists ("Runian names (2)"), the share stays from 0 to 100.

using System;
using Worldbuilder.Model.Generators;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class NameListTests
{
    [Fact]
    public void Names_are_cleaned_and_kept_in_the_order_typed()
    {
        NameList list = NameList.Empty("  Runian names ").With(NameKind.MaleFirstName, new[] { " Aldric", "", "Edwin ", "Aldric" });
        Assert.Equal("Runian names", list.Name);
        Assert.Equal(new[] { "Aldric", "Edwin", "Aldric" }, list.Names(NameKind.MaleFirstName));
        Assert.Empty(list.Names(NameKind.ProvinceName));
        Assert.Equal(new[] { "Ada", "Bea" }, NameList.FromLines("Ada\r\n\r\n  Bea  \n"));
        Assert.Equal("Ada\nBea", NameList.ToLines(new[] { "Ada", "Bea" }));
        Assert.Throws<ArgumentException>(() => NameList.Empty("  "));
    }

    [Fact]
    public void The_library_finds_renames_and_removes_lists_and_keeps_its_default_right()
    {
        NameLibrary library = NameLibrary.Empty
            .WithList(NameList.Empty("Runian names"))
            .WithList(NameList.Empty("Elven names"))
            .WithDefaultList("Elven names");
        Assert.Equal("Elven names", library.DefaultList()!.Name);
        Assert.Same(library.Find("runian NAMES"), library.Lists[0]);  // case does not matter
        Assert.Null(library.Find(""));

        // The same name again replaces the list in its place.
        library = library.WithList(NameList.Empty("RUNIAN NAMES").With(NameKind.StateName, new[] { "Runios" }));
        Assert.Equal(2, library.Lists.Count);
        Assert.Equal(new[] { "Runios" }, library.Lists[0].Names(NameKind.StateName));

        // Renaming the default list moves the default along; a taken name is refused.
        Assert.Null(library.WithListRenamed("Elven names", "runian names"));
        Assert.Null(library.WithListRenamed("Elven names", " "));
        library = library.WithListRenamed("Elven names", "Sindarin")!;
        Assert.Equal("Sindarin", library.DefaultListName);

        // Removing the default list falls back to "the first list".
        library = library.WithoutList("Sindarin");
        Assert.Equal("", library.DefaultListName);
        Assert.Equal("RUNIAN NAMES", library.DefaultList()!.Name);
        Assert.Null(NameLibrary.Empty.DefaultList());
    }

    [Fact]
    public void An_import_keeps_both_lists_when_a_name_is_taken()
    {
        NameLibrary mine = NameLibrary.Empty.WithList(NameList.Empty("Runian names").With(NameKind.MaleFirstName, new[] { "Aldric" }));
        NameList theirs = NameList.Empty("Runian names").With(NameKind.MaleFirstName, new[] { "Osric" });
        NameLibrary both = mine.WithImported(new[] { theirs, theirs });
        Assert.Equal(new[] { "Runian names", "Runian names (2)", "Runian names (3)" }, both.ListNames());
        Assert.Equal(new[] { "Aldric" }, both.Find("Runian names")!.Names(NameKind.MaleFirstName));
        Assert.Equal(new[] { "Osric" }, both.Find("Runian names (2)")!.Names(NameKind.MaleFirstName));
    }

    [Fact]
    public void The_shares_of_names_after_parents_and_grandparents_stay_within_100_together()
    {
        Assert.Equal((10, 20), Shares(NameLibrary.Empty));
        Assert.Equal((0, 0), Shares(NameLibrary.Empty.WithNameShares(-5, -5)));
        Assert.Equal((100, 0), Shares(NameLibrary.Empty.WithNameShares(250, 30)));
        Assert.Equal((80, 20), Shares(NameLibrary.Empty.WithNameShares(80, 50)));
        Assert.Equal((5, 40), Shares(NameLibrary.From(new NameList[0], "", 5, 40).WithDefaultList("x").WithList(NameList.Empty("x"))));
    }

    [Theory]
    [InlineData(30, 10, 20)]
    [InlineData(100, 33, 67)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 0, 1)]
    [InlineData(250, 33, 67)]
    public void The_single_share_of_older_versions_is_split(int old, int parent, int grandparent)
    {
        Assert.Equal((parent, grandparent), NameLibrary.SplitOldShare(old));
    }

    private static (int Parent, int Grandparent) Shares(NameLibrary library)
    {
        return (library.ParentSharePercent, library.GrandparentSharePercent);
    }
}
