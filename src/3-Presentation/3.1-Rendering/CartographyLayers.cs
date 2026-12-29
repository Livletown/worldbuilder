// CartographyLayers.cs
//
// WHAT: the two sheets of the Cartography layer in MapView: one under the
// map (paper, sea, coasts), one above it (symbols, texts).
//
// WHY THE UPPER ONE SLIDES: drawing 1,200 symbols took about 0.3 s without a
// graphics card (measured). During a drag or a zoom, its last picture is
// moved and stretched instead, which costs almost nothing. The parts that
// come into view stay without symbols until the map is still.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>
/// The Cartography layer's sheet UNDER the map: paper, sea and coasts. Kept
/// as a picture, like the map, and invisible when the layer is off.
/// </summary>
internal sealed class CartographyUnderLayer : Control
{
    private readonly MapView owner;

    /// <summary>Creates the sheet for a map view.</summary>
    /// <param name="owner">The map view.</param>
    public CartographyUnderLayer(MapView owner)
    {
        this.owner = owner;
        IsHitTestVisible = false;
        IsVisible = false;
        CacheMode = new BitmapCache();
    }

    /// <summary>Draws the sheet.</summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        // Avalonia asks even invisible controls to draw (seen in a test).
        if (!owner.ShowsCartography)
        {
            return;
        }

        owner.CartographySheet();
        owner.CartographyPainter.PaintUnder(context, owner.Viewport, Bounds.Size);
    }
}

/// <summary>
/// The Cartography layer's sheet ABOVE the map: symbols and texts, then the
/// names of regions, which stay readable whatever the map's strength.
/// </summary>
internal sealed class CartographyOverLayer : Control
{
    /// <summary>With more symbols than this, the sheet slides during a movement instead of being drawn at every step.</summary>
    internal const int ManySymbols = 300;

    private readonly MapView owner;
    private readonly DispatcherTimer still = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };

    // Where the map was when the sheet was last drawn.
    private double drawnScale = 1;
    private double drawnX;
    private double drawnY;

    /// <summary>Creates the sheet for a map view.</summary>
    /// <param name="owner">The map view.</param>
    public CartographyOverLayer(MapView owner)
    {
        this.owner = owner;
        IsHitTestVisible = false;
        IsVisible = false;
        CacheMode = new BitmapCache();
        RenderTransformOrigin = RelativePoint.TopLeft;
        still.Tick += (sender, e) => Redraw();
    }

    /// <summary>
    /// How long the map must be still before the sheet is drawn again. Tests
    /// make it long, so that a slow computer cannot redraw before they look.
    /// </summary>
    internal TimeSpan StillFor
    {
        get => still.Interval;
        set => still.Interval = value;
    }

    /// <summary>Draws the sheet again, exactly.</summary>
    public void Redraw()
    {
        still.Stop();
        RenderTransform = null;
        InvalidateVisual();
    }

    /// <summary>Follows a pan or a zoom: with many symbols, slides the picture already drawn, and draws again once the map is still.</summary>
    public void Follow()
    {
        if (!owner.ShowsCartography || owner.CartographyPainter.LastSymbolCount <= ManySymbols)
        {
            Redraw();
            return;
        }

        // Then: screen = map * drawnScale + drawn. Now: screen = map * Scale + Offset.
        double grown = owner.Viewport.Scale / drawnScale;
        RenderTransform = new MatrixTransform(new Matrix(grown, 0, 0, grown,
            owner.Viewport.OffsetX - (drawnX * grown), owner.Viewport.OffsetY - (drawnY * grown)));
        still.Stop();
        still.Start();
    }

    /// <summary>Draws the sheet.</summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        // Avalonia asks even invisible controls to draw (seen in a test).
        if (!owner.ShowsCartography)
        {
            return;
        }

        drawnScale = owner.Viewport.Scale;
        drawnX = owner.Viewport.OffsetX;
        drawnY = owner.Viewport.OffsetY;
        owner.CartographySheet();
        owner.CartographyPainter.PaintOver(context, owner.Viewport, Bounds.Size, owner.Painter.Colouring as ICityColouring);
        if (owner.Cartography.Look.MapStrength > 0)
        {
            owner.Painter.PaintFronts(context, owner.Viewport, Bounds.Size);
            owner.Painter.PaintNames(context, owner.Shapes, owner.Viewport, Bounds.Size);
        }
    }
}
