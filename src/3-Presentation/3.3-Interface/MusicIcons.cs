// MusicIcons.cs (subset 3.3 Interface)
//
// WHAT: the names of the music player's icons, and how they are made. Their
// shapes are with every other icon, in Icons.axaml (3.7 Look), drawn for
// this app (no icon pack, so no licence question).
// WHY: a theme can then replace them like the others.

using Avalonia.Controls;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The icons of the music player.</summary>
internal static class MusicIcons
{
    /// <summary>A pair of music notes.</summary>
    public const string Notes = "MusicNotes";

    /// <summary>A triangle.</summary>
    public const string Play = "MusicPlay";

    /// <summary>Two bars.</summary>
    public const string Pause = "MusicPause";

    /// <summary>A bar and a triangle to the left.</summary>
    public const string Previous = "MusicPrevious";

    /// <summary>A triangle to the right and a bar.</summary>
    public const string Next = "MusicNext";

    /// <summary>Two arrows that cross.</summary>
    public const string Shuffle = "MusicShuffle";

    /// <summary>Two arrows in a loop, with a 1 between them.</summary>
    public const string RepeatOne = "MusicRepeat";

    /// <summary>Makes an icon.</summary>
    /// <param name="shape">One of the names above.</param>
    /// <returns>The icon, 15 pixels wide, in the colour of the text around it.</returns>
    public static Viewbox Make(string shape)
    {
        Viewbox icon = UiIcon.Small(shape, 15);
        ((UiIcon)icon.Child!).IsFilled = shape != Shuffle && shape != RepeatOne;  // those two are lines
        return icon;
    }
}
