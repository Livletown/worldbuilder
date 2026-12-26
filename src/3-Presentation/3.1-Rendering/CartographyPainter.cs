// CartographyPainter.cs
//
// WHAT: paints the Cartography layer in two passes. The ordinary map mode is
// painted between them, pale, by its own painter:
//   PaintUnder: paper, sea, land, coastline, frame;
//   PaintOver (CartographyPainterOver.cs): lines, symbols, texts.
//
// WHY TWO PASSES: colours of provinces must tint the paper but never cover
// the drawings.
//
// THE SEA IS PAINTED FIRST, on both sides of the coasts; the land, painted
// afterwards with the same paper, hides what fell on its side. So no shape
// ever has to be cut along a coast, which would be slow and fragile.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Paints the Cartography layer (see the file header).</summary>
public sealed partial class CartographyPainter
{
    /// <summary>The side of a repeated piece of paper, compared with a mountain.</summary>
    public const double PaperTile = 30;

    /// <summary>The many close lines of the sea may be this much thinner than any other, or together they would look black.</summary>
    public const double SeaLines = 0.6;

    private readonly InkPainter ink = new InkPainter();
    private readonly CartographyLetters letters = new CartographyLetters();
    private readonly KeptInk coastStrokes = new KeptInk();
    private readonly KeptInk dots = new KeptInk();
    private readonly KeptInk windLines = new KeptInk();
    private readonly KeptInk frame = new KeptInk();
    private readonly WaterWash wash = new WaterWash();

    private InkPalette palette = new InkPalette(CartographyLook.Default);
    private CartographyLook? paletteLook;
    private Bitmap? paperPicture;
    private Color paperColour;

    private object? landFrom;
    private StreamGeometry exactLand = new StreamGeometry();
    private StreamGeometry coarseLand = new StreamGeometry();

    /// <summary>Creates a painter with a sheet of its own (for the screen).</summary>
    public CartographyPainter()
        : this(new CartographySheet())
    {
    }

    /// <summary>Creates a painter for a sheet already worked out (for an exported picture).</summary>
    /// <param name="sheet">The sheet.</param>
    public CartographyPainter(CartographySheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        Sheet = sheet;
    }

    /// <summary>What is painted.</summary>
    public CartographySheet Sheet { get; }

    /// <summary>The longest side of the user's own symbol pictures kept in memory, in pixels: a map in a large exported picture needs more than a portrait.</summary>
    public const int LargestOwnPicture = 1024;

    /// <summary>The user's own pictures, for the symbols that show one; null when there are none.</summary>
    public PortraitPictures? OwnPictures { get; set; }

    /// <summary>How many symbols the last picture drew (for tests and speed reports).</summary>
    public int LastSymbolCount { get; private set; }

