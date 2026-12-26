// MedievalSymbols.cs
//
// WHAT: the symbols of the Medieval style. The list is apart from
// SymbolKind.cs only to keep both files short; every rule there holds here:
// NEVER change or reuse an ID.
//
// WHY A SECOND STYLE: the first symbols follow printed maps of the 1600s.
// Medieval maps (world maps such as Hereford's, about 1300; sea charts of
// Majorca, 1339 to about 1450) look quite different: no shading, flat
// colours, mountains as heaps of scales, cities as little fronts of towers.
// The first printed maps (1475 to 1525) keep these signs: they gave the hill,
// fir, tower, church, great city and serpent (MedievalWoodcutDrawings.cs).

using System.Collections.Generic;

namespace Worldbuilder.Model.Cartography;

/// <summary>The symbols of the Medieval style (see the file header).</summary>
internal static class MedievalSymbols
{
    private const SymbolStyle Old = SymbolStyle.Medieval;

    private static readonly SymbolKind[] Kinds =
    {
        new("old-mountain", "Mountain", SymbolGroup.Relief, 0.9, 0.85, 0.92, Old),
        new("old-hills", "Hills", SymbolGroup.Relief, 0.9, 0.9, 0.45, Old),
        new("old-hill", "Hill", SymbolGroup.Relief, 0.7, 1.1, 0.42, Old),
        new("old-ridge", "Chain of hills", SymbolGroup.Relief, 1.5, 0.95, 0.2, Old),

        new("old-tree", "Tree", SymbolGroup.Plants, 0.45, 0.9, 1.25, Old),
        new("old-fir", "Fir", SymbolGroup.Plants, 0.4, 0.95, 1.32, Old),
        new("old-palm", "Palm", SymbolGroup.Plants, 0.5, 1.1, 1.3, Old),
        new("old-wood", "Wood", SymbolGroup.Plants, 0.95, 0.9, 0.66, Old),

        new("old-house", "Village", SymbolGroup.Places, 0.55, 2.0, 1.2, Old),
        new("old-town", "Town", SymbolGroup.Places, 0.9, 2.0, 0.95, Old),
        new("old-walls", "Walled city", SymbolGroup.Places, 1.3, 2.0, 0.95, Old),
        new("old-great-city", "Great city", SymbolGroup.Places, 1.7, 2.0, 0.95, Old),
        new("old-domes", "Domed city", SymbolGroup.Places, 1.1, 2.0, 1.1, Old),
        new("old-castle", "Castle", SymbolGroup.Places, 0.7, 2.0, 1.36, Old),
        new("old-tower", "Tower", SymbolGroup.Places, 0.4, 2.5, 1.45, Old),
        new("old-church", "Church", SymbolGroup.Places, 0.65, 2.5, 1.45, Old),
        new("old-minster", "Cathedral", SymbolGroup.Places, 0.7, 3.0, 1.44, Old),
        new("old-holy-city", "Holy city", SymbolGroup.Places, 1.3, 3.0, 1.0, Old),
        new("old-labyrinth", "Labyrinth", SymbolGroup.Places, 0.9, 3.0, 1.0, Old),
        new("old-tent", "Royal tent", SymbolGroup.Places, 0.7, 2.0, 1.15, Old),
        new("old-banner", "Banner", SymbolGroup.Places, 0.6, 2.0, 1.53, Old),

        new("old-king", "King", SymbolGroup.Beasts, 0.9, 3.0, 1.26, Old),
        new("old-headless", "Headless man", SymbolGroup.Beasts, 0.7, 3.0, 1.4, Old),
        new("old-one-foot", "One-footed man", SymbolGroup.Beasts, 0.9, 3.0, 1.0, Old),

        new("old-ship", "Ship", SymbolGroup.Sea, 1.6, 3.0, 1.16, Old),
        new("old-siren", "Siren", SymbolGroup.Sea, 1.1, 3.0, 1.02, Old),
        new("old-serpent", "Sea serpent", SymbolGroup.Sea, 1.3, 3.0, 0.78, Old),
        new("old-fish", "Fish", SymbolGroup.Sea, 0.8, 3.0, 0.5, Old),
        new("old-waves", "Waves", SymbolGroup.Sea, 0.8, 1.1, 0.74, Old),

        new("old-rose", "Wind rose", SymbolGroup.Ornaments, 3.2, 3.0, 0.55, Old),
        new("old-shield", "Shield", SymbolGroup.Ornaments, 1.5, 3.0, 0.55, Old),
    };

    /// <summary>Adds the medieval symbols after the others.</summary>
    /// <param name="others">The other symbols.</param>
    /// <returns>The same list, longer.</returns>
    public static IReadOnlyList<SymbolKind> AddedTo(List<SymbolKind> others)
    {
        others.AddRange(Kinds);
        return others;
    }
}
