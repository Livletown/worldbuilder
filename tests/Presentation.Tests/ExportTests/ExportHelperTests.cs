// ExportHelperTests.cs
//
// WHAT: checks the small helpers of the export: numbers and words written
// safely into SVG (SvgText), data field names, the legend's line limit
// (LegendLayout), and the suggested file names (ExportNames, subset 3.3).
// WHY: a comma as decimal sign or an unescaped "<" breaks an SVG file;
// a file name with ":" cannot be saved on Windows.

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

/// <summary>Tests of SvgText, LegendLayout and ExportNames.</summary>
public sealed class ExportHelperTests
{
    [Fact]
    public void Numbers_use_a_dot_whatever_the_computer_s_language()
    {
        CultureInfo before = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
            Assert.Equal("12.5", SvgText.Number(12.5));
            Assert.Equal("0", SvgText.Number(-0.001));
            Assert.Equal("3.14", SvgText.Number(3.14159));
            Assert.Equal("0.012346", SvgText.Number6(0.0123456));
            Assert.Equal("7", SvgText.Number(7.0, 3));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = before;
        }
    }

    [Fact]
    public void Decimals_follow_the_picture_s_size()
    {
        Assert.Equal(1, SvgText.DecimalsFor(0.5));
        Assert.Equal(3, SvgText.DecimalsFor(50));
        Assert.Equal(6, SvgText.DecimalsFor(1e9));
    }

    [Fact]
    public void Words_are_escaped_and_control_characters_dropped()
    {
        Assert.Equal("Fish &amp; Chips &lt;b&gt; &quot;x&quot; &apos;y&apos;", SvgText.Escape("Fish & Chips <b> \"x\" 'y'"));
        Assert.Equal("ab", SvgText.Escape("a\u0001b"));

        // Inside quotes, line breaks are kept as character codes; half an emoji is dropped.
        Assert.Equal("a&#10;b&#9;c", SvgText.EscapeAttribute("a\nb\tc"));
        Assert.Equal("x", SvgText.Escape("x\uD83D"));
        Assert.Equal("\uD83D\uDE00", SvgText.Escape("\uD83D\uDE00"));
    }

    [Fact]
    public void Field_names_are_plain_and_unique()
    {
        HashSet<string> taken = new HashSet<string>();
        Assert.Equal("data-culture", SvgText.NameFor("Culture", taken));
        Assert.Equal("data-culture-2", SvgText.NameFor("culture", taken));
        Assert.Equal("data-geography-region", SvgText.NameFor("Geography: Region", taken));
        Assert.Equal("data-attribute", SvgText.NameFor("???", taken));
        Assert.Equal("data-région", SvgText.NameFor("Région", taken));
    }

    [AvaloniaFact]
    public void A_long_legend_stops_after_its_limit_and_keeps_no_value_last()
    {
        List<CategoryChoice> choices = new List<CategoryChoice>();
        List<string> ids = new List<string>();
        AttributeBook book = AttributeBook.Empty;
        for (int i = 0; i < 40; i++)
        {
            choices.Add(new CategoryChoice("ch-" + i, "Choice " + i, new MapColour((byte)i, 0, 0)));
        }

        AttributeDefinition many = AttributeDefinition.MakeCategory("at-many", "Many", choices);
        book = book.WithNewAttribute(many);
        for (int i = 0; i < 40; i++)
        {
            book = book.WithValue(many.Id, "pv-" + i, AttributeValue.FromChoice("ch-" + i));
            ids.Add("pv-" + i);
        }

        ids.Add("pv-empty");
        LegendLayout layout = LegendLayout.For(MapLegend.For(book, many.Id, null, ids), "", 800);
        Assert.Equal(LegendLayout.MostLines + 1, layout.Squares.Count);
        Assert.Null(layout.Squares[^1].Colour);
        Assert.Contains(layout.Texts, t => t.Text == "... and 10 more");

        // The box ends above the bottom margin of the picture.
        Assert.Equal(800 - ExportLayout.MarginPixels, layout.BoxY + layout.BoxHeight, 6);
    }

    [Fact]
    public void Suggested_names_say_map_mode_and_date()
    {
        Assert.Equal("Europe - Culture - Year 1066.png", ExportNames.Suggest("/maps/Europe.map.json.gz", "Culture", "Year 1066", false));
        Assert.Equal("Map - Provinces.svg", ExportNames.Suggest(null, "Provinces", "", true));
        Assert.Equal("Geography- Region", ExportNames.Safe("Geography: Region"));
        Assert.Equal("Map", ExportNames.Safe(" ... "));
        Assert.Equal("NUL map", ExportNames.Safe("NUL"));
        Assert.Equal("com1 map", ExportNames.Safe("com1"));
        Assert.Equal(ExportNames.MostCharacters, ExportNames.Suggest(null, new string('x', 400), "", false).Length);
    }

    [Fact]
    public void The_window_s_width_limits_match_the_export_s()
    {
        // 3.3 may not use 3.4, so the limits are written twice; they must agree.
        Assert.Equal(ExportSettings.SmallestWidth, ExportChoices.SmallestWidth);
        Assert.Equal(ExportSettings.LargestWidth, ExportChoices.LargestWidth);
    }

    [AvaloniaFact]
    public void On_a_low_picture_the_legend_shows_fewer_lines_and_stays_inside()
    {
        AttributeBook book = AttributeBook.Empty;
        List<CategoryChoice> choices = new List<CategoryChoice>();
        for (int i = 0; i < 20; i++)
        {
            choices.Add(new CategoryChoice("ch-" + i, "Choice " + i, new MapColour((byte)i, 0, 0)));
        }

        AttributeDefinition many = AttributeDefinition.MakeCategory("at-many", "Many", choices);
        book = book.WithNewAttribute(many);
        List<string> ids = new List<string>();
        for (int i = 0; i < 20; i++)
        {
            book = book.WithValue(many.Id, "pv-" + i, AttributeValue.FromChoice("ch-" + i));
            ids.Add("pv-" + i);
        }

        LegendLayout layout = LegendLayout.For(MapLegend.For(book, many.Id, null, ids), "Year 1066", 250);
        Assert.True(layout.BoxY >= ExportLayout.MarginPixels);
        Assert.True(layout.BoxY + layout.BoxHeight <= 250 - ExportLayout.MarginPixels + 0.001, "box ends at " + (layout.BoxY + layout.BoxHeight));
        Assert.Contains(layout.Texts, t => t.Text.StartsWith("... and "));
    }
}
