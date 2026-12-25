// ListFolderFileTests.cs
//
// WHAT: format 1.30 in map files: the folders of the lists ("listFolders")
// and the "tags" of characters and lineages: read, saved back the same,
// unknown fields kept, wrong ones refused with their place.
// WHY: folders made by hand are work the user must not lose.

using Worldbuilder.Model.ListFolders;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class ListFolderFileTests
{
    private const string TwoFolders = """
        "listFolders": [
          { "id": "fd-1", "list": "characters", "name": "France", "objects": ["ch-2", "ch-gone"] },
          { "id": "fd-2", "list": "characters", "name": "Exiled", "parent": "fd-1", "hidden": true, "objects": ["ch-1", "ch-2"], "icon": "crown" },
          { "id": "fd-3", "list": "listOfANewerApp" } ],
        "characters": [ { "id": "ch-1", "name": "Ann", "tags": ["exiled", "poor"] }, { "id": "ch-2", "name": "Bob" } ],
        "lineages": [ { "id": "ln-1", "name": "Alba", "colour": "#102030", "tags": ["old"] } ],
        """;

    private static string With(string fields)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.30\",\n" + fields);
    }

    [Fact]
    public void Folders_and_tags_are_read_and_saved_back()
    {
        Map map = MapJsonReader.Read(With(TwoFolders));
        for (int round = 0; round < 2; round++)
        {
            Assert.Equal(3, map.Folders.Folders.Count);
            ListFolder exiled = map.Folders.Find("fd-2")!;
            Assert.Equal("fd-1", exiled.ParentId);
            Assert.True(exiled.Hidden);
            Assert.Equal("fd-2", map.Folders.PlaceOf("ch-1"));
            Assert.Equal("fd-1", map.Folders.PlaceOf("ch-2"));     // the first folder counts
            Assert.Equal("fd-1", map.Folders.PlaceOf("ch-gone"));  // kept, not used
            Assert.Equal(new[] { "exiled", "poor" }, map.Characters.Find("ch-1")!.Tags);
            Assert.Empty(map.Characters.Find("ch-2")!.Tags);
            Assert.Equal(new[] { "old" }, map.Characters.FindLineage("ln-1")!.Tags);

            string saved = MapJsonWriter.Write(map);
            Assert.Contains("\"icon\": \"crown\"", saved);
            map = MapJsonReader.Read(saved);
        }
    }

    [Fact]
    public void A_map_without_folders_has_no_folder_field()
    {
        Assert.DoesNotContain("listFolders", MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle)));
    }

    [Theory]
    [InlineData("""{ "id": "fd-1", "list": "characters", "parent": "fd-9" }""", "does not exist")]
    [InlineData("""{ "id": "fd-1", "list": "characters", "parent": "fd-1" }""", "lie in itself")]
    [InlineData("""{ "id": "fd-1" }""", "list")]
    [InlineData("""{ "id": "fd-1", "list": "characters", "hidden": "yes" }""", "hidden")]
    [InlineData("""{ "id": "fd-1", "list": "characters", "objects": "ch-1" }""", "objects")]
    public void A_wrong_folder_is_refused_with_its_place(string folder, string word)
    {
        MapFileException problem = Assert.Throws<MapFileException>(() => MapJsonReader.Read(With("\"listFolders\": [" + folder + "],")));
        Assert.Contains("listFolders", problem.Message);
        Assert.Contains(word, problem.Message);
    }
}
