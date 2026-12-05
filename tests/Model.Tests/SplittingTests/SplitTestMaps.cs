// SplitTestMaps.cs
//
// WHAT: small maps shared by the splitting tests (step 10d): a 400 x 300
// rectangle with a neighbour, and helpers to plan and apply a split.
//
// WHY: every splitting test starts the same way; writing it once keeps
// each test short and about one rule.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.SplittingTests;

internal static class SplitTestMaps
{
    /// <summary>No rivers.</summary>
    public static readonly IReadOnlyList<IReadOnlyList<Position>> NoRivers = new List<IReadOnlyList<Position>>();

    /// <summary>
    /// An editor with two provinces: "Land" (0,0)-(400,300), renamed, and
    /// its neighbour (400,0)-(600,300). Returns the ID of "Land".
    /// </summary>
    public static string TwoProvinces(MapEditor editor)
    {
        Assert.True(editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 400, 0, 400, 300, 0, 300, 0, 0), 1)).WasDone);
        Assert.True(editor.Execute(new DrawLineCommand(Shapes.Line(400, 0, 600, 0, 600, 300, 400, 300), 1)).WasDone);
        string land = editor.Map.FindProvinceAt(new Position(100, 100))!;
        Assert.True(editor.Execute(new RenameProvinceCommand(land, "Land")).WasDone);
        return land;
    }

    /// <summary>The total area of some provinces.</summary>
    public static double AreaOf(ProvinceMap map, IEnumerable<string> provinceIds)
    {
        double area = 0;
        foreach (string id in provinceIds)
        {
            area += SplitGrid.AreaOf(map.OutlinesOf(id));
        }

        return area;
    }
}
