// RoundTripTests.cs
//
// WHAT: a map saved as text and read back must be exactly the same map.
// Checked on awkward values: decimals that have no exact binary form
// (0.1 + 0.2), tiny numbers (3e-7), negative seeds, quotes and accents.

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class RoundTripTests
{
    [Fact]
    public void Writing_then_reading_keeps_every_value_exactly()
    {
        Map original = TestMaps.Triangle();
        Map copy = MapJsonReader.Read(MapJsonWriter.Write(original));

        for (int i = 0; i < original.Points.Count; i++)
        {
            Assert.Equal(original.Points[i].Id, copy.Points[i].Id);
            Assert.Equal(original.Points[i].Position, copy.Points[i].Position);
        }

        Border border = copy.Borders[0];
        Assert.Equal(original.Borders[0].InnerLine, border.InnerLine);
        Assert.Equal(original.Borders[0].StartPointId, border.StartPointId);

        BorderRecipe recipe = copy.FindRecipe(border.Id)!;
        Assert.Equal("fjord-coast", recipe.StyleName);
        Assert.Equal(2, recipe.StyleVersion);
        Assert.Equal(0.75, recipe.Roughness);
        Assert.Equal(-123456, recipe.Seed);
        Assert.Null(copy.FindRecipe(copy.Borders[1].Id));

        Assert.Equal(original.Provinces[0].Name, copy.Provinces[0].Name);
        Assert.Equal(3, copy.Provinces[0].Rings[0].Steps.Count);
    }

    [Fact]
    public void Writing_twice_gives_identical_text()
    {
        Map original = TestMaps.Triangle();
        string first = MapJsonWriter.Write(original);
        string second = MapJsonWriter.Write(MapJsonReader.Read(first));
        Assert.Equal(first, second);
    }

    [Fact]
    public void Text_is_readable_with_unix_line_ends_and_unescaped_accents()
    {
        string text = MapJsonWriter.Write(TestMaps.Triangle());
        Assert.DoesNotContain("\r", text);
        Assert.Contains("Île-de-Brume", text);
        Assert.Contains("\"formatVersion\": \"1.18\"", text);
        Assert.EndsWith("}\n", text);
    }

    [Fact]
    public void An_empty_map_round_trips()
    {
        Map copy = MapJsonReader.Read(MapJsonWriter.Write(Map.CreateEmpty()));
        Assert.Empty(copy.Points);
        Assert.Empty(copy.Provinces);
    }
}
