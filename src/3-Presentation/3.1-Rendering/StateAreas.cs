// StateAreas.cs
//
// WHAT: the whole territory of each state shown by a map mode of states:
// which provinces it has, the box around them all, and one drawable shape
// made of all their outlines. A flag is laid over the box and cut to
// the shape (MapPainterFlags.cs).
//
// WHY ONE SHAPE PER STATE, NOT ONE PER PROVINCE: cutting a picture to a
// shape is slow, so it is done once per state instead of once for each of
// its hundreds of provinces. It also leaves no thin lines between provinces.
//
// WHY KEPT, AND WHEN MADE AGAIN: finding every state's provinces reads the
// whole map, too slow to repeat for each pan or zoom. It is done again only
// when the provinces, the values or the map mode changed (the same test as
// NameLabels.cs). A state's shape is made the first time it is drawn at a
// level of detail, and a few levels are kept (as for provinces).
//
// KNOWN LIMIT: any edit or painted value makes every visible state's shape
// again, not only the changed state's (about 0.1 s on 5,000 provinces).

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Finds and keeps the territory of each state shown (see the file header).</summary>
internal sealed class StateAreas
{
    private Dictionary<string, StateArea> areas = new Dictionary<string, StateArea>(StringComparer.Ordinal);

    // What the kept areas were made from (compared by reference).
    private ProvinceShapes? madeFromShapes;
    private long madeFromVersion = -1;
    private IRegionNaming? madeFromNaming;
    private object? madeFromValues;

    /// <summary>The territory of every state the map mode shows, by state ID (none when it does not show states).</summary>
    /// <param name="shapes">The prepared provinces.</param>
    /// <param name="naming">The shown map mode.</param>
    /// <returns>The areas; the caller must not change the dictionary.</returns>
    public IReadOnlyDictionary<string, StateArea> For(ProvinceShapes shapes, IRegionNaming naming)
    {
        object? values = naming.ValuesVersion;
        bool upToDate = ReferenceEquals(shapes, madeFromShapes) && shapes.Version == madeFromVersion
            && ReferenceEquals(naming, madeFromNaming) && ReferenceEquals(values, madeFromValues);
        if (!upToDate)
        {
            areas = Find(shapes, naming);
            madeFromShapes = shapes;
            madeFromVersion = shapes.Version;
            madeFromNaming = naming;
            madeFromValues = values;
        }

        return areas;
    }

    private static Dictionary<string, StateArea> Find(ProvinceShapes shapes, IRegionNaming naming)
    {
        Dictionary<string, StateArea> found = new Dictionary<string, StateArea>(StringComparer.Ordinal);
        foreach (Province province in shapes.Map.Provinces)
        {
            string? key = shapes.Has(province.Id) ? naming.RegionKeyOf(province.Id) : null;
            string? stateId = key == null ? null : naming.StateIdOfRegion(key);
            if (stateId == null)
            {
                continue;
            }

            BoundingBox box = shapes.BoxOf(province.Id);
            if (!found.TryGetValue(stateId, out StateArea? area))
            {
                area = new StateArea(box);
                found.Add(stateId, area);
            }

            area.Add(province.Id, box);
        }

        return found;
    }
}

/// <summary>One state's territory (see the file header).</summary>
internal sealed class StateArea
{
    private readonly List<string> provinceIds = new List<string>();
    private readonly Dictionary<int, Geometry> shapeByLevel = new Dictionary<int, Geometry>();

    /// <summary>Starts an area with the box of its first province.</summary>
    /// <param name="firstBox">That province's box.</param>
    public StateArea(BoundingBox firstBox)
    {
        Box = firstBox;
    }

    /// <summary>The box around all the state's provinces, in map units.</summary>
    public BoundingBox Box { get; private set; }

    /// <summary>The state's provinces (at least one).</summary>
    public IReadOnlyList<string> ProvinceIds
    {
        get { return provinceIds; }
    }

    /// <summary>Adds a province to the territory.</summary>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="box">Its box.</param>
    public void Add(string provinceId, BoundingBox box)
    {
        provinceIds.Add(provinceId);
        Box = new BoundingBox(
            Math.Min(Box.MinX, box.MinX), Math.Min(Box.MinY, box.MinY),
            Math.Max(Box.MaxX, box.MaxX), Math.Max(Box.MaxY, box.MaxY));
    }

    /// <summary>The territory as one drawable shape at a level of detail (made on first use, then kept).</summary>
    /// <param name="shapes">The prepared provinces.</param>
    /// <param name="level">The level of detail (see <see cref="DetailLevels"/>).</param>
    /// <returns>The shape, in map units.</returns>
    public Geometry ShapeAt(ProvinceShapes shapes, int level)
    {
        if (!shapeByLevel.TryGetValue(level, out Geometry? shape))
        {
            if (shapeByLevel.Count >= DetailLevels.KeptPerShape)
            {
                shapeByLevel.Remove(DetailLevels.FarthestFrom(shapeByLevel.Keys, level));
            }

            shape = shapes.JoinedGeometry(provinceIds, level);
            shapeByLevel.Add(level, shape);
        }

        return shape;
    }
}
