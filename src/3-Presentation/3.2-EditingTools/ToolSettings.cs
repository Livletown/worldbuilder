// ToolSettings.cs
//
// WHAT: the few distances and colours the editing tools share, in one place.
//
// WHY: distances are in SCREEN PIXELS, not map units, so the tools feel the
// same at every zoom: "8 pixels" is a comfortable snapping range for a
// mouse whether the view shows the whole world or one village. Each tool
// converts them to map units by dividing by the zoom (Viewport.Scale).

using Avalonia.Media;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Shared distances (in screen pixels) and colours of the editing tools.</summary>
public static class ToolSettings
{
    /// <summary>A line end this close to a junction or border joins it (and the marker shows it).</summary>
    public const double SnapPixels = 8.0;

    /// <summary>
    /// "Fit to neighbours" (Select / move and Scale and rotate tools): gaps and overlaps narrower
    /// than this are closed. Wider than the snap distance, because a
    /// province dropped by hand rarely lands closer than a few pixels.
    /// </summary>
    public const double FitPixels = 12.0;

    /// <summary>While drawing, a new position is kept only once the cursor has moved this far.</summary>
    public const double StrokeStepPixels = 2.0;

    /// <summary>A drawn line is simplified with this tolerance (Douglas-Peucker, LineSimplifier in 1.1).</summary>
    public const double SimplifyPixels = 0.5;

    /// <summary>
    /// A line drawn with a terrain style (a guide) is simplified with this
    /// larger tolerance, which removes hand tremor and sway (up to about 3 pixels) but
    /// keeps bends drawn on purpose.
    /// </summary>
    public const double GuideSimplifyPixels = 4;

    /// <summary>How near a pen line must pass to a magnet river to be pulled onto it (step 7b), in screen pixels.</summary>
    public const double MagnetPixels = 12.0;

    /// <summary>How near a click must be to a river or a city to pick it (step 7b), in screen pixels.</summary>
    public const double PickFeaturePixels = 8.0;

    /// <summary>The colour of a stroke being drawn and of snap markers.</summary>
    public static readonly Color StrokeColour = Color.FromRgb(0xC0, 0x39, 0x2B);

    /// <summary>The colour of the outline round selected provinces: a blue chosen by the theme (3.7 Look).</summary>
    public static Color SelectionColour
    {
        get { return UiColours.ColourNow(UiColours.MapSelectionBrush, Color.FromRgb(0x1F, 0x6F, 0xD1)); }
    }

    /// <summary>The inside of handles, points and pins: white, or paper, as the theme says.</summary>
    public static Color HandleColour
    {
        get { return UiColours.ColourNow(UiColours.MapHandleBrush, Colors.White); }
    }

    /// <summary>The same colour, ready to paint with.</summary>
    public static IBrush HandleBrush
    {
        get { return new SolidColorBrush(HandleColour); }
    }

    /// <summary>The colour of the Split tool's pins whose province has its own border style.</summary>
    public static Color OwnStyleColour
    {
        get { return UiColours.ColourNow(UiColours.ReferenceBrush, Color.FromRgb(0x8E, 0x1F, 0xA8)); }
    }
}
