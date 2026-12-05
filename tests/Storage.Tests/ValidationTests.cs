// ValidationTests.cs
//
// WHAT: broken files are refused with precise messages, never with a crash.
// Each test starts from the valid triangle file and breaks ONE thing.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class ValidationTests
{
    // Reads the triangle file after one text replacement and returns the
    // problems reported. Fails the test if the file was accepted.
    private static MapFileException ReadBroken(string find, string replaceWith)
    {
        Assert.Contains(find, MinimalFiles.Triangle); // guards against a typo in the test itself
        string text = MinimalFiles.Triangle.Replace(find, replaceWith);
        return Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
    }

    [Fact]
    public void The_unbroken_file_is_accepted()
    {
        Map map = MapJsonReader.Read(MinimalFiles.Triangle);
        Assert.Single(map.Provinces);
    }

    [Fact]
    public void Text_that_is_not_json_is_refused()
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read("{ \"format\": "));
        Assert.Contains("not valid JSON", error.Problems[0]);
    }

    [Fact]
    public void A_json_list_instead_of_an_object_is_refused()
    {
        Assert.Throws<MapFileException>(() => MapJsonReader.Read("[1, 2]"));
    }

    [Fact]
    public void A_missing_field_is_named_with_its_place()
    {
        MapFileException error = ReadBroken("\"id\": \"pt-b\", ", "");
        Assert.Contains("points[1].id: is missing", error.Problems);
    }

    [Fact]
    public void A_field_of_the_wrong_type_is_named_with_its_place()
    {
        MapFileException error = ReadBroken("\"x\": 10", "\"x\": \"ten\"");
        Assert.Contains("points[1].x: must be a number", error.Problems);
    }

    [Fact]
    public void An_odd_count_of_numbers_in_a_line_is_refused()
    {
        MapFileException error = ReadBroken("\"line\": [5, 5]", "\"line\": [5, 5, 6]");
        Assert.Contains(error.Problems, p => p.StartsWith("borders[1].line:"));
    }

    [Fact]
    public void Several_problems_are_reported_together()
    {
        string text = MinimalFiles.Triangle.Replace("\"x\": 10", "\"x\": true").Replace("\"name\": \"Triangle\"", "\"name\": 5");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Equal(2, error.Problems.Count);
    }

    [Fact]
    public void A_duplicate_id_is_refused()
    {
        MapFileException error = ReadBroken("\"id\": \"pt-c\"", "\"id\": \"pt-a\"");
        Assert.Contains(error.Problems, p => p.Contains("points[2] ('pt-a'): the ID is already used by points[0]"));
    }

    [Fact]
    public void A_border_to_a_missing_point_is_refused()
    {
        MapFileException error = ReadBroken("\"end\": \"pt-b\"", "\"end\": \"pt-zzz\"");
        Assert.Contains(error.Problems, p => p.Contains("end point 'pt-zzz' does not exist"));
    }

    [Fact]
    public void A_ring_that_does_not_close_is_refused()
    {
        MapFileException error = ReadBroken("{ \"border\": \"bd-bc\", \"reversed\": false }", "{ \"border\": \"bd-bc\", \"reversed\": true }");
        Assert.Contains(error.Problems, p => p.Contains("does not close"));
    }

    [Fact]
    public void A_ring_with_a_missing_border_is_refused()
    {
        MapFileException error = ReadBroken("{ \"border\": \"bd-ca\"", "{ \"border\": \"bd-nowhere\"");
        Assert.Contains(error.Problems, p => p.Contains("border 'bd-nowhere' does not exist"));
    }

    [Fact]
    public void A_roughness_above_one_is_refused()
    {
        MapFileException error = ReadBroken("\"roughness\": 0.5", "\"roughness\": 1.5");
        Assert.Contains(error.Problems, p => p.Contains("roughness must be from 0 to 1"));
    }

    [Fact]
    public void A_seed_that_is_not_a_whole_number_is_refused()
    {
        MapFileException error = ReadBroken("\"seed\": 1", "\"seed\": 1.5");
        Assert.Contains(error.Problems, p => p.StartsWith("borders[1].recipe.seed:"));
    }

    [Fact]
    public void A_number_too_large_to_hold_is_refused()
    {
        MapFileException error = ReadBroken("\"x\": 10", "\"x\": 1e999");
        Assert.Contains("points[1].x: must be a number", error.Problems);
    }

    [Fact]
    public void A_loop_border_needs_two_inner_positions()
    {
        Border loop = new Border("bd-loop", "pt-a", "pt-a", new[] { new Position(1, 1) });
        Map map = new Map(new[] { new MapPoint("pt-a", new Position(0, 0)) }, new[] { loop }, Array.Empty<Model.TerrainStyles.BorderRecipe>(), Array.Empty<Province>());
        Assert.Contains(MapValidator.FindProblems(map), p => p.Contains("at least 2 positions"));
    }

    [Fact]
    public void The_writer_refuses_an_inconsistent_map()
    {
        Border orphan = new Border("bd-1", "pt-missing", "pt-missing-too", new Position[0]);
        Map map = new Map(Array.Empty<MapPoint>(), new[] { orphan }, Array.Empty<Model.TerrainStyles.BorderRecipe>(), Array.Empty<Province>());
        Assert.Throws<MapFileException>(() => MapJsonWriter.Write(map));
    }

    [Fact]
    public void A_field_written_twice_in_one_object_is_refused()
    {
        MapFileException error = ReadBroken("\"x\": 10", "\"x\": 10, \"x\": 11");
        Assert.NotEmpty(error.Problems);
    }

    [Fact]
    public void Two_borders_with_the_same_id_and_recipes_are_reported_not_crashed()
    {
        string text = MinimalFiles.Triangle.Replace("\"id\": \"bd-ab\", \"start\": \"pt-a\", \"end\": \"pt-b\", \"line\": []",
            "\"id\": \"bd-bc\", \"start\": \"pt-a\", \"end\": \"pt-b\", \"line\": [], \"recipe\": { \"guide\": [0, 0, 1, 1], \"style\": \"river\", \"styleVersion\": 1, \"roughness\": 0, \"seed\": 0 }");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(error.Problems, p => p.Contains("borders[1] ('bd-bc'): the ID is already used by borders[0]"));
    }

    [Fact]
    public void A_broken_escape_in_text_is_reported_not_crashed()
    {
        MapFileException error = ReadBroken("\"name\": \"Triangle\"", "\"name\": \"\\ud800\", \"motto\": \"\\ud800\"");
        Assert.Contains("provinces[0].name: contains invalid text (a broken \\u escape)", error.Problems);
        Assert.Contains("provinces[0].motto: contains invalid text (a broken \\u escape)", error.Problems);
    }

    [Fact]
    public void An_extra_field_with_a_known_name_is_refused_before_saving()
    {
        ExtraFields clash = new ExtraFields(new[] { new KeyValuePair<string, string>("id", "\"again\"") });
        MapPoint point = new MapPoint("pt-a", new Position(0, 0), clash);
        Map map = new Map(new[] { point }, Array.Empty<Border>(), Array.Empty<Model.TerrainStyles.BorderRecipe>(), Array.Empty<Province>());
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonWriter.Write(map));
        Assert.Contains(error.Problems, p => p.Contains("has the name of a known field"));
    }

    [Fact]
    public void An_extra_field_that_is_not_json_is_refused_before_saving()
    {
        ExtraFields broken = new ExtraFields(new[] { new KeyValuePair<string, string>("note", "not json") });
        Map map = new Map(Array.Empty<MapPoint>(), Array.Empty<Border>(), Array.Empty<Model.TerrainStyles.BorderRecipe>(), Array.Empty<Province>(), broken);
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonWriter.Write(map));
        Assert.Contains("the top of the file: the extra field 'note' is not valid JSON.", error.Problems);
    }

    [Fact]
    public void Crossing_borders_are_refused_as_a_shape_problem()
    {
        // The bent border now goes left past x = 0 and crosses border bd-ca.
        MapFileException error = ReadBroken("\"line\": [5, 5]", "\"line\": [5, 5, -3, 3]");
        Assert.Single(error.Problems);
        Assert.StartsWith("Map shape: ", error.Problems[0]);
        Assert.Contains("'bd-bc'", error.Problems[0]);
        Assert.Contains("'bd-ca'", error.Problems[0]);
    }

    [Fact]
    public void Two_provinces_on_one_area_are_refused_as_a_shape_problem()
    {
        string copy = "\"provinces\": [ { \"id\": \"pv-2\", \"name\": \"Copy\", \"rings\": [[ "
            + "{ \"border\": \"bd-ca\", \"reversed\": true }, { \"border\": \"bd-bc\", \"reversed\": true }, "
            + "{ \"border\": \"bd-ab\", \"reversed\": true } ]] },";
        MapFileException error = ReadBroken("\"provinces\": [", copy);
        Assert.Single(error.Problems);
        Assert.Contains("cover the same area", error.Problems[0]);
    }

    [Fact]
    public void The_message_lists_the_problems()
    {
        MapFileException error = ReadBroken("\"x\": 10", "\"x\": null");
        Assert.Contains("1 problem(s)", error.Message);
        Assert.Contains("points[1].x", error.Message);
    }
}
