// SymbolDrawings.cs
//
// WHAT: gives the strokes of any symbol from its kind (SymbolKind, 1.14) and
// its variant number.
//
// WHY ONLY 12 DRAWINGS PER KIND: a map may hold thousands of trees. Twelve
// different trees are enough for the eye, and the screen can then prepare
// each drawing once and stamp it many times.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>The strokes of every symbol (see the file header). Example: <c>SymbolDrawings.For("mountain", 3)</c>.</summary>
public static class SymbolDrawings
{
    /// <summary>How many different drawings each kind has.</summary>
    public const int VariantCount = 12;

    private static readonly Dictionary<string, Action<InkPen>> Drawings = new Dictionary<string, Action<InkPen>>(StringComparer.Ordinal)
    {
        ["mountain"] = ReliefDrawings.Mountain,
        ["range"] = ReliefDrawings.Range,
        ["hill"] = ReliefDrawings.Hill,
        ["volcano"] = ReliefDrawings.Volcano,
        ["dunes"] = ReliefDrawings.Dunes,
        ["tree"] = PlantDrawings.RoundTree,
        ["fir"] = PlantDrawings.Fir,
        ["palm"] = PlantDrawings.Palm,
        ["wood"] = pen => PlantDrawings.Grove(pen, false),
        ["fir-wood"] = pen => PlantDrawings.Grove(pen, true),
        ["cypress"] = PlantDrawings.Cypress,
        ["dead-tree"] = PlantDrawings.DeadTree,
        ["marsh"] = PlantDrawings.Marsh,
        ["grass"] = PlantDrawings.Grass,
        ["fields"] = PlantDrawings.Fields,
        ["vineyard"] = PlantDrawings.Vineyard,
        ["hamlet"] = BuildingDrawings.Hamlet,
        ["village"] = BuildingDrawings.Village,
        ["town"] = BuildingDrawings.Town,
        ["city"] = BuildingDrawings.City,
        ["castle"] = BuildingDrawings.Castle,
        ["tower"] = LoneTower,
        ["church"] = LoneChurch,
        ["abbey"] = MonumentDrawings.Abbey,
        ["temple"] = MonumentDrawings.Temple,
        ["pyramid"] = MonumentDrawings.Pyramid,
        ["port"] = MonumentDrawings.Port,
        ["windmill"] = PlaceDrawings.Windmill,
        ["lighthouse"] = PlaceDrawings.Lighthouse,
        ["bridge"] = PlaceDrawings.Bridge,
        ["harbour"] = PlaceDrawings.Harbour,
        ["mine"] = PlaceDrawings.Mine,
        ["camp"] = PlaceDrawings.Camp,
        ["ruins"] = PlaceDrawings.Ruins,
        ["stones"] = PlaceDrawings.StandingStones,
        ["battle"] = PlaceDrawings.Battle,
        ["cross"] = MonumentDrawings.WaysideCross,
        ["gallows"] = MonumentDrawings.Gallows,
        ["crown"] = MonumentDrawings.Crown,
        ["elephant"] = BeastDrawings.Elephant,
        ["camel"] = BeastDrawings.Camel,
        ["stag"] = BeastDrawings.Stag,
        ["dragon"] = BeastDrawings.Dragon,
        ["waves"] = SeaDrawings.Waves,
        ["ship"] = SeaDrawings.Ship,
        ["boat"] = SeaDrawings.Boat,
        ["serpent"] = SeaDrawings.Serpent,
        ["whale"] = SeaDrawings.Whale,
        ["fish"] = BeastDrawings.Fish,
        ["kraken"] = BeastDrawings.Kraken,
        ["whirlpool"] = SeaDrawings.Whirlpool,
        ["rocks"] = SeaDrawings.Rocks,
        ["compass"] = OrnamentDrawings.CompassRose,
        ["north"] = OrnamentDrawings.NorthArrow,
        ["title"] = OrnamentDrawings.TitleFrame,
        ["ribbon"] = FlourishDrawings.Ribbon,
        ["scroll"] = FlourishDrawings.Scroll,
        ["wreath"] = FlourishDrawings.Wreath,
        ["sun"] = FlourishDrawings.Sun,
        ["moon"] = FlourishDrawings.Moon,
        ["wind"] = FlourishDrawings.Wind,
        ["shield"] = OrnamentDrawings.Shield,
        ["scale"] = OrnamentDrawings.ScaleBar,
        ["old-mountain"] = MedievalNatureDrawings.Mountain,
        ["old-hills"] = MedievalNatureDrawings.Hills,
        ["old-ridge"] = MedievalNatureDrawings.Ridge,
        ["old-tree"] = MedievalNatureDrawings.Tree,
        ["old-palm"] = MedievalNatureDrawings.Palm,
        ["old-wood"] = MedievalNatureDrawings.Wood,
        ["old-house"] = MedievalPlaceDrawings.Village,
        ["old-town"] = MedievalPlaceDrawings.Town,
        ["old-walls"] = MedievalPlaceDrawings.WalledCity,
        ["old-domes"] = MedievalPlaceDrawings.DomedCity,
        ["old-castle"] = MedievalPlaceDrawings.Castle,
        ["old-minster"] = MedievalPlaceDrawings.Cathedral,
        ["old-holy-city"] = MedievalPlaceDrawings.HolyCity,
        ["old-labyrinth"] = MedievalPlaceDrawings.Labyrinth,
        ["old-tent"] = MedievalPlaceDrawings.Tent,
        ["old-banner"] = MedievalPlaceDrawings.Banner,
        ["old-king"] = MedievalFigureDrawings.King,
        ["old-headless"] = MedievalFigureDrawings.Headless,
        ["old-one-foot"] = MedievalFigureDrawings.OneFoot,
        ["old-ship"] = MedievalSeaDrawings.Ship,
        ["old-siren"] = MedievalSeaDrawings.Siren,
        ["old-fish"] = MedievalSeaDrawings.Fish,
        ["old-waves"] = MedievalSeaDrawings.Waves,
        ["old-rose"] = MedievalSeaDrawings.WindRose,
        ["old-shield"] = MedievalSeaDrawings.Shield,
        ["old-hill"] = MedievalWoodcutDrawings.Hill,
        ["old-fir"] = MedievalWoodcutDrawings.Fir,
        ["old-tower"] = MedievalWoodcutDrawings.Tower,
        ["old-church"] = MedievalWoodcutDrawings.Church,
        ["old-great-city"] = MedievalWoodcutDrawings.GreatCity,
        ["old-serpent"] = MedievalWoodcutDrawings.Serpent,
    };

