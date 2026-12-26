// MapPainterTheme.cs (subset 3.1 Rendering)
//
// WHAT: the two things of the map that follow the theme of the interface:
// what the empty parts and the provinces without a value look like.
//
// WHY ONLY ON THE SCREEN: an exported picture belongs to the map, not to the
// computer it is made on, so there both stay null and the first colours hold.

using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

public sealed partial class MapPainter
{
    /// <summary>What the parts without a province are painted with on the screen, or null for <see cref="BackgroundColour"/> (pictures of the map).</summary>
    public IBrush? EmptyBrush { get; set; }

    /// <summary>The colour of provinces without a value on the screen, or null for <see cref="AttributeColouring.NoValueColour"/> (pictures of the map).</summary>
    public Color? NoValueColour { get; set; }

    // A colour of the map mode as the screen shows it: only "no value" follows the theme.
    private Color Shown(Color colour)
    {
        return colour == AttributeColouring.NoValueColour ? NoValueColour ?? colour : colour;
    }
}
