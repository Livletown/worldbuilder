// CartographySheet.cs
//
// WHAT: everything the Cartography layer shows, worked out and ready to be
// painted: coastlines, strokes in the sea, frame, lines, symbols from back
// to front, texts. The screen, the PNG picture and the SVG file all read
// this one sheet, so they always show the same thing.
//
// WHY IT REMEMBERS: adding one tree must not search the coasts of 5,000
// provinces again. Each part is worked out anew only when something it is
// made from has changed.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>What the Cartography layer shows (see the file header).</summary>
public sealed class CartographySheet
{
    // A coast point may move by this much (compared with a mountain) in the strokes of the sea.
    private const double CoarseError = 0.02;

    // What the parts were last made from.
    private HashSet<string>? water;
    private bool mapChanged = true;
    private double coastUnit;
    private CoastChoice coastChoice;
    private SeaChoice seaChoice;
    private BoundingBox? seaBox;
    private double seaUnit;
    private object? landOfSea;
    private object? landOfRivers;
    private MapFeatures? featuresOfRivers;
    private double riverUnit;

    /// <summary>How the layer looks.</summary>
    public CartographyLook Look { get; private set; } = CartographyLook.Default;

    /// <summary>The usual width of a mountain, in map units.</summary>
    public double Unit { get; private set; } = 25;

    /// <summary>The closed coastlines, exact. A new list each time they change.</summary>
    public IReadOnlyList<List<Position>> Coastlines { get; private set; } = new List<List<Position>>();

    /// <summary>The coastlines with fewer points, for wide soft strokes and small scales.</summary>
    public IReadOnlyList<List<Position>> CoarseCoastlines { get; private set; } = new List<List<Position>>();

    /// <summary>The strokes in the sea along the coasts (empty for plain coasts and ripples, which are traced). A new list each time.</summary>
    public IReadOnlyList<InkStroke> CoastStrokes { get; private set; } = new List<InkStroke>();

    /// <summary>The box inside the frame, or null when there is nothing at all.</summary>
    public BoundingBox? Inner { get; private set; }

    /// <summary>The dots of the open sea, if any. A new list each time they change.</summary>
    public IReadOnlyList<InkStroke> SeaDots { get; private set; } = new List<InkStroke>();

    /// <summary>The waves of the open sea, if any.</summary>
    public IReadOnlyList<DrawnSymbol> SeaWaves { get; private set; } = new List<DrawnSymbol>();

    /// <summary>The wind lines, if any.</summary>
    public IReadOnlyList<InkStroke> WindLines { get; private set; } = new List<InkStroke>();

    /// <summary>The frame, if any.</summary>
    public IReadOnlyList<InkStroke> Frame { get; private set; } = new List<InkStroke>();

    /// <summary>The lines: the map's rivers in ink first, then the drawn lines.</summary>
    public IReadOnlyList<DrawnLine> Lines { get; private set; } = new List<DrawnLine>();

    /// <summary>The symbols, from the furthest north to the furthest south, so that nearer ones cover the ones behind.</summary>
    public IReadOnlyList<DrawnSymbol> Symbols { get; private set; } = new List<DrawnSymbol>();

    /// <summary>The map's cities shown as little towns (empty when the look leaves them as squares).</summary>
    public IReadOnlyList<City> Towns { get; private set; } = new List<City>();

    /// <summary>The texts.</summary>
    public IReadOnlyList<DrawnText> Texts { get; private set; } = new List<DrawnText>();

    /// <summary>The size of a city's little town, compared with a mountain.</summary>
    public const double TownSize = 0.75;

    private IReadOnlyList<DrawnLine> rivers = new List<DrawnLine>();

    /// <summary>Tells the sheet that provinces changed: the coasts are searched again at the next update.</summary>
    public void ForgetCoasts()
    {
        mapChanged = true;
    }

    /// <summary>Brings the sheet up to date.</summary>
    /// <param name="map">The provinces. Only read.</param>
    /// <param name="book">The layer.</param>
    /// <param name="features">The map's rivers and cities.</param>
    /// <param name="waterIds">The provinces that are water, or null for none.</param>
    public void Update(ProvinceMap map, CartographyBook book, MapFeatures features, HashSet<string>? waterIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(features);
        Look = book.Look;
        UpdateCoastlines(map, waterIds);
        Unit = Look.UnitSize > 0 ? Look.UnitSize : UnitOfLand();
        UpdateCoastStrokes();
        UpdateDrawings(book, features);
        UpdateSheetParts(book);
    }

    /// <summary>The usual width of a mountain on a map whose layer has no size yet.</summary>
    private double UnitOfLand()
    {
        BoundingBox? land = SheetDrawings.InnerBox(Coastlines, Array.Empty<Drawing>(), 0);
        return CartographyLook.UnitSizeFor(land ?? new BoundingBox(0, 0, 0, 0));
    }

    private void UpdateCoastlines(ProvinceMap map, HashSet<string>? waterIds)
    {
        HashSet<string> now = waterIds ?? new HashSet<string>();
        if (!mapChanged && water != null && water.SetEquals(now))
        {
            return;
        }

        water = new HashSet<string>(now, StringComparer.Ordinal);
        mapChanged = false;
        Coastlines = LandOutline.Of(map, id => !water.Contains(id));
        coastUnit = 0;  // the strokes along them are out of date
    }

    private void UpdateCoastStrokes()
    {
        if (coastUnit == Unit && coastChoice == Look.Coast)
        {
            return;
        }

        if (coastUnit != Unit)
        {
            CoarseCoastlines = Coarser(Coastlines, Unit * CoarseError);
        }

        coastUnit = Unit;
        coastChoice = Look.Coast;
        CoastStrokes = Look.Coast switch
        {
            CoastChoice.LevelLines => CoastDrawings.LevelLines(CoarseCoastlines, Unit),
            CoastChoice.Strokes => CoastDrawings.ShortStrokes(CoarseCoastlines, Unit),
            _ => new List<InkStroke>(),
        };
    }

