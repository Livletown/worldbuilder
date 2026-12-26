// MapPainterTheme.cs (subset 3.1 Rendering)
//
// WHAT: what follows the theme of the interface on the map: the empty parts,
// the provinces without a value, the rivers and the second map mode.
//
// WHY ONLY ON THE SCREEN: an exported picture belongs to the map, not to the
// computer it is made on, so nobody sets these there and the first colours hold.

using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

public sealed partial class MapPainter
{
    /// <summary>What the parts without a province are painted with on the screen, or null for <see cref="BackgroundColour"/> (pictures of the map).</summary>
    public IBrush? EmptyBrush { get; set; }

    /// <summary>The colour of provinces without a value on the screen, or null for <see cref="AttributeColouring.NoValueColour"/> (pictures of the map).</summary>
    public Color? NoValueColour { get; set; }

    /// <summary>The colour of rivers on the screen.</summary>
    public Color RiverInk { get; set; } = FeaturePainter.RiverColour;

    /// <summary>The colour of the second map mode's borders and names.</summary>
    public Color ReferenceInk { get; set; } = ReferenceColour;

    // The colour of a province on the screen: its value's, or the theme's for "no value".
    private Color ScreenColourOf(IProvinceColouring colouring, Province province)
    {
        return colouring.ValueColourOf(province) ?? NoValueColour ?? AttributeColouring.NoValueColour;
    }
}
