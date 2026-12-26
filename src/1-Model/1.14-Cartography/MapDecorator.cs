// MapDecorator.cs
//
// WHAT: decorates a whole map at once. On land: chains of mountains with
// hills at their feet, woods and lone trees. At sea: a compass rose in the
// widest free place, then ships and monsters here and there.
//
// WHY: a map needs hundreds of drawings before it looks like an old one.
// This gives a first picture that the user then corrects by hand.
//
// HOW THE LAND IS CHOSEN: with smooth noise (subset 1.2). Where one noise
// passes through zero it draws long winding lines: they become the mountain
// chains (F. K. Musgrave's "ridged" noise, in "Texturing and Modeling: A
// Procedural Approach"). A second noise breaks the chains into pieces, and
// a third one chooses the woods. Nothing is known about the real relief of
// the user's world: the result is only decoration.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Cartography;

/// <summary>Decorates a whole map at once (see the file header).</summary>
public static class MapDecorator
{
    // The length of one swing of the noises, compared with a mountain.
    private const double Swing = 6.5;

    // How far apart ships and monsters are, compared with a mountain.
    private const double SeaSpacing = 5.5;

    // What sails or swims in the open sea, in each style. Listed twice = twice as frequent.
    private static readonly string[] SeaKinds = { "ship", "ship", "boat", "serpent", "whale", "kraken", "fish" };
    private static readonly string[] MedievalSeaKinds = { "old-ship", "old-ship", "old-siren", "old-serpent", "old-fish", "old-waves", "old-waves" };

    /// <summary>Drawings for the land: mountains, hills, woods, trees.</summary>
    /// <param name="land">The box round the land.</param>
    /// <param name="isLand">Says whether a place is land.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <param name="existing">The drawings already there (cities included): nothing is put on them.</param>
    /// <param name="seed">Any number; the same one gives the same picture.</param>
    /// <param name="style">The style of the symbols; the user's own pictures say nothing of mountains or ships, so they count as Engraved.</param>
    /// <returns>The new drawings (none when the land is full).</returns>
    public static IReadOnlyList<DrawnSymbol> Land(BoundingBox land, Func<Position, bool> isLand, double mountainSize, IEnumerable<Drawing> existing, int seed,
        SymbolStyle style = SymbolStyle.Engraved)
    {
        ArgumentNullException.ThrowIfNull(isLand);
        ArgumentNullException.ThrowIfNull(existing);
        List<Drawing> drawn = new List<Drawing>(existing);
        List<BoundingBox> texts = TextBoxes(drawn);
        ulong key = unchecked((ulong)seed * 3);
        double swing = mountainSize * Swing;

        // How near a chain a place is: 0 on its crest. Far away where the chains are broken.
        double FromCrest(Position place)
        {
            double broken = SmoothNoise.Plane(key + 1, place.X / swing, place.Y / swing);
            return broken < -0.05 ? 9 : Math.Abs(SmoothNoise.Plane(key, place.X / swing, place.Y / swing));
        }

        double Wood(Position place)
        {
            return SmoothNoise.Plane(key + 2, place.X / (swing * 0.6), place.Y / (swing * 0.6));
        }

        // Blue shapes drawn with the pen are lakes: no tree grows in them.
        List<DrawnLine> lakes = drawn.OfType<DrawnLine>().Where(line => line.Filled && line.Colour == PenColour.Blue).ToList();
        bool IsDryLand(Position place)
        {
            return isLand(place) && !lakes.Exists(lake => PolygonMath.Contains(new[] { lake.Points }, place));
        }

        // A mountain needs land under both ends of its foot; and no symbol hides a text.
        bool Fits(Position place, double half)
        {
            return IsDryLand(new Position(place.X - half, place.Y)) && IsDryLand(new Position(place.X + half, place.Y))
                && IsDryLand(new Position(place.X, place.Y - half)) && !IsInside(texts, place);
        }

        List<DrawnSymbol> added = new List<DrawnSymbol>();
        void Spread(string[] kinds, double density, Func<Position, bool> chosen, double half)
        {
            List<SymbolKind> found = new List<SymbolKind>();
            foreach (string kind in kinds)
            {
                found.Add(SymbolKind.Find(kind)!);
            }

            SymbolScatter scatter = new SymbolScatter(found, mountainSize, density, drawn, seed);
            scatter.Fill(land, place => chosen(place) && Fits(place, half * mountainSize));
            added.AddRange(scatter.Placed);
            drawn.AddRange(scatter.Placed);
        }

        bool old = style == SymbolStyle.Medieval;
        Spread(new[] { old ? "old-mountain" : "mountain" }, 1.1, place => FromCrest(place) < 0.1, 0.5);
        Spread(old ? new[] { "old-hills", "old-hill" } : new[] { "hill" }, 0.8, place => FromCrest(place) < 0.24, 0.4);
        Spread(old ? new[] { "old-wood" } : new[] { "wood", "wood", "fir-wood" }, 0.9, place => Wood(place) > 0.3, 0.45);
        Spread(old ? new[] { "old-tree", "old-tree", "old-fir" } : new[] { "tree", "tree", "fir" }, 0.12, place => Wood(place) > -0.1, 0.2);
        return added;
    }

