// MapPainterStripes.cs
//
// WHAT: the second half of MapPainter: diagonal stripes over a province
// that belongs to several larger groups at once (format 1.10, a family
// whose groups may overlap). Each larger group's colour takes a stripe.
//
// WHY: kept apart so MapPainter.cs stays short; the stripes are an extra
// that most maps never use.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Draws pictures of the map (this half: striped provinces).</summary>
public sealed partial class MapPainter
{
    // Diagonal stripes over a province, inside its outline (format 1.10:
    // a province in several larger groups of an overlapping family). The
    // fill already shows the first colour; the stripes take the colours in
    // turn, "width" map units wide (StripePixels on screen), at 45 degrees.
    // Only the part of the province inside the visible box is striped, so a
    // huge province seen close up does not cost thousands of lines.
    private void PaintStripes(
        DrawingContext context, Geometry outline, BoundingBox visible, IReadOnlyList<Color> colours, double width)
    {
        Rect whole = outline.Bounds;
        Rect seen = new Rect(visible.MinX, visible.MinY, visible.MaxX - visible.MinX, visible.MaxY - visible.MinY);
        Rect box = whole.Intersect(seen);
        if (box.Width <= 0 || box.Height <= 0)
        {
            return;
        }

        // One pen per colour, made once (not once per line).
        Pen[] pens = new Pen[colours.Count];
        for (int c = 0; c < colours.Count; c++)
        {
            pens[c] = new Pen(BrushOf(WithOpacity(colours[c])), width);
        }

        // Stripe number i is counted from the map's origin, so the stripes
        // stay in place while the view moves (they do not slide with it).
        int first = (int)Math.Floor((box.Left - box.Bottom) / width) - 1;
        int last = (int)Math.Ceiling((box.Right - box.Top) / width) + 1;
        using (context.PushGeometryClip(outline))
        {
            for (int i = first; i <= last; i++)
            {
                int colourIndex = ((i % colours.Count) + colours.Count) % colours.Count;
                if (colourIndex == 0)
                {
                    continue;  // the fill's colour is already there
                }

                // The line x - y = i * width (going up to the right on screen,
                // where y grows downwards), cut to the box's height.
                double offset = (i * width) + (width / 2);
                Point bottom = new Point(box.Bottom + offset, box.Bottom);
                Point top = new Point(box.Top + offset, box.Top);
                context.DrawLine(pens[colourIndex], bottom, top);
            }
        }
    }
}
