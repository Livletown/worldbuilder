// ExportTestMap.cs
//
// WHAT: a small map for the export tests: 4 by 3 provinces, a "Culture"
// attribute (Breton red, Norman blue), two dates (1066, 1204), a city and
// a river. The first province is Breton from the start and Norman from
// 1066 on; the city is Breton from the start.
// WHY: one shared map keeps each test short and makes "the colour changes
// with the date" easy to check.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ExportTests;

/// <summary>The export tests' map (see the file header).</summary>
internal sealed class ExportTestMap
{
    public static readonly MapColour Red = new MapColour(0xC8, 0x1E, 0x1E);
    public static readonly MapColour Blue = new MapColour(0x1E, 0x3C, 0xC8);

    public ExportTestMap()
    {
        Editor = new MapEditor(DemoMap.Build(4, 3));
        FirstProvince = Editor.Map.Provinces[0].Id;
        Culture = AttributeDefinition.MakeCategory("at-culture", "Culture", new[]
        {
            new CategoryChoice("ch-breton", "Breton", Red),
            new CategoryChoice("ch-norman", "Norman", Blue),
        });
        Assert.True(Editor.Execute(new CreateAttributeCommand(Culture)).WasDone);
        Assert.True(Editor.Execute(new AddCityCommand(new City("ct-rennes", "Rennes & <Co>", new Position(150, 150)))).WasDone);
        Assert.True(Editor.Execute(new SetAttributeValueCommand(Culture.Id, new[] { FirstProvince, "ct-rennes" },
            AttributeValue.FromChoice("ch-breton"), Editor.Features)).WasDone);
        Assert.True(Editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066))).WasDone);
        Assert.True(Editor.Execute(new AddDateCommand(new HistoryDate("dt-1204", "Year 1204", 1204))).WasDone);
        Editor.ShowDate("dt-1066");
        Assert.True(Editor.Execute(new SetAttributeValueCommand(Culture.Id, new[] { FirstProvince }, AttributeValue.FromChoice("ch-norman"))).WasDone);
        Editor.ShowDate(null);
        Features = new MapFeatures(
            new[] { new River("rv-aulne", "Aulne", new List<Position> { new Position(20, 20), new Position(380, 280) }, null, RiverEffects.None) },
            Editor.Features.Cities);
    }

    public MapEditor Editor { get; }

    public string FirstProvince { get; }

    public AttributeDefinition Culture { get; }

    /// <summary>The editor's city plus one river.</summary>
    public MapFeatures Features { get; }

    /// <summary>A scene in the Culture map mode (or plain provinces when asked).</summary>
    public ExportScene Scene(bool plain = false)
    {
        ProvinceShapes shapes = new ProvinceShapes(Editor.Map);
        return new ExportScene(Editor.Map, shapes, Features, Editor.Timed, plain ? null : Culture.Id, null);
    }

    /// <summary>Default settings with a format and width.</summary>
    public static ExportSettings Settings(ExportFormat format, int width = 800)
    {
        return ExportSettings.Default with { Format = format, Width = width };
    }
}
