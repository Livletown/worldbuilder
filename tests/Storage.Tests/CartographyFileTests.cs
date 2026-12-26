// CartographyFileTests.cs
//
// WHAT: the "cartography" object of map files (format 1.31): look and
// drawings read and saved back the same, left out when never used, short
// files allowed, wrong fields refused with their place.

using Worldbuilder.Model.Cartography;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class CartographyFileTests
{
    private static string Triangle(string layer)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.31\",\n\"cartography\": " + layer + ",");
    }

    [Fact]
    public void Look_and_drawings_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle("""
            { "shown": true, "coast": "strokes", "waterAttribute": "at-gone", "mood": 1, "drawings": [
              { "id": "a", "type": "symbol", "kind": "tree", "x": 1, "y": 2, "size": 3, "variant": 4, "mirrored": true, "leaf": "red" },
              { "id": "b", "type": "line", "kind": "wall", "size": 3, "points": [0, 0, 5, 5] },
              { "id": "c", "type": "text", "text": "Île \"d'Or\"", "style": "italic", "x": 1, "y": 2, "size": 3, "bend": -0.5 } ] }
            """));
        Assert.Equal(CoastChoice.Strokes, map.Cartography.Look.Coast);
        Assert.Equal(CartographyLook.Default.MapStrength, map.Cartography.Look.MapStrength);
        DrawnSymbol tree = Assert.IsType<DrawnSymbol>(map.Cartography.Find("a"));
        Assert.True(tree.Mirrored);
        Assert.Equal(1, tree.Extras.Count);
        Assert.Equal(2, Assert.IsType<DrawnLine>(map.Cartography.Find("b")).Points.Count);
        Assert.Equal(-0.5, Assert.IsType<DrawnText>(map.Cartography.Find("c")).Bend);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"mood\": 1", saved);
        Assert.Contains("Île", saved);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void Own_pictures_and_pen_lines_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle("""
            { "drawings": [
              { "id": "a", "type": "symbol", "kind": "picture", "x": 1, "y": 2, "size": 3, "variant": 0, "picture": "symbol-1.png", "height": 2.5 },
              { "id": "b", "type": "line", "kind": "pen", "size": 3, "points": [0, 0, 5, 5], "colour": "a newer colour", "filled": true } ] }
            """));
        DrawnSymbol own = Assert.IsType<DrawnSymbol>(map.Cartography.Find("a"));
        Assert.Equal(("symbol-1.png", 2.5), (own.PictureFile, own.PictureHeight));
        Assert.Equal("symbol-1.png", Assert.Single(map.PictureFileNames()));
        DrawnLine line = Assert.IsType<DrawnLine>(map.Cartography.Find("b"));
        Assert.Equal(("a newer colour", true), (line.Colour, line.Filled));
        string saved = MapJsonWriter.Write(map);
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
        Assert.Equal(own, MapJsonReader.Read(saved).Cartography.Find("a"));
    }

    [Fact]
    public void A_map_that_never_used_the_layer_has_no_cartography_field()
    {
        Map map = MapJsonReader.Read(MinimalFiles.Triangle);
        Assert.True(map.Cartography.IsDefault);
        Assert.DoesNotContain("cartography", MapJsonWriter.Write(map));
    }

    [Theory]
    [InlineData("""{ "paper": "papyrus" }""", "cartography.paper")]
    [InlineData("""{ "shown": 1 }""", "cartography.shown")]
    [InlineData("""{ "drawings": [ { "id": "a", "type": "circle", "size": 1 } ] }""", "cartography.drawings[0]")]
    [InlineData("""{ "drawings": [ { "id": "a", "type": "symbol", "kind": "tree", "x": 1, "y": 1, "size": 0, "variant": 0 } ] }""", "cartography.drawings[0].size")]
    [InlineData("""{ "drawings": [ { "id": "", "type": "symbol", "kind": "tree", "x": 1, "y": 1, "size": 1, "variant": 0 } ] }""", "cartography.drawings[0].id")]
    [InlineData("""{ "drawings": [ { "id": "a", "type": "line", "kind": "road", "size": 1, "points": [1, 2] } ] }""", "cartography.drawings[0]")]
    [InlineData("""{ "drawings": [ { "id": "a", "type": "line", "kind": "road", "size": 1, "points": [1, 2, 3, 4] }, { "id": "a", "type": "line", "kind": "road", "size": 1, "points": [1, 2, 3, 4] } ] }""", "used twice")]
    [InlineData("""{ "drawings": [ { "id": "a", "type": "symbol", "kind": "picture", "x": 1, "y": 1, "size": 1, "variant": 0, "picture": "../secret.png" } ] }""", "cartography.drawings[0].picture")]
    [InlineData("""{ "drawings": [ { "id": "a", "type": "symbol", "kind": "picture", "x": 1, "y": 1, "size": 1, "variant": 0, "picture": "a.png", "height": 0 } ] }""", "cartography.drawings[0].height")]
    [InlineData("""{ "drawings": [ 5 ] }""", "cartography.drawings[0]")]
    [InlineData("""[]""", "cartography")]
    public void Wrong_layers_are_refused_with_their_place(string layer, string place)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(layer)));
        Assert.Contains(place, error.Message);
    }
}
