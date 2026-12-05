// MapLegendTests.cs
//
// WHAT: the legend of a map mode (step 8, MapLegend.cs): one line per
// colour with its province count, in the user's order, "(no value)" last;
// a number attribute gives its scale and the smallest and largest values;
// a group level lists only that level's groups; values of provinces that
// are not on the map are ignored.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class MapLegendTests
{
    private static readonly MapColour Red = new MapColour(200, 0, 0);
    private static readonly MapColour Blue = new MapColour(0, 0, 200);
    private static readonly string[] FourProvinces = { "pv-1", "pv-2", "pv-3", "pv-4" };

    [Fact]
    public void A_category_legend_counts_each_choice_in_the_users_order()
    {
        AttributeDefinition culture = AttributeDefinition.MakeCategory("at-culture", "Culture",
            new[] { new CategoryChoice("ch-breton", "Breton", Red), new CategoryChoice("ch-norman", "Norman", Blue), new CategoryChoice("ch-free", "", Red) });
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(culture)
            .WithValue("at-culture", "pv-1", AttributeValue.FromChoice("ch-norman"))
            .WithValue("at-culture", "pv-2", AttributeValue.FromChoice("ch-breton"))
            .WithValue("at-culture", "pv-3", AttributeValue.FromChoice("ch-norman"))
            .WithValue("at-culture", "pv-gone", AttributeValue.FromChoice("ch-norman"));

        MapLegend legend = MapLegend.For(book, "at-culture", null, FourProvinces);

        Assert.Equal("Culture", legend.Title);
        Assert.Equal(
            new List<LegendEntry>
            {
                new LegendEntry(Red, "Breton", 1),
                new LegendEntry(Blue, "Norman", 2),
                new LegendEntry(Red, "(no name)", 0),
                new LegendEntry(null, MapLegend.NoValueLabel, 1),
            },
            legend.Entries);
        Assert.Null(legend.Scale);
    }

    [Fact]
    public void A_number_legend_gives_the_scale_and_the_values_found()
    {
        NumberScale scale = new NumberScale(0, 100, new MapColour(255, 255, 255), Red);
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeNumber("at-pop", "Population", scale))
            .WithValue("at-pop", "pv-1", AttributeValue.FromNumber(12.5))
            .WithValue("at-pop", "pv-2", AttributeValue.FromNumber(-3))
            .WithValue("at-pop", "pv-3", AttributeValue.FromNumber(250));

        MapLegend legend = MapLegend.For(book, "at-pop", null, FourProvinces);

        Assert.Same(scale, legend.Scale);
        Assert.Equal(-3, legend.SmallestValue);
        Assert.Equal(250, legend.LargestValue);
        Assert.Equal(3, legend.NumberCount);
        Assert.Equal(new[] { new LegendEntry(null, MapLegend.NoValueLabel, 1) }, legend.Entries);
    }

    [Fact]
    public void A_number_legend_without_values_has_no_smallest_or_largest()
    {
        NumberScale scale = new NumberScale(0, 1, Blue, Red);
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeNumber("at-pop", "Population", scale));

        MapLegend legend = MapLegend.For(book, "at-pop", null, FourProvinces);

        Assert.Null(legend.SmallestValue);
        Assert.Null(legend.LargestValue);
        Assert.Equal(0, legend.NumberCount);
        Assert.Equal(4, legend.Entries[0].ProvinceCount);
    }

    [Fact]
    public void Yes_no_and_text_legends_have_fixed_lines()
    {
        AttributeBook book = AttributeBook.Empty
            .WithNewAttribute(AttributeDefinition.MakeYesNo("at-coast", "Coastal", Blue, Red))
            .WithNewAttribute(AttributeDefinition.MakeText("at-notes", "Notes"))
            .WithValue("at-coast", "pv-1", AttributeValue.FromYesNo(true))
            .WithValue("at-coast", "pv-2", AttributeValue.FromYesNo(false))
            .WithValue("at-coast", "pv-3", AttributeValue.FromYesNo(true))
            .WithValue("at-coast", "pv-4", AttributeValue.FromYesNo(true))
            .WithValue("at-notes", "pv-1", AttributeValue.FromText("A castle"))
            .WithValue("at-notes", "pv-2", AttributeValue.FromText(""));

        MapLegend coast = MapLegend.For(book, "at-coast", null, FourProvinces);
        Assert.Equal(new[] { new LegendEntry(Blue, "yes", 3), new LegendEntry(Red, "no", 1) }, coast.Entries);

        // An empty text shows no colour, so it counts as "no value".
        MapLegend notes = MapLegend.For(book, "at-notes", null, FourProvinces);
        Assert.Equal(new[] { new LegendEntry(AttributeColours.TextColour, "has a text", 1), new LegendEntry(null, MapLegend.NoValueLabel, 3) }, notes.Entries);
        Assert.NotEqual("", notes.Note);
    }

    [Fact]
    public void A_group_level_legend_lists_only_the_groups_of_that_level()
    {
        // Geography: the area Léon (red) inside the region Brittany (blue).
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(GroupFamilyTests.Geography())
            .WithValue("at-geo", "pv-1", AttributeValue.FromGroup("gr-leon"))
            .WithValue("at-geo", "pv-2", AttributeValue.FromGroup("gr-brittany"));

        MapLegend regions = MapLegend.For(book, "at-geo", "lv-region", FourProvinces);
        Assert.Equal("Geography: Region", regions.Title);
        Assert.Equal(new[] { new LegendEntry(Blue, "Brittany", 2), new LegendEntry(null, MapLegend.NoValueLabel, 2) }, regions.Entries);

        // On the area level, pv-2 (directly in the region) has no area.
        MapLegend areas = MapLegend.For(book, "at-geo", "lv-area", FourProvinces);
        Assert.Equal(new[] { new LegendEntry(Red, "Léon", 1), new LegendEntry(null, MapLegend.NoValueLabel, 3) }, areas.Entries);

        // A level with no group at all: only "(no value)".
        MapLegend empires = MapLegend.For(book, "at-geo", "lv-empire", FourProvinces);
        Assert.Equal(new[] { new LegendEntry(null, MapLegend.NoValueLabel, 4) }, empires.Entries);
    }

    [Fact]
    public void A_value_whose_choice_was_deleted_counts_as_no_value()
    {
        AttributeDefinition culture = AttributeDefinition.MakeCategory("at-culture", "Culture",
            new[] { new CategoryChoice("ch-breton", "Breton", Red), new CategoryChoice("ch-norman", "Norman", Blue) });
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(culture)
            .WithValue("at-culture", "pv-1", AttributeValue.FromChoice("ch-norman"))
            .WithChangedAttribute(culture.WithChoices(new[] { culture.Choices[0] }));

        MapLegend legend = MapLegend.For(book, "at-culture", null, FourProvinces);

        Assert.Equal(new[] { new LegendEntry(Red, "Breton", 0), new LegendEntry(null, MapLegend.NoValueLabel, 4) }, legend.Entries);
    }

    [Fact]
    public void Missing_attributes_and_plain_provinces_give_a_note_and_no_lines()
    {
        MapLegend missing = MapLegend.For(AttributeBook.Empty, "at-nothing", null, FourProvinces);
        Assert.Empty(missing.Entries);
        Assert.NotEqual("", missing.Note);

        MapLegend plain = MapLegend.ForPlainProvinces(5000);
        Assert.Equal("Provinces", plain.Title);
        Assert.Empty(plain.Entries);
        Assert.Contains("5000", plain.Note);
    }
}
