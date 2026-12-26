// FeaturePainter.cs
//
// WHAT: draws the rivers and cities (step 7b) on top of the provinces:
//   - a river: a blue line, 2.5 pixels wide at every zoom;
//   - a city: a small dark square with a white edge, and its name beside it.
// In a map mode of an attribute (step 10c), a city with a value is filled
// with its value's colour and edged in dark grey, so a pale colour still
// shows on a pale province.
// A selected river or city (chosen with the River or City tool) is drawn
// again, thicker, in the tool's colour, on the top sheet (DrawSelected).
//
// WHY IN SCREEN PIXELS: like lone lines (MapPainter.PaintLoneLines), each
// position is converted to the screen, so lines and squares keep their size
// whatever the zoom. Rivers and cities are few (hundreds at most), so this
// costs nothing noticeable [inferred].

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Draws rivers and cities (see the file header).</summary>
public static class FeaturePainter
{
    /// <summary>The colour of rivers.</summary>
    public static readonly Color RiverColour = Color.FromRgb(0x1F, 0x6F, 0xC5);

    /// <summary>The colour of city squares.</summary>
    public static readonly Color CityColour = Color.FromRgb(0x30, 0x30, 0x30);

    /// <summary>A river's width in screen pixels.</summary>
    public const double RiverPixels = 2.5;

    /// <summary>Half the side of a city square, in screen pixels.</summary>
    public const double CityHalfPixels = 4;

    /// <summary>The size of city names, in screen pixels.</summary>
    public const double NamePixels = 12;

    /// <summary>Draws all rivers, then all cities (with their names).</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="features">The rivers and cities.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    /// <param name="cityColours">The map mode's city colours, or null to draw every city as usual.</param>
    /// <param name="showNames">False to leave out the cities' names (an export setting, step 11).</param>
    /// <param name="riverColour">The theme's colour of rivers, or null for <see cref="RiverColour"/> (pictures of the map).</param>
    /// <param name="letters">The theme's letters for the names of cities, or null for the usual ones (pictures of the map).</param>
    public static void Paint(DrawingContext context, MapFeatures features, Viewport viewport, Size size,
        ICityColouring? cityColours = null, bool showNames = true, Color? riverColour = null, FontFamily? letters = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(viewport);
        Pen riverPen = new Pen(new SolidColorBrush(riverColour ?? RiverColour), RiverPixels, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        IBrush cityBrush = new SolidColorBrush(CityColour);
        Typeface nameFace = letters == null ? Typeface.Default : new Typeface(letters);
        Pen cityEdge = new Pen(Brushes.White, 1.5);
        Pen colouredEdge = new Pen(new SolidColorBrush(CityColour), 1.5);
        using (context.PushClip(new Rect(size)))
        {
            foreach (River river in features.Rivers)
            {
                DrawLine(context, riverPen, river.Line, viewport);
            }

            foreach (City city in features.Cities)
            {
                Point centre = ToPoint(viewport.ToScreen(city.Position));
                Color? fill = cityColours?.CityColourOf(city.Id);
                if (fill != null)
                {
                    context.DrawRectangle(new SolidColorBrush(fill.Value), colouredEdge, SquareAround(centre, CityHalfPixels + 1));
                }
                else
                {
                    context.DrawRectangle(cityBrush, cityEdge, SquareAround(centre, CityHalfPixels));
                }

                if (showNames && city.Name.Length > 0)
                {
                    FormattedText name = new FormattedText(city.Name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                        nameFace, NamePixels, cityBrush);
                    context.DrawText(name, new Point(centre.X + CityHalfPixels + 3, centre.Y - NamePixels * 0.7));
                }
            }
        }
    }

    /// <summary>Draws one river or city again, thicker, in a highlight colour (nothing when neither is found).</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="features">The rivers and cities.</param>
    /// <param name="featureId">The selected river's or city's ID, or null.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="colour">The highlight colour.</param>
    public static void DrawSelected(DrawingContext context, MapFeatures features, string? featureId, Viewport viewport, Color colour)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(viewport);
        if (featureId == null)
        {
            return;
        }

        Pen pen = new Pen(new SolidColorBrush(colour), RiverPixels + 2, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        River? river = features.FindRiver(featureId);
        if (river != null)
        {
            DrawLine(context, pen, river.Line, viewport);
        }

        City? city = features.FindCity(featureId);
        if (city != null)
        {
            Point centre = ToPoint(viewport.ToScreen(city.Position));
            context.DrawRectangle(null, pen, SquareAround(centre, CityHalfPixels + 3));
        }
    }

    private static void DrawLine(DrawingContext context, Pen pen, IReadOnlyList<Position> line, Viewport viewport)
    {
        for (int i = 0; i + 1 < line.Count; i++)
        {
            context.DrawLine(pen, ToPoint(viewport.ToScreen(line[i])), ToPoint(viewport.ToScreen(line[i + 1])));
        }
    }

    private static Rect SquareAround(Point centre, double half)
    {
        return new Rect(centre.X - half, centre.Y - half, 2 * half, 2 * half);
    }

    private static Point ToPoint(Position position)
    {
        return new Point(position.X, position.Y);
    }
}
