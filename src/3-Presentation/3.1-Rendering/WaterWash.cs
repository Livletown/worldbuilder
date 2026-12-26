// WaterWash.cs
//
// WHAT: the soft band of watercolour in the sea along the coasts.
//
// HOW: the coast is traced with wider and wider see-through pens; where they
// lie one over the other the colour is stronger, so it fades out to sea.
//
// WHY PAINTED ONCE ON A SMALL PICTURE: tracing thousands of coast points
// with such wide pens for every picture would be wasted work while the map
// is dragged. The band is soft anyway: a small picture of it, enlarged,
// looks like real watercolour.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Paints the watercolour along the coasts (see the file header).</summary>
internal sealed class WaterWash
{
    /// <summary>The widths of the pens, compared with a mountain.</summary>
    public static readonly IReadOnlyList<double> Widths = new[] { 1.7, 1.25, 0.85, 0.5, 0.25 };

    /// <summary>How opaque each pen is.</summary>
    public const double Opacity = 0.17;

    // The longer side of the kept picture, in pixels.
    private const double PictureSide = 1400;

    private StreamGeometry? madeFrom;
    private Color madeColour;
    private double madeUnit;
    private RenderTargetBitmap? picture;
    private Rect area;

    /// <summary>Paints the band, in map units.</summary>
    /// <param name="context">Where to draw; map units.</param>
    /// <param name="land">The coastlines.</param>
    /// <param name="water">The colour of water.</param>
    /// <param name="unit">The usual width of a mountain, in map units.</param>
    public void Paint(DrawingContext context, StreamGeometry land, Color water, double unit)
    {
        if (picture == null || !ReferenceEquals(madeFrom, land) || madeColour != water || madeUnit != unit)
        {
            madeFrom = land;
            madeColour = water;
            madeUnit = unit;
            Make();
        }

        context.DrawImage(picture!, area);
    }

    private void Make()
    {
        area = madeFrom!.Bounds.Inflate(madeUnit);
        double scale = PictureSide / Math.Max(area.Width, area.Height);
        PixelSize size = new PixelSize(Math.Max(1, (int)Math.Ceiling(area.Width * scale)), Math.Max(1, (int)Math.Ceiling(area.Height * scale)));
        picture = new RenderTargetBitmap(size);
        using (DrawingContext context = picture.CreateDrawingContext())
        using (context.PushTransform(Matrix.CreateTranslation(-area.X, -area.Y) * Matrix.CreateScale(size.Width / area.Width, size.Height / area.Height)))
        {
            IBrush wash = new SolidColorBrush(madeColour, Opacity);
            foreach (double width in Widths)
            {
                context.DrawGeometry(null, new Pen(wash, width * madeUnit, lineJoin: PenLineJoin.Round), madeFrom);
            }
        }
    }
}
