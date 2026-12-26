// InkIcon.cs (subset 3.7 Look)
//
// WHAT: an icon made of several shapes: pen lines, parts filled with ink,
// and touches of colour under them. The icons of the "Cartographer" theme
// are made this way (CartographerIcons.axaml); UiIcon.cs draws them.
//
// WHY: the icons of the other themes are one line in one colour. Old maps
// were printed in ink, then tinted by hand; that needs one shape per colour.
// The colours are those of the theme ("WashRedBrush"... in
// CartographerColours.axaml), so all icons use the same few paints.

using System.Collections.Generic;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Look;

/// <summary>The shapes of one icon, on a 20 x 20 square (see the file header). Any of them can be left out.</summary>
public sealed class InkIcon
{
    /// <summary>The pen lines.</summary>
    public Geometry? Ink { get; set; }

    /// <summary>What is filled with ink.</summary>
    public Geometry? Solid { get; set; }

    /// <summary>What is left the colour of clean paper.</summary>
    public Geometry? Paper { get; set; }

    /// <summary>What is tinted like wood.</summary>
    public Geometry? Wood { get; set; }

    /// <summary>What is tinted yellow, like brass and gold.</summary>
    public Geometry? Gold { get; set; }

    /// <summary>What is tinted red.</summary>
    public Geometry? Red { get; set; }

    /// <summary>What is tinted blue.</summary>
    public Geometry? Blue { get; set; }

    /// <summary>What is tinted green.</summary>
    public Geometry? Green { get; set; }

    /// <summary>The tinted shapes, from the one painted first to the last, each with the name of its colour.</summary>
    /// <returns>Only the shapes this icon has.</returns>
    public IEnumerable<(Geometry Shape, string Colour)> Washes()
    {
        (Geometry? Shape, string Colour)[] all =
        {
            (Paper, "WashPaperBrush"),
            (Wood, "WashWoodBrush"),
            (Gold, "WashGoldBrush"),
            (Red, "WashRedBrush"),
            (Blue, "WashBlueBrush"),
            (Green, "WashGreenBrush"),
        };
        foreach ((Geometry? shape, string colour) in all)
        {
            if (shape != null)
            {
                yield return (shape, colour);
            }
        }
    }
}
