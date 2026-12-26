// SymbolKind.cs
//
// WHAT: the list of every symbol the Cartography tool can draw, with its
// name, its group in the palette, its usual size and how far apart a brush
// places it.
//
// WHY TEXT IDS: a map file names a symbol by its ID ("mountain"). A file
// from a newer app may name a symbol this app does not know: it is kept in
// the file and simply not drawn (Find gives null).
// NEVER change or reuse an ID: old maps name them.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Cartography;

/// <summary>The groups of the symbol palette.</summary>
public enum SymbolGroup
{
    /// <summary>Hills, mountains.</summary>
    Relief,

    /// <summary>Trees, marsh, fields.</summary>
    Plants,

    /// <summary>Villages, castles, towers.</summary>
    Places,

    /// <summary>Animals and dragons.</summary>
    Beasts,

    /// <summary>Ships, waves, monsters.</summary>
    Sea,

    /// <summary>Compass, title frame.</summary>
    Ornaments,
}

/// <summary>The styles of drawing a symbol can have.</summary>
public enum SymbolStyle
{
    /// <summary>As engraved on printed maps of the 1600s.</summary>
    Engraved,

    /// <summary>As on painted and first printed maps, about 1300 to 1500.</summary>
    Medieval,

    /// <summary>The user's own pictures.</summary>
    Own,
}

