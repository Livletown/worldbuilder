// NameLabelsSpeedTests.cs
//
// WHAT: times the making of the names on the 5,000-province demo map, in
// the Provinces map mode (the worst case: every province is its own
// region with its own name) and in a map mode with a few large regions.
// WHY: names are made again after every edit while they are shown; this
// keeps that cost known and bounded.

using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

public sealed class NameLabelsSpeedTests
{
    [AvaloniaFact]
    public void Names_of_five_thousand_provinces_are_made_in_reasonable_time()
    {
        using (SpeedTestLock.Take())
        {
            MapEditor editor = new MapEditor(DemoMap.Build(100, 50));
            ProvinceShapes shapes = new ProvinceShapes(editor.Map);
            MapPainter painter = new MapPainter { Look = MapLook.Default with { ShowNames = true } };
            Viewport viewport = new Viewport();
            viewport.FitTo(shapes.MapBox()!.Value, 1000, 600, 0);

            long provincesMode = Time(painter, shapes, viewport);
            Assert.True(painter.Names.Count > 1000, "most provinces have a name: " + painter.Names.Count);

            // Ten large regions: a category by column band.
            List<CategoryChoice> choices = new List<CategoryChoice>();
            for (int i = 0; i < 10; i++)
            {
                choices.Add(new CategoryChoice("ch-" + i, "Kingdom " + i, new MapColour((byte)(20 * i), 120, 160)));
            }

            Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-k", "Kingdom", choices))).WasDone);
            Dictionary<string, List<string>> bands = new Dictionary<string, List<string>>();
            foreach (Province province in editor.Map.Provinces)
            {
                Position first = editor.Map.FullLine(editor.Map.GetBorder(province.Rings[0].Steps[0].BorderId))[0];
                string choice = "ch-" + System.Math.Clamp((int)(first.X / 1000), 0, 9);
                if (!bands.TryGetValue(choice, out List<string>? ids))
                {
                    ids = new List<string>();
                    bands.Add(choice, ids);
                }

                ids.Add(province.Id);
            }

            foreach (KeyValuePair<string, List<string>> band in bands)
            {
                editor.Execute(new SetAttributeValueCommand("at-k", band.Value, AttributeValue.FromChoice(band.Key)));
            }

            painter.Colouring = new AttributeColouring(() => editor.Attributes, "at-k");
            long kingdomsMode = Time(painter, shapes, viewport);
            Assert.Equal(10, painter.Names.Count);

            // Generous limits: CI computers are slower and busier than a desk computer.
            Assert.True(provincesMode < 15000, "provinces mode took " + provincesMode + " ms");
            Assert.True(kingdomsMode < 5000, "kingdoms mode took " + kingdomsMode + " ms");
        }
    }

    private static long Time(MapPainter painter, ProvinceShapes shapes, Viewport viewport)
    {
        Stopwatch watch = Stopwatch.StartNew();
        using (RenderTargetBitmap picture = new RenderTargetBitmap(new PixelSize(1000, 600)))
        using (DrawingContext context = picture.CreateDrawingContext())
        {
            painter.PaintNames(context, shapes, viewport, new Size(1000, 600));
        }

        return watch.ElapsedMilliseconds;
    }
}
