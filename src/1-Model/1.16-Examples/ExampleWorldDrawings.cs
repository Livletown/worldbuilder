// ExampleWorldDrawings.cs
//
// WHAT: the drawings of the Cartography layer on the example world, in the
// Medieval style: mountains, woods, ships, a wind rose, the names of the
// sea and of the mountains.
// WHY AT ALL: the demo map is the first thing a new user sees; it shows what
// the layer is for. View > Cartography takes it off.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Model.Examples;

/// <summary>The drawings.</summary>
public static partial class ExampleWorld
{
    // The same number always gives the same picture; this one was chosen by eye.
    private const int DrawingSeed = 7;

    private static void Decorate(MapEditor editor)
    {
        List<List<Position>> coasts = LandOutline.Of(editor.Map);
        BoundingBox land = BoundingBox.Around(coasts.SelectMany(coast => coast));
        double unit = CartographyLook.UnitSizeFor(land) * 1.6;  // a small world: larger drawings than usual
        bool IsLand(Position place)
        {
            return coasts.Exists(coast => PolygonMath.Contains(new[] { coast }, place));
        }

        editor.SetCartographyLook(CartographyLook.Default with { Shown = true, UnitSize = unit, MapStrength = 55 });
        List<Drawing> drawings = new List<Drawing>
        {
            new DrawnText("dr-sea", "The Silver Sea", LetterStyle.Italic, new Position(1190, 800), unit * 1.3, 0, 0.15, 0.3, ExtraFields.None),
        };
        foreach (City city in editor.Features.Cities)
        {
            drawings.Add(FeatureDrawings.TownOf(city, unit, true));  // only to keep the place of the cities free
        }

        drawings.AddRange(MapDecorator.Land(land, IsLand, unit, drawings, DrawingSeed, SymbolStyle.Medieval));
        drawings.AddRange(MapDecorator.Sea(land.Grow(unit * 4), IsLand, unit, drawings, DrawingSeed, SymbolStyle.Medieval));
        drawings.RemoveAll(drawing => editor.Features.FindCity(drawing.Id) != null);
        Do(editor.Execute(new ChangeDrawingsCommand("Decorate the example world", drawings)));
    }
}
