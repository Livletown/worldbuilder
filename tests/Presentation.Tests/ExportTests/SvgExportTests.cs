// SvgExportTests.cs
//
// WHAT: checks the SVG export (step 11): the file is valid XML; it has one
// Inkscape layer per date with only the shown date visible; each layer
// colours and labels the provinces as at its date; values are stored as
// data fields; borders are written once; the settings switch dates,
// values, legend, rivers and cities; user words are escaped.
// WHY: the project owner's wish (5 December 2026): "For svg, each date
// should be one layer, and attributes should be stocked in the file."

using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Export;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

/// <summary>Tests of SvgMapWriter, SvgLayerWriter and SvgValueFields.</summary>
public sealed class SvgExportTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private static readonly XNamespace Inkscape = "http://www.inkscape.org/namespaces/inkscape";
    private static readonly XNamespace XLink = "http://www.w3.org/1999/xlink";

    [AvaloniaFact]
    public void Each_date_is_a_layer_and_only_the_shown_one_is_visible()
    {
        ExportTestMap test = new ExportTestMap();
        XDocument file = Parse(SvgMapWriter.Write(test.Scene(), ExportTestMap.Settings(ExportFormat.Svg), "dt-1066"));
        List<XElement> layers = Layers(file);
        Assert.Equal(new[] { "Starting values", "Year 1066", "Year 1204" }, layers.Select(l => (string?)l.Attribute(Inkscape + "label")));
        Assert.Equal(new[] { "display:none", "display:inline", "display:none" }, layers.Select(l => (string?)l.Attribute("style")));
        Assert.Equal("dt-1066", (string?)layers[1].Attribute("data-wb-date-id"));
    }

    [AvaloniaFact]
    public void Each_layer_colours_and_stores_the_values_of_its_date()
    {
        ExportTestMap test = new ExportTestMap();
        XDocument file = Parse(SvgMapWriter.Write(test.Scene(), ExportTestMap.Settings(ExportFormat.Svg), null));
        List<XElement> layers = Layers(file);
        XElement before = ProvinceUse(file, layers[0], test.FirstProvince);
        XElement after = ProvinceUse(file, layers[1], test.FirstProvince);
        Assert.Equal("#C81E1E", (string?)before.Attribute("fill"));
        Assert.Equal("Breton", (string?)before.Attribute("data-culture"));
        Assert.Equal("#1E3CC8", (string?)after.Attribute("fill"));
        Assert.Equal("Norman", (string?)after.Attribute("data-culture"));

        // A province without a value has no field, and the grey of "no value".
        XElement other = ProvinceUse(file, layers[0], test.Editor.Map.Provinces[1].Id);
        Assert.Null(other.Attribute("data-culture"));

        // The city keeps its value too, and its name is escaped safely.
        XElement city = layers[0].Descendants(Svg + "rect").Single(r => (string?)r.Attribute("data-wb-id") == "ct-rennes");
        Assert.Equal("Breton", (string?)city.Attribute("data-culture"));
        Assert.Equal("Rennes & <Co>", (string?)city.Attribute("data-wb-name"));
        Assert.Contains(layers[0].Descendants(Svg + "text"), t => t.Value == "Rennes & <Co>");
    }

    [AvaloniaFact]
    public void Shapes_are_written_once_and_borders_once_each()
    {
        ExportTestMap test = new ExportTestMap();
        XDocument file = Parse(SvgMapWriter.Write(test.Scene(), ExportTestMap.Settings(ExportFormat.Svg), null));
        XElement defs = file.Root!.Element(Svg + "defs")!;
        Assert.Equal(test.Editor.Map.ProvinceCount, defs.Elements(Svg + "path").Count());

        // Every border of a 4 x 3 map belongs to a province: each is drawn once.
        XElement borders = defs.Elements(Svg + "g").Single(g => (string?)g.Attribute("id") == "wb-borders");
        Assert.Equal(test.Editor.Map.Borders.Count, borders.Elements(Svg + "path").Count());
        XElement rivers = defs.Elements(Svg + "g").Single(g => (string?)g.Attribute("id") == "wb-rivers");
        Assert.Single(rivers.Elements(Svg + "path"));

        // Each layer copies every province once.
        foreach (XElement layer in Layers(file))
        {
            Assert.Equal(test.Editor.Map.ProvinceCount, layer.Descendants(Svg + "use").Count(u => ((string?)u.Attribute(XLink + "href"))!.StartsWith("#wb-p")));
        }
    }

    [AvaloniaFact]
    public void Settings_switch_dates_values_and_extras_off()
    {
        ExportTestMap test = new ExportTestMap();
        ExportSettings settings = ExportTestMap.Settings(ExportFormat.Svg) with
        {
            AllDates = false,
            StoreValues = false,
            ShowLegend = false,
            ShowRivers = false,
            ShowCities = false,
        };
        XDocument file = Parse(SvgMapWriter.Write(test.Scene(), settings, "dt-1204"));
        XElement layer = Assert.Single(Layers(file));
        Assert.Equal("Year 1204", (string?)layer.Attribute(Inkscape + "label"));
        Assert.DoesNotContain(file.Descendants(), e => e.Attribute("data-culture") != null);
        Assert.DoesNotContain(file.Descendants(), e => (string?)e.Attribute("class") == "wb-legend");
        Assert.DoesNotContain(file.Descendants(Svg + "rect"), r => r.Attribute("data-wb-id") != null);

        // Without stored values, the outlines still carry each province's ID.
        Assert.All(file.Root!.Element(Svg + "defs")!.Elements(Svg + "path"), p => Assert.NotNull(p.Attribute("data-wb-id")));
        XElement rivers = file.Root!.Element(Svg + "defs")!.Elements(Svg + "g").Single(g => (string?)g.Attribute("id") == "wb-rivers");
        Assert.Empty(rivers.Elements());
    }

    [AvaloniaFact]
    public void The_legend_lists_the_values_with_their_counts()
    {
        ExportTestMap test = new ExportTestMap();
        XDocument file = Parse(SvgMapWriter.Write(test.Scene(), ExportTestMap.Settings(ExportFormat.Svg) with { AllDates = false }, null));
        XElement legend = file.Descendants(Svg + "g").Single(g => (string?)g.Attribute("class") == "wb-legend");
        List<string> words = legend.Elements(Svg + "text").Select(t => t.Value).ToList();
        Assert.Equal("Culture", words[0]);
        Assert.Equal("Starting values", words[1]);

        // Breton: the first province and the city (cities count since step 10c).
        int breton = words.IndexOf("Breton");
        Assert.Equal("2", words[breton + 1]);
        Assert.Contains("(no value)", words);
    }

    [AvaloniaFact]
    public void Only_the_part_on_screen_keeps_only_the_provinces_there()
    {
        ExportTestMap test = new ExportTestMap();
        ExportSettings settings = ExportTestMap.Settings(ExportFormat.Svg) with { Area = new BoundingBox(10, 10, 90, 90), AllDates = false };
        XDocument file = Parse(SvgMapWriter.Write(test.Scene(), settings, null));
        int outlines = file.Root!.Element(Svg + "defs")!.Elements(Svg + "path").Count();
        Assert.InRange(outlines, 1, 4);
    }

    [AvaloniaFact]
    public void A_map_without_dates_has_one_layer_called_Map()
    {
        ExportTestMap test = new ExportTestMap();
        Worldbuilder.Model.MapDocument.MapEditor editor = new Worldbuilder.Model.MapDocument.MapEditor(test.Editor.Map);
        ExportScene scene = new ExportScene(editor.Map, new Rendering.ProvinceShapes(editor.Map), editor.Features, editor.Timed, null, null);
        XDocument file = Parse(SvgMapWriter.Write(scene, ExportTestMap.Settings(ExportFormat.Svg), null));
        XElement layer = Assert.Single(Layers(file));
        Assert.Equal("Map", (string?)layer.Attribute(Inkscape + "label"));
    }

    private static XDocument Parse(string svg)
    {
        // XDocument.Parse throws on any XML mistake: the file must be valid.
        return XDocument.Parse(svg);
    }

    private static List<XElement> Layers(XDocument file)
    {
        return file.Root!.Elements(Svg + "g").Where(g => (string?)g.Attribute(Inkscape + "groupmode") == "layer").ToList();
    }

    // The copy, in a layer, of a province's outline (the outline in the
    // definitions carries the province's ID; the copy points at it).
    private static XElement ProvinceUse(XDocument file, XElement layer, string provinceId)
    {
        XElement outline = file.Root!.Element(Svg + "defs")!.Elements(Svg + "path").Single(p => (string?)p.Attribute("data-wb-id") == provinceId);
        string target = "#" + (string?)outline.Attribute("id");
        return layer.Descendants(Svg + "use").Single(u => (string?)u.Attribute(XLink + "href") == target);
    }
}
