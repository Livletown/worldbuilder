// LegendPieces.cs (subset 3.4 Export)
//
// WHAT: the pieces an exported legend is made of, placed by LegendLayout.cs
// and drawn by LegendPainter.cs (PNG) and SvgLegendWriter.cs (SVG).

using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Export;

/// <summary>Which end of a text its position gives.</summary>
public enum TextAnchor
{
    /// <summary>The position is the text's left end.</summary>
    Start,

    /// <summary>The position is the text's right end (numbers in a column line up on the right).</summary>
    End,
}

/// <summary>One line of text in a legend.</summary>
/// <param name="X">The left end (or the right end, see Anchor), in screen pixels.</param>
/// <param name="Top">The top of the line, in screen pixels.</param>
/// <param name="Text">The words.</param>
/// <param name="Size">The font size, in screen pixels.</param>
/// <param name="Bold">True for bold (the title).</param>
/// <param name="Faint">True for the paler grey of notes and counts.</param>
/// <param name="Anchor">Which end X gives.</param>
public sealed record LegendText(double X, double Top, string Text, double Size, bool Bold, bool Faint, TextAnchor Anchor);

/// <summary>One coloured square in a legend.</summary>
/// <param name="X">Left edge, in screen pixels.</param>
/// <param name="Y">Top edge, in screen pixels.</param>
/// <param name="Colour">Its colour, or null for "no value" (the map's grey).</param>
public sealed record LegendSquare(double X, double Y, MapColour? Colour);

/// <summary>The gradient bar of a number attribute.</summary>
/// <param name="X">Left edge, in screen pixels.</param>
/// <param name="Y">Top edge, in screen pixels.</param>
/// <param name="Low">The colour at the left end.</param>
/// <param name="High">The colour at the right end.</param>
public sealed record LegendGradient(double X, double Y, MapColour Low, MapColour High);
