// BrushCircle.cs
//
// WHAT: the round brush shared by the Paint tool and the eraser (the
// project owner's request after 0.18.0: "a brush option for Eraser and
// Paint, like the eraser but affecting a bigger circle around the mouse").
// It gives the points to test inside a circle on screen, and draws the
// circle's outline at the cursor.
//
// WHY POINTS ON A GRID: the Paint tool asks "which province is under this
// point?" (a quick question, ProvinceMap.FindProvinceAt). Asking it at
// points a few pixels apart over the whole circle finds every province the
// circle covers, except provinces smaller than the gap between two points
// (the gap is at most a fifth of the radius, at least 4 pixels). The eraser
// does not need points: it asks for every border within the radius.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The round brush of the Paint tool and the eraser (see the file header).</summary>
public static class BrushCircle
{
    /// <summary>The smallest radius offered, in pixels.</summary>
    public const double SmallestPixels = 5;

    /// <summary>The largest radius offered, in pixels.</summary>
    public const double LargestPixels = 300;

    /// <summary>
    /// Screen points spread over a circle: its centre, then points on a
    /// square grid inside it. Example: a radius of 20 pixels gives about 80 points.
    /// </summary>
    /// <param name="centre">The circle's centre, in screen pixels.</param>
    /// <param name="radiusPixels">The radius in pixels, greater than 0.</param>
    /// <returns>A new list of screen points, the centre first.</returns>
    public static List<Position> PointsInside(Position centre, double radiusPixels)
    {
        List<Position> points = new List<Position> { centre };
        // At most 6 pixels apart, so a small province inside a big brush is
        // still hit; at least 4, so a huge brush does not test thousands of points.
        double gap = Math.Min(6, Math.Max(4, radiusPixels / 5));
        int steps = (int)Math.Floor(radiusPixels / gap);
        for (int row = -steps; row <= steps; row++)
        {
            for (int column = -steps; column <= steps; column++)
            {
                double dx = column * gap;
                double dy = row * gap;
                if ((row != 0 || column != 0) && (dx * dx) + (dy * dy) <= radiusPixels * radiusPixels)
                {
                    points.Add(new Position(centre.X + dx, centre.Y + dy));
                }
            }
        }

        return points;
    }

    /// <summary>Draws the brush's outline (a thin dark circle inside a light one, seen on any map colour).</summary>
    /// <param name="context">Where to draw (screen pixels).</param>
    /// <param name="centre">The cursor's position.</param>
    /// <param name="radiusPixels">The radius in pixels.</param>
    public static void DrawOutline(DrawingContext context, Position centre, double radiusPixels)
    {
        ArgumentNullException.ThrowIfNull(context);
        Point middle = new Point(centre.X, centre.Y);
        context.DrawEllipse(null, new Pen(ToolSettings.HandleBrush, 3), middle, radiusPixels, radiusPixels);
        context.DrawEllipse(null, new Pen(Brushes.Black, 1), middle, radiusPixels, radiusPixels);
    }
}
