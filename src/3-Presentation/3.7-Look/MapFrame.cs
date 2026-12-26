// MapFrame.cs (subset 3.7 Look)
//
// WHAT: the frame around the map in the "Cartographer" theme: a band cut in
// dark and light parts between two ink lines, with a small square in each
// corner. Mapmakers call it a "neatline with a graduated border"; on real
// maps each part stands for so many degrees. Here it is only a frame.
//   <look:MapFrame> ...the map... </look:MapFrame>
//
// WHY A CONTROL: its band is as wide as "MapFrameWidth" of the theme says.
// The sober themes say 0: nothing is drawn, and the map fills the room.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Look;

/// <summary>A map frame around one control (see the file header).</summary>
public sealed class MapFrame : Decorator
{
    /// <summary>The property behind <see cref="Band"/>.</summary>
    public static readonly StyledProperty<double> BandProperty = AvaloniaProperty.Register<MapFrame, double>(nameof(Band));

    // How long a dark or light part is, about: the side is divided in equal parts near this length.
    private const double PartLength = 46;

    static MapFrame()
    {
        AffectsMeasure<MapFrame>(BandProperty);
        AffectsRender<MapFrame>(BandProperty);
    }

    /// <summary>Creates the frame; its width comes from the theme.</summary>
    public MapFrame()
    {
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();
    }

    /// <summary>The width of the frame, in pixels; 0 for no frame.</summary>
    public double Band
    {
        get { return GetValue(BandProperty); }
        set { SetValue(BandProperty, value); }
    }

    /// <summary>The number of parts of a side: odd, so that both ends are dark.</summary>
    /// <param name="length">The side's length in pixels, without the corners.</param>
    /// <returns>At least 1. Example: 460 pixels give 11 parts.</returns>
    public static int PartsOf(double length)
    {
        int parts = Math.Max(1, (int)Math.Round(length / PartLength));
        return parts % 2 == 0 ? parts + 1 : parts;
    }

    /// <summary>Draws the frame; the map is drawn by itself, inside.</summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        double width = Bounds.Width;
        double height = Bounds.Height;
        if (Band <= 0 || width < 4 * Band || height < 4 * Band)
        {
            return;
        }

        IBrush ink = UiColours.BrushOf(this, UiColours.CardTextBrush);
        IBrush paper = UiColours.BrushOf(this, UiColours.CardBrush);
        context.FillRectangle(paper, new Rect(0, 0, width, height));
        DrawSides(context, ink, width, height);

        // The corners: a square in a square.
        foreach (Point corner in new[] { new Point(0, 0), new Point(width - Band, 0), new Point(0, height - Band), new Point(width - Band, height - Band) })
        {
            Rect square = new Rect(corner, new Size(Band, Band));
            context.FillRectangle(paper, square);
            context.FillRectangle(ink, square.Deflate(Band / 3));
        }

        Pen thin = new Pen(ink, 1);
        context.DrawRectangle(null, thin, new Rect(0.5, 0.5, width - 1, height - 1));
        context.DrawRectangle(null, thin, new Rect(Band - 0.5, Band - 0.5, width - (2 * Band) + 1, height - (2 * Band) + 1));
    }

    /// <summary>The room the map asks for, and the frame.</summary>
    /// <param name="availableSize">The room there is.</param>
    /// <returns>The room taken.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        Thickness frame = new Thickness(Band);
        Child?.Measure(availableSize.Deflate(frame));
        return (Child?.DesiredSize ?? default).Inflate(frame);
    }

    /// <summary>Puts the map inside the frame.</summary>
    /// <param name="finalSize">The room given.</param>
    /// <returns>The same.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        Child?.Arrange(new Rect(finalSize).Deflate(new Thickness(Band)));
        return finalSize;
    }

    // Every second part is dark, in the middle of the band's width, with paper on both sides of it.
    private void DrawSides(DrawingContext context, IBrush ink, double width, double height)
    {
        double thickness = Band - 6;
        double acrossLength = width - (2 * Band);
        int acrossParts = PartsOf(acrossLength);
        double acrossPart = acrossLength / acrossParts;
        for (int i = 0; i < acrossParts; i += 2)
        {
            double left = Band + (i * acrossPart);
            context.FillRectangle(ink, new Rect(left, 3, acrossPart, thickness));
            context.FillRectangle(ink, new Rect(left, height - Band + 3, acrossPart, thickness));
        }

        double downLength = height - (2 * Band);
        int downParts = PartsOf(downLength);
        double downPart = downLength / downParts;
        for (int i = 0; i < downParts; i += 2)
        {
            double top = Band + (i * downPart);
            context.FillRectangle(ink, new Rect(3, top, thickness, downPart));
            context.FillRectangle(ink, new Rect(width - Band + 3, top, thickness, downPart));
        }
    }
}
