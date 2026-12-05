// TestMaps.cs
//
// WHAT: small helpers shared by the storage tests: where the sample files
// are, and how to build a tiny valid map in code.

using System;
using System.IO;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

internal static class TestMaps
{
    /// <summary>Folder of the copies of samples/*.map.json (see the .csproj).</summary>
    public static string SamplesFolder
    {
        get { return Path.Combine(AppContext.BaseDirectory, "samples"); }
    }

    /// <summary>Folder of the copies of TestFiles/*.json.</summary>
    public static string TestFilesFolder
    {
        get { return Path.Combine(AppContext.BaseDirectory, "TestFiles"); }
    }

    /// <summary>
    /// A triangle province with one wiggly, styled border and a name with
    /// accents. Uses random IDs, like maps made by the app.
    /// </summary>
    public static Map Triangle()
    {
        MapPoint a = new MapPoint(StableIds.NewPointId(), new Position(0, 0));
        MapPoint b = new MapPoint(StableIds.NewPointId(), new Position(100.125, 0));
        MapPoint c = new MapPoint(StableIds.NewPointId(), new Position(0, 0.1 + 0.2)); // 0.30000000000000004
        Border ab = new Border(StableIds.NewBorderId(), a.Id, b.Id, new[] { new Position(33.3, -4.75), new Position(66.6, 3e-7) });
        Border bc = new Border(StableIds.NewBorderId(), b.Id, c.Id, new Position[0]);
        Border ca = new Border(StableIds.NewBorderId(), c.Id, a.Id, new Position[0]);
        BorderRecipe recipe = new BorderRecipe(ab.Id, new[] { a.Position, b.Position }, "fjord-coast", 2, 0.75, -123456);
        ProvinceRing ring = new ProvinceRing(new[]
        {
            new BorderStep(ab.Id, false),
            new BorderStep(bc.Id, false),
            new BorderStep(ca.Id, false),
        });
        Province province = new Province(StableIds.NewProvinceId(), "Île-de-Brume \"the misty\"", new[] { ring });
        return new Map(new[] { a, b, c }, new[] { ab, bc, ca }, new[] { recipe }, new[] { province });
    }
}
