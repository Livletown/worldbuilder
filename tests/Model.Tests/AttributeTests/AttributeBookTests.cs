// AttributeBookTests.cs
//
// WHAT: tests of subset 1.3 (step 7): colours ("#rrggbb", blends), the four
// kinds of attribute, the attribute book (a new book per change, values
// that must fit their attribute) and the map-mode colour rules.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class AttributeBookTests
{
    internal static readonly MapColour Blue = new MapColour(0x3A, 0x7B, 0xD5);
    internal static readonly MapColour Red = new MapColour(0xD5, 0x53, 0x3A);

    internal static AttributeDefinition Culture()
    {
        return AttributeDefinition.MakeCategory("at-culture", "Culture", new[]
        {
            new CategoryChoice("ch-breton", "Breton", Blue),
            new CategoryChoice("ch-norman", "Norman", Red),
        });
    }

    internal static AttributeDefinition Population()
    {
        NumberScale scale = new NumberScale(0, 100, new MapColour(0, 0, 0), new MapColour(200, 100, 0));
        return AttributeDefinition.MakeNumber("at-population", "Population", scale);
    }

    [Theory]
    [InlineData("#3a7bd5", 0x3A, 0x7B, 0xD5)]
    [InlineData("#FFFFFF", 255, 255, 255)]
    [InlineData("#000000", 0, 0, 0)]
    public void Colours_are_read_from_hex_text(string text, int red, int green, int blue)
    {
        Assert.True(MapColour.TryParse(text, out MapColour colour));
        Assert.Equal(new MapColour((byte)red, (byte)green, (byte)blue), colour);
        Assert.Equal(text.ToLowerInvariant(), colour.ToHex());
    }

    [Theory]
    [InlineData("3a7bd5")]
    [InlineData("#3a7bd")]
    [InlineData("#3a7bdz")]
    [InlineData("#-3a7bd")]
    [InlineData("")]
    [InlineData(null)]
    public void Wrong_colour_texts_are_refused(string? text)
    {
        Assert.False(MapColour.TryParse(text, out _));
    }

    [Fact]
    public void Blends_go_in_a_straight_line_and_are_clamped()
    {
        MapColour black = new MapColour(0, 0, 0);
        MapColour white = new MapColour(255, 255, 255);
        Assert.Equal(new MapColour(128, 128, 128), MapColour.Blend(black, white, 0.5)); // 127.5 rounds up
        Assert.Equal(black, MapColour.Blend(black, white, -3));
        Assert.Equal(white, MapColour.Blend(black, white, 7));
        Assert.Equal(black, MapColour.Blend(black, white, double.NaN));
    }

    [Fact]
    public void A_book_is_never_changed_each_change_gives_a_new_book()
    {
        AttributeBook empty = AttributeBook.Empty;
        AttributeBook withCulture = empty.WithNewAttribute(Culture());
        AttributeBook withValue = withCulture.WithValue("at-culture", "pv-1", AttributeValue.FromChoice("ch-breton"));

        Assert.Empty(empty.Attributes);
        Assert.Null(withCulture.ValueOf("at-culture", "pv-1"));
        Assert.Equal(AttributeValue.FromChoice("ch-breton"), withValue.ValueOf("at-culture", "pv-1"));

        // Setting the same value again gives the same book: "nothing changed".
        Assert.Same(withValue, withValue.WithValue("at-culture", "pv-1", AttributeValue.FromChoice("ch-breton")));

        // null removes the value.
        Assert.Null(withValue.WithValue("at-culture", "pv-1", null).ValueOf("at-culture", "pv-1"));
    }

    [Fact]
    public void Values_must_fit_their_attribute()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(Culture()).WithNewAttribute(Population());
        Assert.Throws<ArgumentException>(() => book.WithValue("at-culture", "pv-1", AttributeValue.FromChoice("ch-missing")));
        Assert.Throws<ArgumentException>(() => book.WithValue("at-culture", "pv-1", AttributeValue.FromNumber(3)));
        Assert.Throws<ArgumentException>(() => book.WithValue("at-nothing", "pv-1", AttributeValue.FromNumber(3)));
        Assert.Throws<ArgumentException>(() => AttributeValue.FromNumber(double.PositiveInfinity));
        Assert.Throws<ArgumentException>(() => book.WithNewAttribute(Culture()));
    }

    [Fact]
    public void Removing_a_choice_removes_the_values_that_used_it()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(Culture())
            .WithValue("at-culture", "pv-1", AttributeValue.FromChoice("ch-breton"))
            .WithValue("at-culture", "pv-2", AttributeValue.FromChoice("ch-norman"));
        AttributeDefinition onlyNorman = Culture().WithChoices(new[] { new CategoryChoice("ch-norman", "Norman", Red) });

        AttributeBook changed = book.WithChangedAttribute(onlyNorman);
        Assert.Null(changed.ValueOf("at-culture", "pv-1"));
        Assert.NotNull(changed.ValueOf("at-culture", "pv-2"));

        // An attribute cannot change its kind; the same definition changes nothing.
        Assert.Throws<ArgumentException>(() => book.WithChangedAttribute(AttributeDefinition.MakeText("at-culture", "Culture")));
        Assert.Same(book, book.WithChangedAttribute(Culture()));
    }

    [Fact]
    public void Deleting_an_attribute_removes_its_values_and_keeps_the_order_of_the_others()
    {
        AttributeDefinition notes = AttributeDefinition.MakeText("at-notes", "Notes");
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(Culture()).WithNewAttribute(Population()).WithNewAttribute(notes)
            .WithValue("at-population", "pv-1", AttributeValue.FromNumber(5));
        AttributeBook without = book.WithoutAttribute("at-population");

        Assert.Equal(new[] { "at-culture", "at-notes" }, Ids(without.Attributes));
        Assert.Empty(without.ValuesOf("at-population"));
        Assert.Same(without, without.WithoutAttribute("at-population"));
    }

    [Fact]
    public void Only_provinces_drops_the_values_of_other_provinces()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(Population())
            .WithValue("at-population", "pv-1", AttributeValue.FromNumber(1))
            .WithValue("at-population", "pv-2", AttributeValue.FromNumber(2));
        AttributeBook kept = book.OnlyProvinces(id => id == "pv-2");
        Assert.Null(kept.ValueOf("at-population", "pv-1"));
        Assert.Equal(2, kept.ValueOf("at-population", "pv-2")!.Number);
        Assert.Same(book, book.OnlyProvinces(id => true));
    }

    [Fact]
    public void Map_mode_colours_follow_the_kind()
    {
        AttributeDefinition coastal = AttributeDefinition.MakeYesNo("at-coastal", "Coastal", Blue, Red);
        AttributeDefinition notes = AttributeDefinition.MakeText("at-notes", "Notes");

        Assert.Equal(Blue, AttributeColours.ColourOf(Culture(), AttributeValue.FromChoice("ch-breton")));
        Assert.Equal(new MapColour(100, 50, 0), AttributeColours.ColourOf(Population(), AttributeValue.FromNumber(50)));
        Assert.Equal(new MapColour(200, 100, 0), AttributeColours.ColourOf(Population(), AttributeValue.FromNumber(1e9)));
        Assert.Equal(Red, AttributeColours.ColourOf(coastal, AttributeValue.FromYesNo(false)));
        Assert.Equal(AttributeColours.TextColour, AttributeColours.ColourOf(notes, AttributeValue.FromText("Founded 1066")));
        Assert.Null(AttributeColours.ColourOf(notes, AttributeValue.FromText("")));
        Assert.Null(AttributeColours.ColourOf(Culture(), null));

        // A value of the wrong kind gets no colour rather than a crash.
        Assert.Null(AttributeColours.ColourOf(Culture(), AttributeValue.FromNumber(1)));
        Assert.Equal("Breton", AttributeColours.Describe(Culture(), AttributeValue.FromChoice("ch-breton")));
        Assert.Equal("12.5", AttributeColours.Describe(Population(), AttributeValue.FromNumber(12.5)));
        Assert.Equal("(none)", AttributeColours.Describe(Population(), null));
    }

    [Theory]
    [InlineData("12.5", 12.5)]
    [InlineData("12,5", 12.5)]
    [InlineData(" 1 000 ", 1000)]
    [InlineData("-3", -3)]
    [InlineData("1e3", 1000)]
    public void Typed_numbers_accept_a_dot_or_a_comma(string text, double expected)
    {
        Assert.True(AttributeColours.TryReadNumber(text, out double number));
        Assert.Equal(expected, number);
    }

    [Theory]
    [InlineData("twelve")]
    [InlineData("")]
    [InlineData("1e999")]
    [InlineData("1.2.3")]
    public void Wrong_numbers_are_refused(string text)
    {
        Assert.False(AttributeColours.TryReadNumber(text, out _));
    }

    [Fact]
    public void Category_choice_ids_must_differ_and_kinds_check_their_changes()
    {
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeCategory("at-x", "X", new[]
        {
            new CategoryChoice("ch-1", "A", Blue),
            new CategoryChoice("ch-1", "B", Red),
        }));
        Assert.Throws<InvalidOperationException>(() => Population().WithChoices(new CategoryChoice[0]));
        Assert.Throws<ArgumentException>(() => new NumberScale(5, 5, Blue, Red));
    }

    private static List<string> Ids(IReadOnlyList<AttributeDefinition> attributes)
    {
        List<string> ids = new List<string>();
        foreach (AttributeDefinition attribute in attributes)
        {
            ids.Add(attribute.Id);
        }

        return ids;
    }
}
