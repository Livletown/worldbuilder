// VassalLookTests.cs
//
// WHAT: tests of the pictures of vassals (format 1.33): stripes of the
// overlord's colour, a shade of it, and names in italic with the overlord
// in brackets, on screen and in the SVG export. Also writes
// artifacts/visual-tests/vassals-*.png to look at.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

public sealed class VassalLookTests
{
    private static readonly MapColour Blue = new MapColour(0x4F, 0x86, 0xC6);
    private static readonly MapColour Yellow = new MapColour(200, 200, 90);
    private static readonly Size Screen = new Size(1200, 900);

    // France with two vassals, Burgundy and Brittany; England alone.
    private static MapEditor Realms(LinkColouring colouring, bool named)
    {
        MapEditor editor = NameLabelsTests.ReligionIsland();
        AttributeDefinition states = AttributeDefinition.MakeStates("at-s", "Realms", new[] { new LinkKind("lk-v", "Vassal", colouring, named) }, new[]
        {
            new PoliticalState("st-france", "France", Blue, null, null),
            new PoliticalState("st-burgundy", "Burgundy", Yellow, "st-france", "lk-v"),
            new PoliticalState("st-brittany", "Brittany", new MapColour(90, 180, 90), "st-france", "lk-v"),
            new PoliticalState("st-england", "England", new MapColour(0xD0, 0x8A, 0x80), null, null),
        });
        Assert.True(editor.Execute(new CreateAttributeCommand(states)).WasDone);
        Dictionary<string, string> stateOf = new Dictionary<string, string>
        {
            ["ch-catholic"] = "st-france", ["ch-orthodox"] = "st-burgundy", ["ch-ashari"] = "st-brittany",
            ["ch-insular"] = "st-england", ["ch-tengri"] = "st-england",
        };
        foreach (KeyValuePair<string, string> pair in stateOf)
        {
            List<string> ids = new List<string>();
            foreach (Province province in editor.Map.Provinces)
            {
                if (editor.Attributes.ValueOf("at-religion", province.Id)!.ChoiceId == pair.Key)
                {
                    ids.Add(province.Id);
                }
            }

            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", ids, AttributeValue.FromState(pair.Value))).WasDone);
        }

        return editor;
    }

    private static MapPainter PainterOf(MapEditor editor)
    {
        return new MapPainter
        {
            Colouring = new AttributeColouring(() => editor.Attributes, "at-s", "depth-0"),
            Look = MapLook.Default with { ShowNames = true, Borders = BorderDisplay.FaintProvinces },
        };
    }

    private static RenderTargetBitmap Picture(MapPainter painter, ProvinceShapes shapes)
    {
        Viewport viewport = new Viewport();
        viewport.FitTo(shapes.MapBox()!.Value, Screen.Width, Screen.Height, 20);
        RenderTargetBitmap picture = new RenderTargetBitmap(new PixelSize(1200, 900));
        using (DrawingContext context = picture.CreateDrawingContext())
        {
            painter.PaintMap(context, shapes, viewport, Screen);
            painter.PaintNames(context, shapes, viewport, Screen);
        }

        return picture;
    }

    [AvaloniaTheory]
    [InlineData(LinkColouring.OwnColourStriped, false, "vassals-striped.png")]
    [InlineData(LinkColouring.OwnColourStriped, true, "vassals-striped-named.png")]
    [InlineData(LinkColouring.UpperShade, true, "vassals-shade-named.png")]
    public void Vassals_are_drawn_as_their_kind_of_link_asks(LinkColouring colouring, bool named, string file)
    {
        MapEditor editor = Realms(colouring, named);
        ProvinceShapes shapes = new ProvinceShapes(editor.Map);
        MapPainter painter = PainterOf(editor);
        using (RenderTargetBitmap picture = Picture(painter, shapes))
        {
            MapImages.Save(picture, file);
        }

        AttributeColouring mode = (AttributeColouring)painter.Colouring;
        foreach (Province province in editor.Map.Provinces)
        {
            string state = editor.Attributes.ValueOf("at-s", province.Id)!.ChoiceId!;
            bool vassal = state == "st-burgundy" || state == "st-brittany";
            Assert.Equal(vassal && colouring == LinkColouring.OwnColourStriped, mode.StripesOf(province) != null);
            Assert.Equal(vassal && named, mode.IsItalicRegion(mode.RegionKeyOf(province.Id)!));
        }

        Dictionary<string, double> sizes = new Dictionary<string, double>();
        foreach (PlacedLabel label in NameLabels.Place(shapes, mode, painter.Look))
        {
            sizes[label.Key + " " + label.Text] = label.Placement.Size;
        }

        // The overlord is a line of its own under the name, in smaller letters.
        Assert.Contains("s:st-france FRANCE", sizes.Keys);
        Assert.Contains("s:st-burgundy BURGUNDY", sizes.Keys);
        Assert.Equal(named, sizes.ContainsKey("s:st-burgundy (FRANCE)"));
        if (named)
        {
            Assert.Equal(sizes["s:st-burgundy BURGUNDY"] * LabelLines.BracketLineSize, sizes["s:st-burgundy (FRANCE)"], 6);
        }
    }

    [AvaloniaFact]
    public void Substates_written_over_the_overlords_colour_can_name_it_too()
    {
        MapEditor editor = Realms(LinkColouring.UpperColour, true);
        ProvinceShapes shapes = new ProvinceShapes(editor.Map);
        SubstateNaming naming = new SubstateNaming(() => editor.Attributes, () => editor.Characters, () => null, "at-s", "depth-0",
            new SubstateLook { Shown = true });
        Assert.True(naming.IsItalicRegion("st-burgundy"));
        Assert.False(naming.IsItalicRegion("st-france"));
        List<PlacedLabel> labels = NameLabels.Place(shapes, naming, MapPainter.SubstateLookOf(MapLook.Default));
        Assert.Contains(labels, label => label.Text == "Burgundy");
        Assert.Contains(labels, label => label.Key == "st-burgundy" && label.Text == "(France)");
    }

    [AvaloniaFact]
    public void The_SVG_export_stripes_vassals_and_writes_their_names_in_italic()
    {
        MapEditor editor = Realms(LinkColouring.OwnColourStriped, true);
        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, "at-s", "depth-0")
        {
            Look = MapLook.Default with { ShowNames = true, SmallestPixels = 4 }, Characters = editor.Characters,
        };
        string svg = SvgMapWriter.Write(scene, ExportSettings.Default with { Format = ExportFormat.Svg, Width = 1200, ShowLegend = false }, null);
        System.Xml.Linq.XDocument.Parse(svg);
        Assert.Contains("<pattern id=\"wb-stripes", svg);
        foreach (string line in new[] { ">BURGUNDY<", ">(FRANCE)<" })
        {
            int name = svg.IndexOf(line, System.StringComparison.Ordinal);
            Assert.True(name > 0, line);
            Assert.Contains("font-style=\"italic\"", svg.Substring(svg.LastIndexOf("<text ", name, System.StringComparison.Ordinal), 200));
        }

        int france = svg.IndexOf(">FRANCE<", System.StringComparison.Ordinal);
        string franceText = svg.Substring(svg.LastIndexOf("<text ", france, System.StringComparison.Ordinal), 60);
        Assert.DoesNotContain("italic", franceText);
    }
}
