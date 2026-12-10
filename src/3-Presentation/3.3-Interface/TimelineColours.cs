// TimelineColours.cs (subset 3.3 Interface)
//
// WHAT: the small colour helpers of the timeline's drawing (0.47.0,
// TimelineCanvas.cs): a map colour as a screen colour, whether black or
// white writing reads better on it, and the darker frame and paler fill
// made from it.
//
// WHY APART: they are plain arithmetic used in several places of the
// drawing; kept here, the drawing file stays short.

using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Colour helpers of the timeline (see the file header).</summary>
internal static class TimelineColours
{
    // A map colour as a screen colour.
    internal static Color Of(MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }

    // Light colours get black writing, dark ones white (the usual luminance weights of ITU-R BT.601).
    internal static bool IsLight(Color colour)
    {
        return 0.299 * colour.R + 0.587 * colour.G + 0.114 * colour.B > 140;
    }

    // The frame of a band: the same colour, darker.
    internal static Color Darker(Color colour)
    {
        return Color.FromRgb((byte)(colour.R * 0.6), (byte)(colour.G * 0.6), (byte)(colour.B * 0.6));
    }

    // An event box is a pale shade of its colour, so its black title stays readable.
    internal static Color Lighter(Color colour)
    {
        return Color.FromRgb((byte)(colour.R + (255 - colour.R) * 0.7), (byte)(colour.G + (255 - colour.G) * 0.7), (byte)(colour.B + (255 - colour.B) * 0.7));
    }
}