    /// <summary>Drawings for the open sea: a compass rose, ships, monsters.</summary>
    /// <param name="sheet">The box inside the map's frame.</param>
    /// <param name="isLand">Says whether a place is land.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units.</param>
    /// <param name="existing">The drawings already there: nothing is put near them, and there is one compass at most.</param>
    /// <param name="seed">Any number; the same one gives the same picture.</param>
    /// <param name="style">The style of the symbols; the user's own pictures say nothing of mountains or ships, so they count as Engraved.</param>
    /// <returns>The new drawings (none when there is no room).</returns>
    public static IReadOnlyList<DrawnSymbol> Sea(BoundingBox sheet, Func<Position, bool> isLand, double mountainSize, IEnumerable<Drawing> existing, int seed,
        SymbolStyle style = SymbolStyle.Engraved)
    {
        ArgumentNullException.ThrowIfNull(isLand);
        ArgumentNullException.ThrowIfNull(existing);
        bool old = style == SymbolStyle.Medieval;
        string[] kinds = old ? MedievalSeaKinds : SeaKinds;
        bool hasCompass = false;
        List<BoundingBox> taken = new List<BoundingBox>();
        foreach (Drawing drawing in existing)
        {
            taken.Add(drawing.Box);
            hasCompass = hasCompass || (drawing is DrawnSymbol symbol && symbol.Kind is "compass" or "old-rose");
        }

        List<(Position Place, double Room)> places = FreePlaces(sheet, isLand, taken, mountainSize);
        SeededRandom random = new SeededRandom(seed, 47);
        List<DrawnSymbol> added = new List<DrawnSymbol>();
        if (!hasCompass && places.Count > 0)
        {
            (Position Place, double Room) widest = places[0];
            foreach ((Position Place, double Room) candidate in places)
            {
                widest = candidate.Room > widest.Room ? candidate : widest;
            }

            SymbolKind compass = SymbolKind.Find(old ? "old-rose" : "compass")!;
            double size = Math.Min(compass.Size * mountainSize, widest.Room * 1.7);
            if (size > mountainSize * 1.5)
            {
                added.Add(New(compass, widest.Place, size, random));
            }
        }

        // The other places, in a random order; each one used keeps the next ones away.
        while (places.Count > 0 && added.Count < 60)
        {
            int index = random.NextInt(places.Count);
            (Position place, double room) = places[index];
            places[index] = places[^1];
            places.RemoveAt(places.Count - 1);
            SymbolKind kind = SymbolKind.Find(kinds[random.NextInt(kinds.Length)])!;
            double size = kind.Size * mountainSize * random.NextBetween(0.9, 1.1);
            if (room > size * 0.75 && IsFarFrom(added, place, mountainSize * SeaSpacing))
            {
                added.Add(New(kind, new Position(place.X, place.Y + (size * 0.4)), size, random));
            }
        }

        return added;
    }