    /// <summary>The strokes of one symbol, 1 unit wide, standing on (0, 0) (InkPen.cs explains the units).</summary>
    /// <param name="kindId">The kind's ID, for example "mountain".</param>
    /// <param name="variant">Which of its drawings; any whole number.</param>
    /// <returns>The strokes, in painting order; empty for a kind this app does not know.</returns>
    public static IReadOnlyList<InkStroke> For(string kindId, int variant)
    {
        ArgumentNullException.ThrowIfNull(kindId);
        if (!Drawings.TryGetValue(kindId, out Action<InkPen>? draw))
        {
            return new InkStroke[0];
        }

        InkPen pen = new InkPen(VariantOf(variant), StreamOf(kindId));
        draw(pen);
        return pen.Strokes;
    }

    /// <summary>The drawing number really used for a variant, from 0 to <see cref="VariantCount"/> - 1.</summary>
    /// <param name="variant">Any whole number.</param>
    /// <returns>The drawing number. Example: 14 gives 2.</returns>
    public static int VariantOf(int variant)
    {
        return ((variant % VariantCount) + VariantCount) % VariantCount;
    }

    private static void LoneTower(InkPen pen)
    {
        BuildingDrawings.Tower(pen, -0.25, 0, 0.5, 1.15, pen.Between(0, 1) < 0.35);
        BuildingDrawings.Gate(pen, 0, 0, 0.17, 0.26);
        BuildingDrawings.Ground(pen, 0.3);
    }

    private static void LoneChurch(InkPen pen)
    {
        BuildingDrawings.Church(pen, -0.45, 0, 0.9);
        BuildingDrawings.Ground(pen, 0.46);
    }

    // A number from the ID's letters, so each kind wobbles in its own way.
    private static ulong StreamOf(string kindId)
    {
        ulong stream = 17;
        foreach (char letter in kindId)
        {
            stream = unchecked((stream * 31) + letter);
        }

        return stream;
    }
}