    private void UpdateDrawings(CartographyBook book, MapFeatures features)
    {
        Towns = Look.InkFeatures ? features.Cities : new List<City>();
        UpdateRivers(features);
        List<DrawnLine> lines = new List<DrawnLine>(rivers);
        List<DrawnSymbol> symbols = new List<DrawnSymbol>();
        List<DrawnText> texts = new List<DrawnText>();
        foreach (Drawing drawing in book.Drawings)
        {
            switch (drawing)
            {
                case DrawnLine line:
                    lines.Add(line);
                    break;
                case DrawnSymbol symbol:
                    symbols.Add(symbol);
                    break;
                case DrawnText text:
                    texts.Add(text);
                    break;
                default:
                    break;
            }
        }

        foreach (City city in Towns)
        {
            symbols.Add(TownOf(city));
        }

        // Ornaments lie flat on the paper, behind everything that stands on
        // the land. The ID settles ties, so the order is always the same.
        symbols.Sort((first, second) =>
        {
            int byKind = second.IsCentred.CompareTo(first.IsCentred);
            int byPlace = first.Place.Y.CompareTo(second.Place.Y);
            return byKind != 0 ? byKind : byPlace != 0 ? byPlace : string.CompareOrdinal(first.Id, second.Id);
        });
        Lines = lines;
        Symbols = symbols;
        Texts = texts;
    }

    // A city of the map as a symbol. The same city always gets the same drawing.
    private DrawnSymbol TownOf(City city)
    {
        int variant = 0;
        foreach (char letter in city.Id)
        {
            variant = ((variant * 31) + letter) % 1000;
        }

        // The symbol stands ON its place; a little lower, the city's point is in the middle of the houses.
        double size = Unit * TownSize;
        Position foot = new Position(city.Position.X, city.Position.Y + (size * 0.15));
        return new DrawnSymbol(city.Id, "town", foot, size, variant, false, ExtraFields.None);
    }

    // The map's rivers in ink. A river is thin at its source and wide at its
    // mouth: the end nearer to a coast is taken as the mouth.
    private void UpdateRivers(MapFeatures features)
    {
        if (!Look.InkFeatures)
        {
            rivers = new List<DrawnLine>();
            featuresOfRivers = null;
            return;
        }

        if (ReferenceEquals(featuresOfRivers, features) && ReferenceEquals(landOfRivers, CoarseCoastlines) && riverUnit == Unit)
        {
            return;
        }

        featuresOfRivers = features;
        landOfRivers = CoarseCoastlines;
        riverUnit = Unit;
        List<DrawnLine> inked = new List<DrawnLine>();
        foreach (River river in features.Rivers)
        {
            if (river.Line.Count < 2)
            {
                continue;
            }

            List<Position> points = new List<Position>(river.Line);
            if (DistanceToCoast(points[0]) < DistanceToCoast(points[^1]))
            {
                points.Reverse();
            }

            inked.Add(new DrawnLine(river.Id, "river", points, Unit, ExtraFields.None));
        }

        rivers = inked;
    }

    private double DistanceToCoast(Position place)
    {
        double nearest = double.MaxValue;
        foreach (List<Position> ring in CoarseCoastlines)
        {
            foreach (Position point in ring)
            {
                nearest = Math.Min(nearest, SegmentMath.Distance(point, place));
            }
        }

        return nearest;
    }

    // The parts that depend on the size of the whole sheet.
    private void UpdateSheetParts(CartographyBook book)
    {
        Inner = SheetDrawings.InnerBox(CoarseCoastlines, book.Drawings, Unit);
        if (Inner == null)
        {
            SeaDots = new List<InkStroke>();
            SeaWaves = new List<DrawnSymbol>();
            WindLines = new List<InkStroke>();
            Frame = new List<InkStroke>();
            seaBox = null;
            return;
        }

        BoundingBox inner = Inner.Value;
        WindLines = Look.WindLines ? SheetDrawings.WindLines(inner, book.Drawings, Unit) : new List<InkStroke>();
        bool sameSea = seaBox == Inner && seaUnit == Unit && seaChoice == Look.Sea && ReferenceEquals(landOfSea, CoarseCoastlines);
        if (!sameSea)
        {
            seaBox = Inner;
            seaUnit = Unit;
            seaChoice = Look.Sea;
            landOfSea = CoarseCoastlines;
            SeaDots = Look.Sea == SeaChoice.Dots ? SheetDrawings.Dots(inner, Unit) : new List<InkStroke>();
            SeaWaves = Look.Sea == SeaChoice.Waves ? SheetDrawings.Waves(inner, CoarseCoastlines, Unit) : new List<DrawnSymbol>();
        }

        if (!Look.Frame)
        {
            Frame = new List<InkStroke>();
        }
        else if (!sameSea || Frame.Count == 0)
        {
            Frame = SheetDrawings.Frame(inner, Unit);
        }
    }

    private static List<List<Position>> Coarser(IReadOnlyList<List<Position>> rings, double error)
    {
        List<List<Position>> coarser = new List<List<Position>>();
        foreach (List<Position> ring in rings)
        {
            // The simplifier knows a closed line by its first point given again at the end.
            List<Position> closed = new List<Position>(ring) { ring[0] };
            List<Position> simple = LineSimplifier.Simplify(closed, error);
            simple.RemoveAt(simple.Count - 1);
            coarser.Add(simple);
        }

        return coarser;
    }
}
