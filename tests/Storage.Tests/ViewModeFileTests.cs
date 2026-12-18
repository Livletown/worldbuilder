// ViewModeFileTests.cs
//
// WHAT: the top-level "viewMode" of map files (format 1.27): read, saved
// back, left out when off, and a wrong value refused with its place.
// WHY: a map a friend saved in view mode must open in view mode, and a map
// not in view mode must be written exactly as before.

using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class ViewModeFileTests
{
    private static string Triangle(string viewMode)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.27\",\n\"viewMode\": " + viewMode + ",");
    }

    [Fact]
    public void A_map_saved_in_view_mode_opens_in_view_mode()
    {
        Map map = MapJsonReader.Read(Triangle("true"));
        Assert.True(map.ViewMode);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"viewMode\": true", saved);
        Assert.True(MapJsonReader.Read(saved).ViewMode);
    }

    [Fact]
    public void A_map_not_in_view_mode_has_no_view_mode_field()
    {
        Map map = MapJsonReader.Read(Triangle("false"));
        Assert.False(map.ViewMode);
        Assert.DoesNotContain("viewMode", MapJsonWriter.Write(map));
        Assert.False(MapJsonReader.Read(MinimalFiles.Triangle).ViewMode);
    }

    [Fact]
    public void A_view_mode_that_is_not_true_or_false_is_a_file_problem()
    {
        MapFileException problem = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle("\"yes\"")));
        Assert.Contains("viewMode", problem.Message);
    }
}