/// <summary>One kind of symbol (see the file header).</summary>
/// <param name="Id">Its ID in map files, for example "mountain". Never changed.</param>
/// <param name="Name">Its name on screen, for example "Mountain".</param>
/// <param name="Group">Its group in the palette.</param>
/// <param name="Size">Its usual width compared with a mountain (1).</param>
/// <param name="Spacing">How far apart a brush places two of them, compared with their width.</param>
/// <param name="Height">How high it reaches above its foot, compared with its width (measured on its drawings; a test checks it).</param>
/// <param name="Style">Its style of drawing.</param>
public sealed record SymbolKind(string Id, string Name, SymbolGroup Group, double Size, double Spacing, double Height = 1.12,
    SymbolStyle Style = SymbolStyle.Engraved)
{
    /// <summary>The file name of the user's own picture, or null for a drawing of the app.</summary>
    public string? PictureFile { get; init; }

    /// <summary>Every kind, in the palette's order.</summary>
    public static readonly IReadOnlyList<SymbolKind> All = MedievalSymbols.AddedTo(new List<SymbolKind>
    {
        new("mountain", "Mountain", SymbolGroup.Relief, 1.0, 0.72),
        new("range", "Peaks", SymbolGroup.Relief, 1.6, 0.8),
        new("hill", "Hill", SymbolGroup.Relief, 0.8, 0.85),
        new("volcano", "Volcano", SymbolGroup.Relief, 1.2, 1.3),
        new("dunes", "Dunes", SymbolGroup.Relief, 0.9, 1.0),

        new("tree", "Tree", SymbolGroup.Plants, 0.36, 0.8, 1.2),
        new("fir", "Fir", SymbolGroup.Plants, 0.36, 0.72, 1.2),
        new("palm", "Palm", SymbolGroup.Plants, 0.42, 1.1),
        new("cypress", "Cypress", SymbolGroup.Plants, 0.36, 0.7, 1.35),
        new("dead-tree", "Dead tree", SymbolGroup.Plants, 0.4, 1.0),
        new("wood", "Wood", SymbolGroup.Plants, 0.9, 0.85),
        new("fir-wood", "Fir wood", SymbolGroup.Plants, 0.9, 0.85),
        new("marsh", "Marsh", SymbolGroup.Plants, 0.7, 1.0),
        new("grass", "Grass", SymbolGroup.Plants, 0.55, 1.5),
        new("fields", "Fields", SymbolGroup.Plants, 0.8, 1.1),
        new("vineyard", "Vineyard", SymbolGroup.Plants, 0.7, 1.1),

        new("hamlet", "Hamlet", SymbolGroup.Places, 0.6, 2.0),
        new("village", "Village", SymbolGroup.Places, 0.8, 2.0),
        new("town", "Town", SymbolGroup.Places, 1.0, 2.0),
        new("city", "City", SymbolGroup.Places, 1.4, 2.0),
        new("castle", "Castle", SymbolGroup.Places, 0.8, 2.0),
        new("tower", "Tower", SymbolGroup.Places, 0.45, 3.0, 1.85),
        new("church", "Church", SymbolGroup.Places, 0.55, 3.0, 1.5),
        new("abbey", "Abbey", SymbolGroup.Places, 0.85, 2.0),
        new("temple", "Temple", SymbolGroup.Places, 0.75, 2.0),
        new("pyramid", "Pyramids", SymbolGroup.Places, 0.9, 1.6),
        new("port", "Port", SymbolGroup.Places, 0.95, 2.0),
        new("windmill", "Windmill", SymbolGroup.Places, 0.55, 3.0),
        new("lighthouse", "Lighthouse", SymbolGroup.Places, 0.55, 3.0, 1.2),
        new("bridge", "Bridge", SymbolGroup.Places, 0.55, 3.0),
        new("harbour", "Harbour", SymbolGroup.Places, 0.4, 3.0),
        new("mine", "Mine", SymbolGroup.Places, 0.6, 3.0),
        new("camp", "Camp", SymbolGroup.Places, 0.6, 2.0),
        new("ruins", "Ruins", SymbolGroup.Places, 0.6, 2.0),
        new("stones", "Standing stones", SymbolGroup.Places, 0.6, 2.0),
        new("battle", "Battle", SymbolGroup.Places, 0.5, 3.0),
        new("cross", "Wayside cross", SymbolGroup.Places, 0.35, 3.0),
        new("gallows", "Gallows", SymbolGroup.Places, 0.4, 3.0),
        new("crown", "Crown", SymbolGroup.Places, 0.55, 3.0),
        new("elephant", "Elephant", SymbolGroup.Beasts, 1.0, 2.5),
        new("camel", "Camel", SymbolGroup.Beasts, 0.9, 2.5),
        new("stag", "Stag", SymbolGroup.Beasts, 0.8, 2.5),
        new("dragon", "Dragon", SymbolGroup.Beasts, 1.5, 3.0),

        new("waves", "Waves", SymbolGroup.Sea, 0.6, 1.7),
        new("ship", "Ship", SymbolGroup.Sea, 1.8, 3.0),
        new("boat", "Boat", SymbolGroup.Sea, 0.9, 3.0),
        new("serpent", "Sea serpent", SymbolGroup.Sea, 1.8, 3.0),
        new("whale", "Whale", SymbolGroup.Sea, 1.6, 3.0),
        new("fish", "Great fish", SymbolGroup.Sea, 1.2, 3.0),
        new("kraken", "Kraken", SymbolGroup.Sea, 1.7, 3.0),
        new("whirlpool", "Whirlpool", SymbolGroup.Sea, 1.2, 3.0),
        new("rocks", "Rocks", SymbolGroup.Sea, 0.6, 1.6),

        new("compass", "Compass rose", SymbolGroup.Ornaments, 4.0, 3.0),
        new("north", "North arrow", SymbolGroup.Ornaments, 2.0, 3.0),
        new("title", "Title frame", SymbolGroup.Ornaments, 8.0, 3.0),
        new("ribbon", "Ribbon", SymbolGroup.Ornaments, 6.0, 3.0),
        new("scroll", "Scroll", SymbolGroup.Ornaments, 5.0, 3.0),
        new("wreath", "Wreath", SymbolGroup.Ornaments, 6.0, 3.0),
        new("shield", "Shield", SymbolGroup.Ornaments, 1.8, 3.0),
        new("sun", "Sun", SymbolGroup.Ornaments, 2.6, 3.0),
        new("moon", "Moon", SymbolGroup.Ornaments, 2.4, 3.0),
        new("wind", "Wind", SymbolGroup.Ornaments, 3.0, 3.0),
        new("scale", "Scale bar", SymbolGroup.Ornaments, 6.0, 3.0),
    });

    // Asked for every symbol of every picture: a dictionary is much faster than looking through the list.
    private static readonly Dictionary<string, SymbolKind> ById = All.ToDictionary(kind => kind.Id, StringComparer.Ordinal);

    /// <summary>Finds a kind by its ID.</summary>
    /// <param name="id">For example "mountain".</param>
    /// <returns>The kind, or null when this app does not know it (a newer map).</returns>
    public static SymbolKind? Find(string id)
    {
        return ById.GetValueOrDefault(id);
    }

    /// <summary>A kind that shows the user's own picture, standing on its foot.</summary>
    /// <param name="fileName">The picture's file name (OwnPicture.NameFor).</param>
    /// <param name="name">Its name on screen.</param>
    /// <param name="height">Its height compared with its width.</param>
    /// <returns>The kind. It is not in <see cref="All"/>.</returns>
    public static SymbolKind OfPicture(string fileName, string name, double height)
    {
        return new SymbolKind(OwnPicture.KindId, name, SymbolGroup.Places, 1, 1, height, SymbolStyle.Own) { PictureFile = fileName };
    }

    /// <summary>A new symbol of this kind.</summary>
    /// <param name="place">Where it stands.</param>
    /// <param name="size">Its width, in map units.</param>
    /// <param name="variant">Which of the kind's drawings.</param>
    /// <returns>The symbol, with a new ID.</returns>
    public DrawnSymbol At(Position place, double size, int variant)
    {
        return new DrawnSymbol(StableIds.NewDrawingId(), Id, place, size, variant, false, ExtraFields.None)
        {
            PictureFile = PictureFile,
            PictureHeight = PictureFile == null ? 1 : Height,
        };
    }

    /// <summary>The kinds of one group and style, in the palette's order.</summary>
    /// <param name="group">The group.</param>
    /// <param name="style">The style.</param>
    /// <returns>The kinds.</returns>
    public static List<SymbolKind> Of(SymbolGroup group, SymbolStyle style)
    {
        List<SymbolKind> kinds = new List<SymbolKind>();
        foreach (SymbolKind kind in All)
        {
            if (kind.Group == group && kind.Style == style)
            {
                kinds.Add(kind);
            }
        }

        return kinds;
    }
}
