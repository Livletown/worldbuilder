// SubstateNamesDrawingTests.cs
//
// WHAT: tests of substates named over the colour of their top state
// (0.50.0): each vassal's area gets its name and its attributes, the fills
// stay the top state's, nothing is written without the choice, names follow
// a change of values, and the PNG and SVG exports write the same names.
// Also writes artifacts/visual-tests/substate-names.png to look at.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

public sealed class SubstateNamesDrawingTests
{
    private static readonly MapColour Blue = new MapColour(0x7F, 0xA6, 0xD6);
    private static readonly MapColour Red = new MapColour(0xD0, 0x8A, 0x80);
    private static readonly Size Screen = new Size(1200, 900);

    // The island of NameLabelsTests: three areas in France (France itself, Burgundy, Brittany), two in England (England, Wales).
    private static MapEditor Realms()
    {
        MapEditor editor = NameLabelsTests.ReligionIsland();
        AttributeDefinition states = AttributeDefinition.MakeStates("at-s", "Realms", new[] { new LinkKind("lk-v", "Vassal", true) }, new[]
        {
            new PoliticalState("st-france", "Kingdom of France", Blue, null, null),
            new PoliticalState("st-burgundy", "Burgundy", new MapColour(200, 200, 90), "st-france", "lk-v"),
            new PoliticalState("st-brittany", "Brittany", new MapColour(90, 200, 90), "st-france", "lk-v"),
            new PoliticalState("st-england", "England", Red, null, null),
            new PoliticalState("st-wales", "Wales", new MapColour(90, 90, 90), "st-england", "lk-v"),
        });
        Assert.True(editor.Execute(new CreateAttributeCommand(states)).WasDone);
        Dictionary<string, string> stateOf = new Dictionary<string, string>
        {
            ["ch-catholic"] = "st-france", ["ch-orthodox"] = "st-burgundy", ["ch-ashari"] = "st-brittany",
            ["ch-insular"] = "st-england", ["ch-tengri"] = "st-wales",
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

        AttributeDefinition system = AttributeDefinition.MakeCategory("at-system", "Political system", new[]
        {
            new CategoryChoice("cs-m", "Monarchy", Blue), new CategoryChoice("cs-r", "Republic", Red),
        });
        Assert.True(editor.Execute(new AddStateAttributeCommand(system)).WasDone);
        Assert.True(editor.Execute(new SetStateValueCommand("st-burgundy", "at-system", null, AttributeValue.FromChoice("cs-r"))).WasDone);
        Assert.True(editor.Execute(new SetStateValueCommand("st-brittany", "at-system", null, AttributeValue.FromChoice("cs-m"))).WasDone);
        return editor;
    }

    private static MapPainter PainterOf(MapEditor editor, SubstateLook? choices)
    {
        return new MapPainter
        {
            Colouring = new AttributeColouring(() => editor.Attributes, "at-s", "depth-0"),
            Look = MapLook.Default with { ShowNames = true },
            Substates = choices == null ? null : new SubstateNaming(() => editor.Attributes, () => editor.Characters, () => null, "at-s", "depth-0", choices),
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

    [AvaloniaFact]
    public void Vassals_are_named_with_their_attribute_over_the_top_states_colour()
    {
        MapEditor editor = Realms();
        ProvinceShapes shapes = new ProvinceShapes(editor.Map);
        MapPainter painter = PainterOf(editor, new SubstateLook { Shown = true, Attributes = new[] { "at-system" } });
        using (RenderTargetBitmap picture = Picture(painter, shapes))
        {
            MapImages.Save(picture, "substate-names.png");
        }

        // The colours are the top states'.
        foreach (Province province in editor.Map.Provinces)
        {
            Color colour = painter.Colouring.ColourOf(province);
            Assert.True(colour == Color.FromRgb(Blue.Red, Blue.Green, Blue.Blue) || colour == Color.FromRgb(Red.Red, Red.Green, Red.Blue));
        }

        // The same names as the map mode and the export would place them.
        List<string> texts = new List<string>();
        foreach (PlacedLabel label in NameLabels.Place(shapes, painter.Substates!, MapPainter.SubstateLookOf(painter.Look)))
        {
            texts.Add(label.Text);
        }

        Assert.Contains("Burgundy", texts);
        Assert.Contains("Republic", texts);
        Assert.Contains("Brittany", texts);
        Assert.Contains("Monarchy", texts);
        Assert.Contains("Wales", texts);
        Assert.DoesNotContain("Kingdom of France", texts);
        Assert.Equal(texts.Count, painter.SubstateLabels.Count);
        Assert.True(painter.SubstateLabels.LastDrawnCount > 0);
        Assert.True(painter.Names.LastDrawnCount > 0, "the top states' names stay, paler");
    }

    [AvaloniaFact]
    public void Nothing_is_written_without_the_choice_and_names_follow_the_values()
    {
        MapEditor editor = Realms();
        ProvinceShapes shapes = new ProvinceShapes(editor.Map);
        MapPainter without = PainterOf(editor, null);
        using (Picture(without, shapes))
        {
            Assert.Equal(0, without.SubstateLabels.Count);
        }

        MapPainter painter = PainterOf(editor, new SubstateLook { Shown = true });
        using (Picture(painter, shapes))
        {
        }

        int before = painter.SubstateLabels.Count;
        List<string> all = new List<string>();
        foreach (Province province in editor.Map.Provinces)
        {
            all.Add(province.Id);
        }

        Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", all, AttributeValue.FromState("st-wales"))).WasDone);
        using (Picture(painter, shapes))
        {
        }

        Assert.True(before >= 3);
        Assert.Equal(1, painter.SubstateLabels.Count);

        // No substate left: the top state's name is drawn as if the choice were off, not paler.
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", all, AttributeValue.FromState("st-england"))).WasDone);
        using (RenderTargetBitmap with = Picture(painter, shapes))
        using (RenderTargetBitmap plain = Picture(without, shapes))
        {
            Assert.Equal(0, painter.SubstateLabels.Count);
            for (int x = 0; x < 1200; x += 25)
            {
                for (int y = 0; y < 900; y += 25)
                {
                    Assert.Equal(MapImages.PixelAt(plain, x, y), MapImages.PixelAt(with, x, y));
                }
            }
        }
    }

    [AvaloniaFact]
    public void Exports_write_the_substates_only_when_the_look_asks()
    {
        MapEditor editor = Realms();
        ProvinceShapes shapes = new ProvinceShapes(editor.Map);
        MapLook look = MapLook.Default with { SmallestPixels = 4, Substates = new SubstateLook { Shown = true, Attributes = new[] { "at-system" } } };
        ExportScene SceneWith(MapLook used, string attributeId, string? level)
        {
            return new ExportScene(editor.Map, shapes, editor.Features, editor.Timed, attributeId, level) { Look = used, Characters = editor.Characters };
        }

        ExportSettings svgSettings = ExportSettings.Default with { Format = ExportFormat.Svg, Width = 1200, ShowLegend = false };
        string svg = SvgMapWriter.Write(SceneWith(look, "at-s", "depth-0"), svgSettings, null);
        System.Xml.Linq.XDocument.Parse(svg);
        Assert.Contains("Burgundy</textPath>", svg);
        Assert.Contains("Republic</textPath>", svg);
        Assert.Contains("id=\"wb-substate-0-0\"", svg);
        Assert.DoesNotContain("KINGDOM OF FRANCE", svg);  // ShowNames is off: only the substates

        Assert.DoesNotContain("wb-substate", SvgMapWriter.Write(SceneWith(MapLook.Default, "at-s", "depth-0"), svgSettings, null));
        Assert.DoesNotContain("wb-substate", SvgMapWriter.Write(SceneWith(look, "at-religion", null), svgSettings, null));

        ExportSettings png = ExportSettings.Default with { Width = 600, ShowLegend = false };
        Assert.NotEqual(PngMapPainter.Export(SceneWith(MapLook.Default, "at-s", "depth-0"), png, null),
            PngMapPainter.Export(SceneWith(look, "at-s", "depth-0"), png, null));
    }
}
