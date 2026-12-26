// MusicIcons.cs (subset 3.3 Interface)
//
// WHAT: the icons of the music player, drawn for this app on a square of
// 16 x 16 (no icon pack, so no licence question).
//
// WHY PATHICON: it fills the shape with the text colour of the button it is
// in, so the icons follow every theme by themselves.

using Avalonia.Controls;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The icons of the music player.</summary>
internal static class MusicIcons
{
    /// <summary>A pair of music notes.</summary>
    public const string Notes = "M5,2 L14,1 V11.5 A2.3,2 0 1 1 12.5,9.7 V4.2 L6.5,4.9 V13 A2.3,2 0 1 1 5,11.2 Z";

    /// <summary>A triangle.</summary>
    public const string Play = "M4,2 L14,8 L4,14 Z";

    /// <summary>Two bars.</summary>
    public const string Pause = "M3,2 H6.5 V14 H3 Z M9.5,2 H13 V14 H9.5 Z";

    /// <summary>A bar and a triangle to the left.</summary>
    public const string Previous = "M2,2 H4.5 V14 H2 Z M14,2 V14 L5,8 Z";

    /// <summary>A triangle to the right and a bar.</summary>
    public const string Next = "M11.5,2 H14 V14 H11.5 Z M2,2 L11,8 L2,14 Z";

    /// <summary>Two arrows that cross.</summary>
    public const string Shuffle =
        "M1,3 H4.5 L10.5,11 H12 V9 L15.5,12 L12,15 V13 H9.5 L3.5,5 H1 Z "
        + "M1,11 H3.5 L5,9 L6.2,10.7 L4.5,13 H1 Z "
        + "M9.5,3 H12 V1 L15.5,4 L12,7 V5 H10.5 L9,7 L7.8,5.3 Z";

    /// <summary>An arrow in a loop, with a 1 in it.</summary>
    public const string RepeatOne =
        "M3,3 H11 V1 L15,4 L11,7 V5 H4 V8 H2 V4 Z "
        + "M14,8 V12 L13,13 H5 V15 L1,12 L5,9 V11 H12 V8 Z "
        + "M7,7.2 L8.2,6.2 H9 V10 H7.8 V7.6 L7,8.1 Z";

    /// <summary>Makes an icon.</summary>
    /// <param name="shape">One of the shapes above.</param>
    /// <returns>The icon, 14 pixels wide, in the colour of the text around it.</returns>
    public static PathIcon Make(string shape)
    {
        return new PathIcon { Data = Geometry.Parse(shape), Width = 14, Height = 14 };
    }
}