    /// <summary>Paints what lies under the map mode's colours.</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    public void PaintUnder(DrawingContext context, Viewport viewport, Size size)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        PrepareColours();
        PrepareLand();
        IBrush paper = PaperBrush();
        double finest = InkPainter.FinestLine / viewport.Scale;
        BoundingBox visible = viewport.VisibleMapBox(size.Width, size.Height);
        using (context.PushClip(new Rect(size)))
        using (context.PushTransform(MapToScreen(viewport)))
        {
            context.FillRectangle(paper, ToRect(visible));
            if (Sheet.Inner == null)
            {
                return;
            }

            // Without a frame the sea simply fades out, so nothing is cut.
            using (Sheet.Look.Frame != FrameChoice.None ? context.PushClip(ToRect(Sheet.Inner.Value)) : default(DrawingContext.PushedState?))
            {
                PaintSea(context, paper, viewport, visible, finest);
                bool closeUp = viewport.Scale * Sheet.Unit > 60;
                StreamGeometry land = closeUp ? exactLand : coarseLand;
                IPen coastPen = new Pen(new SolidColorBrush(palette.Ink), Math.Max(Sheet.Unit * CoastDrawings.CoastWidth, finest), lineJoin: PenLineJoin.Round);
                context.DrawGeometry(paper, coastPen, land);
            }

            ink.Paint(context, frame.Of(Sheet.Frame), finest);
        }
    }

    private void PaintSea(DrawingContext context, IBrush paper, Viewport viewport, BoundingBox visible, double finest)
    {
        ink.Paint(context, dots.Of(Sheet.SeaDots), finest);
        if (Sheet.Look.Coast == CoastChoice.Ripples)
        {
            PaintRipples(context, paper, finest);
        }

        if (Sheet.Look.Coloured)
        {
            wash.Paint(context, coarseLand, palette.ColourOf(InkTone.Water), Sheet.Unit);
        }

        ink.Paint(context, coastStrokes.Of(Sheet.CoastStrokes), finest * SeaLines);
        ink.Paint(context, windLines.Of(Sheet.WindLines), finest * SeaLines);
        foreach (DrawnSymbol wave in Sheet.SeaWaves)
        {
            PaintSymbol(context, wave, viewport, visible);
        }
    }

    // Lines that follow the coast: the coast traced with a wide pen in ink,
    // then with a slightly narrower one in paper, which leaves a thin line at
    // the edge; again and again, nearer and nearer.
    private void PaintRipples(DrawingContext context, IBrush paper, double finest)
    {
        double line = Math.Max(Sheet.Unit * 0.012, finest);
        IBrush inkBrush = new SolidColorBrush(palette.Ink);
        foreach (double distance in CoastDrawings.RippleDistances())
        {
            double width = 2 * distance * Sheet.Unit;
            context.DrawGeometry(null, new Pen(inkBrush, width + line, lineJoin: PenLineJoin.Round), coarseLand);
            context.DrawGeometry(null, new Pen(paper, width - line, lineJoin: PenLineJoin.Round), coarseLand);
        }
    }

    private void PrepareColours()
    {
        if (!ReferenceEquals(paletteLook, Sheet.Look))
        {
            paletteLook = Sheet.Look;
            palette = new InkPalette(Sheet.Look);
        }

        ink.Use(palette);
        if (paperPicture == null || paperColour != palette.Paper)
        {
            // Not disposed at once: a cached sheet of the screen may still use the old one.
            paperColour = palette.Paper;
            paperPicture = PaperTexture.Make(palette.Paper, PaperStrength(Sheet.Look));
        }
    }

    /// <summary>How strongly the paper is stained.</summary>
    /// <param name="look">The layer's look.</param>
    /// <returns>From 0 (one colour) to 1.</returns>
    public static double PaperStrength(CartographyLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.Paper == PaperChoice.Parchment ? 0.8 : 0.2;
    }

    private void PrepareLand()
    {
        if (!ReferenceEquals(landFrom, Sheet.CoarseCoastlines))
        {
            landFrom = Sheet.CoarseCoastlines;
            exactLand = LandOf(Sheet.Coastlines);
            coarseLand = LandOf(Sheet.CoarseCoastlines);
        }
    }

    // The coastlines as one shape; "even-odd" makes a ring inside another one a hole.
    private static StreamGeometry LandOf(IReadOnlyList<List<Position>> rings)
    {
        StreamGeometry land = new StreamGeometry();
        using (StreamGeometryContext path = land.Open())
        {
            path.SetFillRule(FillRule.EvenOdd);
            foreach (List<Position> ring in rings)
            {
                path.BeginFigure(new Point(ring[0].X, ring[0].Y), true);
                for (int i = 1; i < ring.Count; i++)
                {
                    path.LineTo(new Point(ring[i].X, ring[i].Y));
                }

                path.EndFigure(true);
            }
        }

        return land;
    }

    private ImageBrush PaperBrush()
    {
        // The size is given by a transform, not by DestinationRect: Avalonia
        // first paints a tile as large as that rectangle, in map units, which
        // on a big map took half a second per picture (measured).
        double grow = PaperTile * Sheet.Unit / PaperTexture.Side;
        return new ImageBrush(paperPicture)
        {
            TileMode = TileMode.Tile,
            DestinationRect = new RelativeRect(0, 0, PaperTexture.Side, PaperTexture.Side, RelativeUnit.Absolute),
            Transform = new MatrixTransform(Matrix.CreateScale(grow, grow)),
        };
    }

    private static Matrix MapToScreen(Viewport viewport)
    {
        return new Matrix(viewport.Scale, 0, 0, viewport.Scale, viewport.OffsetX, viewport.OffsetY);
    }

    private static Rect ToRect(BoundingBox box)
    {
        return new Rect(box.MinX, box.MinY, box.MaxX - box.MinX, box.MaxY - box.MinY);
    }

    // Strokes prepared once, and again only when the sheet gives a new list.
    private sealed class KeptInk
    {
        private object? madeFrom;
        private IReadOnlyList<PreparedInk> shapes = new List<PreparedInk>();

        public IReadOnlyList<PreparedInk> Of(IReadOnlyList<InkStroke> strokes)
        {
            if (!ReferenceEquals(madeFrom, strokes))
            {
                madeFrom = strokes;
                shapes = InkPainter.Prepare(strokes);
            }

            return shapes;
        }
    }
}