    // Places of the sea, on a grid, each with the distance to the nearest land, drawing or edge.
    private static List<(Position Place, double Room)> FreePlaces(BoundingBox sheet, Func<Position, bool> isLand, List<BoundingBox> taken, double mountainSize)
    {
        double width = sheet.MaxX - sheet.MinX;
        double height = sheet.MaxY - sheet.MinY;
        double step = Math.Max(mountainSize, Math.Sqrt(width * height / 3000));
        List<(Position Place, double Room)> places = new List<(Position Place, double Room)>();
        for (double y = sheet.MinY + step; y < sheet.MaxY; y += step)
        {
            for (double x = sheet.MinX + step; x < sheet.MaxX; x += step)
            {
                Position place = new Position(x, y);
                double room = Math.Min(Math.Min(x - sheet.MinX, sheet.MaxX - x), Math.Min(y - sheet.MinY, sheet.MaxY - y));
                foreach (BoundingBox box in taken)
                {
                    double dx = Math.Max(0, Math.Max(box.MinX - x, x - box.MaxX));
                    double dy = Math.Max(0, Math.Max(box.MinY - y, y - box.MaxY));
                    room = Math.Min(room, Math.Max(dx, dy));
                }

                room = Math.Min(room, RoomToLand(place, isLand, mountainSize, room));
                if (room > mountainSize * 0.6)
                {
                    places.Add((place, room));
                }
            }
        }

        return places;
    }

    // Looks for land on larger and larger circles, up to the room already known.
    private static double RoomToLand(Position place, Func<Position, bool> isLand, double mountainSize, double most)
    {
        if (isLand(place))
        {
            return 0;
        }

        double furthest = Math.Min(most, mountainSize * 4);
        for (double reach = mountainSize * 0.4; reach <= furthest; reach += mountainSize * 0.4)
        {
            for (int direction = 0; direction < 16; direction++)
            {
                double angle = 2 * Math.PI * direction / 16;
                if (isLand(new Position(place.X + (reach * Math.Cos(angle)), place.Y + (reach * Math.Sin(angle)))))
                {
                    return reach - (mountainSize * 0.4);
                }
            }
        }

        return furthest;
    }

    private static bool IsFarFrom(List<DrawnSymbol> drawn, Position place, double distance)
    {
        foreach (DrawnSymbol symbol in drawn)
        {
            if (SegmentMath.Distance(symbol.Place, place) < distance + (symbol.Size / 4))
            {
                return false;
            }
        }

        return true;
    }

    private static List<BoundingBox> TextBoxes(List<Drawing> drawings)
    {
        List<BoundingBox> boxes = new List<BoundingBox>();
        foreach (Drawing drawing in drawings)
        {
            if (drawing is DrawnText text)
            {
                // Symbols reach up from their foot, so more room is kept below the text than above.
                BoundingBox box = text.Box;
                boxes.Add(new BoundingBox(box.MinX, box.MinY, box.MaxX, box.MaxY + (text.Size * 0.5)));
            }
        }

        return boxes;
    }

    private static bool IsInside(List<BoundingBox> boxes, Position place)
    {
        foreach (BoundingBox box in boxes)
        {
            if (box.Contains(place))
            {
                return true;
            }
        }

        return false;
    }

    private static DrawnSymbol New(SymbolKind kind, Position place, double size, SeededRandom random)
    {
        bool mirrored = kind.Group == SymbolGroup.Sea && random.NextInt(2) == 0;
        return new DrawnSymbol(StableIds.NewDrawingId(), kind.Id, place, size, random.NextInt(1000), mirrored, ExtraFields.None);
    }
}
