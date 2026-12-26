// InkStroke.cs
//
// WHAT: one stroke of a drawing in old-map style: a line drawn with ink, a
// filled shape, or both. A drawing (a mountain, a ship...) is a list of
// strokes, painted in order: a later stroke covers an earlier one.
//
// WHY PLAIN DATA: the same strokes are painted on screen, on a PNG picture
// and written in an SVG file, so the three always look the same. This
// subset therefore knows nothing of screens or files; it only gives points.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.InkDrawings;

/// <summary>
/// What a shape is filled with. The painter turns it into a colour: soft
/// washes as on hand-coloured maps, or plain paper when the user wants ink only.
/// </summary>
public enum InkTone
{
    /// <summary>No fill: only the line is drawn.</summary>
    None,

    /// <summary>The colour of the paper: hides what is behind.</summary>
    Paper,

    /// <summary>Solid ink.</summary>
    Ink,

    /// <summary>Hills and mountains (a dull green).</summary>
    Relief,

    /// <summary>Leaves of trees and marsh plants (green).</summary>
    Foliage,

    /// <summary>Roofs and flags (red).</summary>
    Roof,

    /// <summary>Walls and hulls (pale brown).</summary>
    Stone,

    /// <summary>Water (blue-green).</summary>
    Water,

    /// <summary>Gilded parts of ornaments (gold).</summary>
    Gold,
}

/// <summary>One stroke (see the file header).</summary>
/// <param name="Points">The line's points, in drawing units (InkPen.cs) or map units.</param>
/// <param name="Width">The line's width in the same units; 0 for a shape without a line round it.</param>
/// <param name="Fill">What the shape is filled with (None: only a line).</param>
/// <param name="Closed">True when the line goes back to its first point.</param>
/// <param name="Line">The colour of the line: ink, unless a scribe took a coloured one.</param>
public sealed record InkStroke(IReadOnlyList<Position> Points, double Width, InkTone Fill, bool Closed, InkTone Line = InkTone.Ink);
