// CartographyPainterOver.cs
//
// WHAT: the second half of CartographyPainter: what stands on top of the map
// mode's colours: lines, symbols, cities and texts.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The part of the painter that draws lines, symbols and texts.</summary>
public sealed partial class CartographyPainter
{
    /// <summary>The height of a city's name, compared with a mountain.</summary>
    public const double CityNameSize = 0.34;

    /// <summary>The width of the paper-coloured edge round letters, compared with their height.</summary>
    public const double LetterEdge = 0.2;

    /// <summary>A symbol or a text smaller than this on screen is left out, in pixels.</summary>
    public const double SmallestPixels = 3;

    // Each line's strokes, forgotten by themselves with the line they belong to.
    private readonly ConditionalWeakTable<DrawnLine, IReadOnlyList<PreparedInk>> preparedLines =
        new ConditionalWeakTable<DrawnLine, IReadOnlyList<PreparedInk>>();

    /// <summary>Paints what stands on top of the map mode's colours.</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    /// <param name="cityColours">The map mode's city colours, or null.</param>
    /// <param name="cityNames">False to leave out the names of the map's cities.</param>
    public void PaintOver(DrawingContext context, Viewport viewport, Size size, ICityColouring? cityColours, bool cityNames = true)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        PrepareColours();
        LastSymbolCount = 0;
        BoundingBox visible = viewport.VisibleMapBox(size.Width, size.Height);
        using (context.PushClip(new Rect(size)))
        using (context.PushTransform(MapToScreen(viewport)))
        {
            foreach (DrawnLine line in Sheet.Lines)
            {
                PaintLine(context, line, viewport, visible);
            }

            foreach (DrawnSymbol symbol in Sheet.Symbols)
            {
                PaintSymbol(context, symbol, viewport, visible);
            }

            foreach (City city in Sheet.Towns)
            {
                PaintCity(context, city, viewport, visible, cityColours, cityNames);
            }

            foreach (DrawnText text in Sheet.Texts)
            {
                if (text.Box.Touches(visible))
                {
                    PaintText(context, text, viewport);
                }
            }
        }
    }

    /// <summary>Paints the title of an exported picture, over everything else.</summary>
    /// <param name="context">Where to draw; screen pixels.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    /// <param name="frame">The title's frame.</param>
    /// <param name="words">The words inside it.</param>
    public void PaintTitle(DrawingContext context, Viewport viewport, Size size, DrawnSymbol frame, DrawnText words)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        using (context.PushTransform(MapToScreen(viewport)))
        {
            PaintSymbol(context, frame, viewport, viewport.VisibleMapBox(size.Width, size.Height));
            PaintText(context, words, viewport);
        }
    }

    /// <summary>Paints one symbol, in map units (also used for the marks of the tool).</summary>
    /// <param name="context">Where to draw; map units.</param>
    /// <param name="symbol">The symbol.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="visible">The part of the map on screen.</param>
    public void PaintSymbol(DrawingContext context, DrawnSymbol symbol, Viewport viewport, BoundingBox visible)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        ArgumentNullException.ThrowIfNull(viewport);
        double pixels = symbol.Size * viewport.Scale;
        if (pixels < SmallestPixels || !symbol.Box.Grow(symbol.Size * 0.4).Touches(visible))
        {
            return;
        }

        PrepareColours();
        LastSymbolCount++;
        if (symbol.PictureFile != null)
        {
            PaintPicture(context, symbol);
            return;
        }

        // On a small symbol the thinnest line gets thinner still, or a wood would become a black patch.
        double thinnest = InkPainter.FinestLine * Math.Clamp(pixels / 30, 0.45, 1);
        ink.PaintSymbol(context, symbol.Kind, symbol.Variant, new Point(symbol.Place.X, symbol.Place.Y), symbol.Size, symbol.Mirrored, thinnest / viewport.Scale);
    }

    // The user's own picture, standing on the symbol's place. One that was not found leaves the place empty.
    private void PaintPicture(DrawingContext context, DrawnSymbol symbol)
    {
        Bitmap? picture = OwnPictures?.Find(symbol.PictureFile);
        if (picture == null)
        {
            return;
        }

        double height = symbol.Size * symbol.PictureHeight;
        Matrix place = new Matrix(symbol.Mirrored ? -1 : 1, 0, 0, 1, symbol.Place.X, symbol.Place.Y);
        using (context.PushTransform(place))
        using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
        {
            context.DrawImage(picture, new Rect(-symbol.Size / 2, -height, symbol.Size, height));
        }
    }

    /// <summary>Paints one drawn line, in map units.</summary>
    /// <param name="context">Where to draw; map units.</param>
    /// <param name="line">The line.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="visible">The part of the map on screen.</param>
    public void PaintLine(DrawingContext context, DrawnLine line, Viewport viewport, BoundingBox visible)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(viewport);
        if (line.Box.Grow(line.Size).Touches(visible))
        {
            PrepareColours();
            ink.Paint(context, preparedLines.GetValue(line, made => InkPainter.Prepare(LineDrawings.For(made))), InkPainter.FinestLine / viewport.Scale);
        }
    }

    /// <summary>Paints one text, in map units.</summary>
    /// <param name="context">Where to draw; map units.</param>
    /// <param name="text">The text.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    public void PaintText(DrawingContext context, DrawnText text, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(viewport);
        if (text.Size * viewport.Scale >= SmallestPixels)
        {
            PrepareColours();
            PaintLetters(context, letters.Lay(text.Text, text.Style, text.Bend, text.Spacing), PlaceOf(text));
        }
    }

    /// <summary>The real box round a text on the map (the model can only guess it, as it knows no font).</summary>
    /// <param name="text">The text.</param>
    /// <returns>The box round its letters, turned and bent as they are.</returns>
    public BoundingBox BoxOf(DrawnText text)
    {
        List<Position> places = LetterPlaces(text);
        return places.Count == 0 ? text.Box : BoundingBox.Around(places).Grow(text.Size * 0.6);
    }

    /// <summary>True when a place of the map lies on a text, between two of its letters included.</summary>
    /// <param name="text">The text.</param>
    /// <param name="place">The place.</param>
    /// <param name="near">How far beside it still counts, in map units.</param>
    /// <returns>True for a hit.</returns>
    public bool Covers(DrawnText text, Position place, double near)
    {
        List<Position> places = LetterPlaces(text);
        double reach = (text.Size * 0.6) + near;
        for (int i = 0; i < places.Count; i++)
        {
            Position next = places[Math.Min(i + 1, places.Count - 1)];
            if (LineSimplifier.SquaredDistanceToSegment(place, places[i], next) <= reach * reach)
            {
                return true;
            }
        }

        return false;
    }

    // The middle of each letter, on the map.
    private List<Position> LetterPlaces(DrawnText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<Position> places = new List<Position>();
        foreach (PlacedLetter letter in letters.Lay(text.Text, text.Style, text.Bend, text.Spacing).Letters)
        {
            Point middle = letter.Where.Transform(default) * PlaceOf(text);
            places.Add(new Position(middle.X, middle.Y));
        }

        return places;
    }

    private static Matrix PlaceOf(DrawnText text)
    {
        return Matrix.CreateScale(text.Size, text.Size) * Matrix.CreateRotation(text.Angle * Math.PI / 180)
            * Matrix.CreateTranslation(text.Place.X, text.Place.Y);
    }

    // A dot in the colour of the city's value, exactly at its place, and its name on the right.
    private void PaintCity(DrawingContext context, City city, Viewport viewport, BoundingBox visible, ICityColouring? cityColours, bool cityNames)
    {
        double unit = Sheet.Unit;
        double height = unit * CityNameSize;
        double reach = unit * (1 + (city.Name.Length * CityNameSize * 0.6));
        if (!new BoundingBox(city.Position.X - unit, city.Position.Y - unit, city.Position.X + reach, city.Position.Y + unit).Touches(visible))
        {
            return;
        }

        Point centre = new Point(city.Position.X, city.Position.Y + (unit * 0.13));
        Color dot = cityColours?.CityColourOf(city.Id) ?? palette.Paper;
        double radius = Math.Max(unit * 0.055, 1.5 / viewport.Scale);
        context.DrawEllipse(new SolidColorBrush(dot), new Pen(new SolidColorBrush(palette.Ink), radius * 0.45), centre, radius, radius);
        if (cityNames && city.Name.Length > 0 && height * viewport.Scale >= SmallestPixels)
        {
            LaidText name = letters.Lay(city.Name, LetterStyle.Italic, 0, 0);
            double left = city.Position.X + (unit * FeatureDrawings.TownSize * 0.56);
            PaintLetters(context, name, Matrix.CreateScale(height, height)
                * Matrix.CreateTranslation(left + (name.Length * height / 2), centre.Y - (height * 0.2)));
        }
    }

    // Every letter's edge first, then every letter, so no edge covers the letter before.
    private void PaintLetters(DrawingContext context, LaidText text, Matrix place)
    {
        IBrush fill = new SolidColorBrush(palette.Ink);
        IPen edge = new Pen(new SolidColorBrush(palette.Paper, 0.8), LabelLetters.MadeSize * LetterEdge, lineJoin: PenLineJoin.Round);
        using (context.PushTransform(place))
        {
            foreach (PlacedLetter letter in text.Letters)
            {
                using (context.PushTransform(letter.Where))
                {
                    context.DrawGeometry(null, edge, letter.Shape);
                }
            }

            foreach (PlacedLetter letter in text.Letters)
            {
                using (context.PushTransform(letter.Where))
                {
                    context.DrawGeometry(fill, null, letter.Shape);
                }
            }
        }
    }
}
