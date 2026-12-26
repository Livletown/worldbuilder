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

    // An event box is a pale shade of its colour: 3 parts of it in 10, the rest being the paper of the theme.
    // On the dark theme's paper it is made from white, because its title is always dark.
    internal static Color Lighter(Color colour, Color paper)
    {
        Color light = IsLight(paper) ? paper : Colors.White;
        return Color.FromRgb(Between(light.R, colour.R), Between(light.G, colour.G), Between(light.B, colour.B));
    }

    private static byte Between(byte paper, byte colour)
    {
        return (byte)(paper + (colour - paper) * 0.3);
    }
}
