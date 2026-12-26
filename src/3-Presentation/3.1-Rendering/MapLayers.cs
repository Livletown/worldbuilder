// MapLayers.cs
//
// WHAT: the two see-through sheets MapView is made of, stacked:
//   - MapLayer: the map itself (all visible provinces, then the lone lines,
//     then the rivers and cities of step 7b, then, since 0.19.0, the names
//     of regions on top of everything);
//   - HighlightLayer: only the thick outline round the province under the
//     cursor, and the marks of the editing tool (stroke, snap marker, selection).
//
// WHY: drawing the whole map takes tens of milliseconds on 10,000
// provinces (step 3 speed test). Moving the cursor only changes the
// highlight, so only the thin top sheet is redrawn. The map sheet is kept
// as a ready-made picture (Avalonia's "BitmapCache") and simply copied to
// the screen, until a pan, a zoom or an edit really changes it.
// The layers do not react to the mouse: MapView handles all input.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The bottom sheet of MapView: the map (see the file header).</summary>
internal sealed class MapLayer : Control
{
    private readonly MapView owner;

    /// <summary>Creates the sheet for a map view.</summary>
    /// <param name="owner">The map view whose map, viewport and painter are drawn.</param>
    public MapLayer(MapView owner)
    {
        this.owner = owner;
        IsHitTestVisible = false;
        CacheMode = new BitmapCache();
    }

    /// <summary>Draws the map (called by Avalonia when this sheet was invalidated).</summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        if (owner.ShowsCartography && owner.Cartography.Look.MapStrength <= 0)
        {
            return;  // only paper and drawings are wanted
        }

        owner.Painter.PaintMap(context, owner.Shapes, owner.Viewport, Bounds.Size);
        owner.Painter.PaintLoneLines(context, owner.Lone, owner.Viewport, Bounds.Size);
        if (!owner.ShowsCartography || !owner.Cartography.Look.InkFeatures)
        {
            FeaturePainter.Paint(context, owner.Features, owner.Viewport, Bounds.Size, owner.Painter.Colouring as ICityColouring);
        }

        owner.Painter.PaintReferenceNames(context, owner.Shapes, owner.Viewport, Bounds.Size);  // under the shown mode's names
        if (!owner.ShowsCartography)
        {
            // Otherwise the names are written above the symbols (CartographyOverLayer).
            owner.Painter.PaintNames(context, owner.Shapes, owner.Viewport, Bounds.Size);
        }
    }
}

/// <summary>The top sheet of MapView: the highlight round the hovered province (see the file header).</summary>
internal sealed class HighlightLayer : Control
{
    private readonly MapView owner;

    /// <summary>Creates the sheet for a map view.</summary>
    /// <param name="owner">The map view whose hovered province is outlined.</param>
    public HighlightLayer(MapView owner)
    {
        this.owner = owner;
        IsHitTestVisible = false;
    }

    /// <summary>Draws the highlight (called by Avalonia when this sheet was invalidated).</summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        if (owner.Tool == null || owner.Tool.OutlinesProvince)
        {
            owner.Painter.PaintHighlight(context, owner.Shapes, owner.Viewport, Bounds.Size, owner.HoveredProvinceId);
        }

        if (owner.Tool != null)
        {
            using (context.PushClip(new Rect(Bounds.Size)))
            {
                owner.Tool.PaintOverlay(context, owner.Viewport);
            }
        }

        // The right-button tool's marks show only while it is being used.
        if (owner.RightButtonTool != null && owner.RightToolActive)
        {
            using (context.PushClip(new Rect(Bounds.Size)))
            {
                owner.RightButtonTool.PaintOverlay(context, owner.Viewport);
            }
        }
    }
}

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
    private readonly MapView owner;

    /// <summary>Creates the sheet for a map view.</summary>
    /// <param name="owner">The map view.</param>
    public CartographyOverLayer(MapView owner)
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
        owner.CartographyPainter.PaintOver(context, owner.Viewport, Bounds.Size, owner.Painter.Colouring as ICityColouring);
        if (owner.Cartography.Look.MapStrength > 0)
        {
            owner.Painter.PaintNames(context, owner.Shapes, owner.Viewport, Bounds.Size);
        }
    }
}
