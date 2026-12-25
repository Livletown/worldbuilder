// NameListFileTests.cs
//
// WHAT: name lists in files (format 1.17).
//   - In a map: a category choice's and a lineage's "nameList" are read
//     and saved back the same, and nothing is written when there is none.
//   - The file of name lists (NameListsFile, the app's settings and the
//     Export files): saved and read back the same; a missing file is an
//     empty library; unknown fields and names that are not text are left
//     out; a file of another kind, of a newer major version or not JSON
//     is refused with the reason; two lists of one name are both kept.

using System;
using System.IO;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Storage.FilesAndSaving;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class NameListFileTests
{
    private const string Body = """
        "attributes": [
          { "id": "at-culture", "name": "Culture", "kind": "category",
            "choices": [ { "id": "cu-runian", "name": "Runian", "colour": "#3a7bd5", "nameList": "Runian names" },
                         { "id": "cu-saxon", "name": "Saxon", "colour": "#d5533a" } ] } ],
        "characterAttributes": [
          { "id": "at-faith", "name": "Faith", "kind": "category",
            "choices": [ { "id": "cf-sun", "name": "Sun Church", "colour": "#fbc02d", "nameList": "Sun names" } ] } ],
        "lineages": [
          { "id": "ln-river", "name": "Riverfolk", "colour": "#26a69a", "nameList": "River names" },
          { "id": "ln-hill", "name": "Hillfolk", "colour": "#8d6e63" } ],
        """;

    private static string Triangle(string body)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.17\",\n" + body);
    }

    [Fact]
    public void Lists_named_by_choices_and_lineages_are_read_and_saved_back()
    {
        Map map = MapJsonReader.Read(Triangle(Body));
        Assert.Equal("Runian names", map.Attributes.Find("at-culture")!.FindChoice("cu-runian")!.NameList);
        Assert.Equal("", map.Attributes.Find("at-culture")!.FindChoice("cu-saxon")!.NameList);
        Assert.Equal("Sun names", map.Characters.FindCharacterAttribute("at-faith")!.FindChoice("cf-sun")!.NameList);
        Assert.Equal("River names", map.Characters.FindLineage("ln-river")!.NameList);
        Assert.Equal("", map.Characters.FindLineage("ln-hill")!.NameList);

        string saved = MapJsonWriter.Write(map);
        Assert.Equal(3, saved.Split("\"nameList\"").Length - 1);  // written only where set
        Map again = MapJsonReader.Read(saved);
        Assert.Equal("River names", again.Characters.FindLineage("ln-river")!.NameList);
        Assert.Equal("Runian names", again.Attributes.Find("at-culture")!.FindChoice("cu-runian")!.NameList);

        // The star of a choice keeps its list (WithFavourite copies it).
        Assert.Equal("Runian names", again.Attributes.Find("at-culture")!.FindChoice("cu-runian")!.WithFavourite(true).NameList);
    }

    [Fact]
    public void A_file_of_name_lists_is_saved_and_read_back_the_same()
    {
        NameLibrary library = NameLibrary.Empty
            .WithList(NameList.Empty("Runian names").With(NameKind.MaleFirstName, new[] { "Aldric", "Édouard" }).With(NameKind.ProvinceName, new[] { "Île Haute" }))
            .WithList(NameList.Empty("Elven names").With(NameKind.FemaleFirstName, new[] { "Lúthien" }))
            .WithDefaultList("Elven names")
            .WithNameShares(25, 40);
        string text = NameListsFile.ToText(library);
        Assert.Contains("\"format\": \"worldbuilder-names\"", text);
        Assert.Contains("Île Haute", text);  // readable, not "Î"

        NameLibrary read = NameListsFile.FromText(text);
        Assert.Equal(new[] { "Runian names", "Elven names" }, read.ListNames());
        Assert.Equal(new[] { "Aldric", "Édouard" }, read.Find("Runian names")!.Names(NameKind.MaleFirstName));
        Assert.Equal(new[] { "Lúthien" }, read.Find("Elven names")!.Names(NameKind.FemaleFirstName));
        Assert.Equal("Elven names", read.DefaultListName);
        Assert.Equal(25, read.ParentSharePercent);
        Assert.Equal(40, read.GrandparentSharePercent);
        Assert.Contains("\"ancestorShare\": 65", text);  // for an app of layout 1.0

        string folder = Path.Combine(Path.GetTempPath(), "wb-names-" + Guid.NewGuid().ToString("N"));
        try
        {
            string path = Path.Combine(folder, "inner", "name-lists.json");
            Assert.Same(NameLibrary.Empty, NameListsFile.Load(path));  // no file yet: no lists
            NameListsFile.Save(path, library);  // the missing folders are made
            Assert.Equal(text, File.ReadAllText(path));
            Assert.Equal(2, NameListsFile.Load(path).Lists.Count);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public void The_folders_of_lists_are_saved_and_broken_ones_left_out()
    {
        FolderBook folders = FolderBook.Empty
            .WithFolder(new ListFolder("fd-1", FolderLists.NameLists, "North"))
            .WithFolder(new ListFolder("fd-2", FolderLists.NameLists, "Old") { ParentId = "fd-1", Hidden = true })
            .WithPlaced(new[] { "Runian names" }, "fd-2");
        NameLibrary library = NameLibrary.Empty.WithList(NameList.Empty("Runian names")).WithFolders(folders);
        string text = NameListsFile.ToText(library);
        FolderBook read = NameListsFile.FromText(text).Folders;
        Assert.Equal(folders.Folders, read.Folders);
        Assert.Equal("fd-2", read.PlaceOf("Runian names"));
        Assert.DoesNotContain("folders", NameListsFile.ToText(library.WithFolders(FolderBook.Empty)));

        NameLibrary broken = NameListsFile.FromText(text.Replace("\"parent\": \"fd-1\"", "\"parent\": \"fd-gone\""));
        Assert.Empty(broken.Folders.Folders);
        Assert.Single(broken.Lists);
    }

    [Fact]
    public void Reading_is_lenient_with_unknown_fields_and_strange_names()
    {
        const string Text = """
            { "format": "worldbuilder-names", "formatVersion": "1.4", "theme": "dark",
              "lists": [ { "name": "Runian names", "maleFirstNames": ["Aldric", 7, null, " "], "colour": "#fff" },
                         { "name": "runian NAMES", "stateNames": ["Runios"] },
                         { "name": "" }, { "maleFirstNames": ["Nobody"] }, 12 ] }
            """;
        NameLibrary read = NameListsFile.FromText(Text);
        Assert.Equal(new[] { "Runian names", "runian NAMES (2)" }, read.ListNames());  // both kept
        Assert.Equal(new[] { "Aldric" }, read.Lists[0].Names(NameKind.MaleFirstName));
        Assert.Equal(10, read.ParentSharePercent);
        Assert.Equal(20, read.GrandparentSharePercent);
        Assert.Equal("", read.DefaultListName);
    }

    [Theory]
    [InlineData("\"ancestorShare\": 60", 20, 40)]  // layout 1.0: one third parent, two thirds grandparent
    [InlineData("\"ancestorShare\": 60, \"parentShare\": 50, \"grandparentShare\": 10", 50, 10)]
    [InlineData("\"parentShare\": 80, \"grandparentShare\": 50", 80, 20)]  // never above 100 together
    [InlineData("\"parentShare\": \"many\"", 10, 20)]
    public void The_shares_of_old_and_new_files_are_read(string fields, int parent, int grandparent)
    {
        NameLibrary read = NameListsFile.FromText("{ \"format\": \"worldbuilder-names\", \"formatVersion\": \"1.0\", " + fields + " }");
        Assert.Equal(parent, read.ParentSharePercent);
        Assert.Equal(grandparent, read.GrandparentSharePercent);
    }

    [Fact]
    public void A_file_of_a_newer_layout_is_recognised_so_it_can_be_copied_before_saving()
    {
        Assert.True(NameListsFile.IsNewerThanThisApp("{ \"format\": \"worldbuilder-names\", \"formatVersion\": \"1.3\" }"));
        Assert.True(NameListsFile.IsNewerThanThisApp("{ \"formatVersion\": \"2.0\" }"));
        Assert.False(NameListsFile.IsNewerThanThisApp(NameListsFile.ToText(NameLibrary.Empty)));
        Assert.False(NameListsFile.IsNewerThanThisApp("not JSON"));
    }

    [Theory]
    [InlineData("{ \"format\": \"worldbuilder-map\", \"formatVersion\": \"1.0\" }", "not a file of name lists")]
    [InlineData("{ \"format\": \"worldbuilder-names\", \"formatVersion\": \"2.0\", \"lists\": [] }", "newer version of Worldbuilder")]
    [InlineData("{ \"format\": \"worldbuilder-names\" }", "formatVersion")]
    [InlineData("{ \"format\": ", "not valid JSON")]
    [InlineData("[1, 2]", "must start with '{'")]
    public void Wrong_files_are_refused_with_the_reason(string text, string reason)
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => NameListsFile.FromText(text));
        Assert.Contains(reason, error.Message);
    }
}
