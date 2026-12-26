// MapPainterReference.cs
//
// WHAT: another part of the MapPainter class ("partial class"): a SECOND
// map mode drawn over the shown one, to look at while painting (0.45.0,
// the project owner's request of 8 December 2026: "paint some attributes
// while looking at other attributes that are already fixed", for example
// painting cultures while seeing the terrain). He chose two ways, which can
// be switched on separately:
//   1. Borders and names: the borders between the second mode's values are
//      drawn on top in their own colour (purple, dashed, with a light edge
//      so they show on any fill), and the names of its regions are written
//      in italics, in the same colour.
//   2. See-through blend: the second mode's colours are mixed into the
//      shown mode's colours at a chosen strength (0 = not at all).
//
// WHY A SEPARATE COLOUR AND DASHES: the shown mode may draw its own value
// borders (MapPainterBorders.cs); the second mode's borders must not be
// mistaken for them. Coasts are left out: they are the same in every mode.
//
// WHY NOT SAVED: this is a way of looking at the map while working, like
// the zoom; it is not part of the map, so the file format does not change.
// Exports (subset 3.4) draw only the shown mode.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>A second map mode drawn over the shown one (see the file header).</summary>
public sealed partial class MapPainter
{
    /// <summary>The colour of the second map mode's borders and names, unless the theme gives another (ReferenceInk).</summary>
    public static readonly Color ReferenceColour = Color.FromRgb(0x8E, 0x1F, 0xA8);

    /// <summary>The light edge under the second map mode's borders, so they show on dark fills too.</summary>
    public static readonly Color ReferenceEdgeColour = Color.FromArgb(0xC0, 0xFF, 0xFF, 0xFF);

    /// <summary>Width of the second map mode's borders on screen, in pixels.</summary>
    public const double ReferenceBorderPixels = 2.2;

    /// <summary>How large the second map mode's names are, compared with the shown mode's (0.6 = 60 %).</summary>
    public const double ReferenceNameSize = 0.6;

    // The look the second mode's names were last made with, and the look it was made from.
    private MapLook? referenceLookFrom;
    private MapLook? referenceLook;
    private double referenceOpacity;

    /// <summary>The second map mode, looked at while painting the shown one; null for none (the default).</summary>
    public IProvinceColouring? Reference { get; set; }

    /// <summary>True (the default): the second map mode's borders and names are drawn.</summary>
    public bool ReferenceBorders { get; set; } = true;

    /// <summary>
    /// How strongly the second map mode's colours are laid over the shown
    /// mode's, from 0 (not at all, the default) to 1 (only the second mode's
    /// colours show). Example: 0.4 mixes 60 % of the shown colour with 40 %
    /// of the second mode's.
    /// </summary>
    public double ReferenceOpacity
    {
        get { return referenceOpacity; }
        set
        {
            referenceOpacity = value;

            // Each strength gives new mixed colours: forget the old brushes,
            // or dragging the slider would keep thousands of unused ones.
            brushes.Clear();
        }
    }

    /// <summary>The names of the second map mode's regions, kept between pictures.</summary>
    public NameLabels ReferenceNames { get; } = new NameLabels();

    // True when the second mode's colours are laid over the fills.
    private bool ReferenceBlends
    {
        get { return Reference != null && ReferenceOpacity > 0; }
    }

    // Draws one province with the second mode's colour mixed into its fill.
    // A plain fill is mixed in code (plain arithmetic, see Mix), so the
    // province is drawn once and its seam outline has the mixed colour too:
    // a seam in the unmixed colour would show every province inside a value
    // (review of 0.45.0). A striped province (format 1.11) gets its stripes,
    // then the second mode's colour laid over them, then its border.
    private void PaintBlendedProvince(DrawingContext context, Province province, Geometry outline, Color colour, Pen? borderPen,
        IReadOnlyList<Color>? stripes, BoundingBox visible, Viewport viewport)
    {
        Color other = WithOpacity(ScreenColourOf(Reference!, province));
        double strength = Math.Clamp(ReferenceOpacity, 0.0, 1.0);
        if (stripes == null)
        {
            Color mixed = Mix(colour, other, strength);
            context.DrawGeometry(BrushOf(mixed), borderPen ?? SeamPen(mixed, viewport), outline);
            return;
        }

        context.DrawGeometry(BrushOf(colour), null, outline);
        PaintStripes(context, outline, visible, stripes, StripePixels / viewport.Scale);
        context.DrawGeometry(BrushOf(LaidColour(other)), borderPen, outline);
    }

    // A colour of the second mode, made see-through by the chosen strength,
    // to lay over stripes or a flag (MapPainterFlags.cs).
    private Color LaidColour(Color other)
    {
        double strength = Math.Clamp(ReferenceOpacity, 0.0, 1.0);
        return Color.FromArgb((byte)Math.Round(other.A * strength), other.R, other.G, other.B);
    }

    /// <summary>
    /// Mixes two colours: each channel goes from the first colour's value
    /// towards the second's by the given share. Example: red (200, 0, 0) and
    /// blue (0, 0, 200) mixed at 0.25 give (150, 0, 50).
    /// </summary>
    /// <param name="first">The colour at share 0.</param>
    /// <param name="second">The colour at share 1.</param>
    /// <param name="share">From 0 to 1.</param>
    /// <returns>The mixed colour (alpha mixed the same way).</returns>
    public static Color Mix(Color first, Color second, double share)
    {
        return Color.FromArgb(MixChannel(first.A, second.A, share), MixChannel(first.R, second.R, share),
            MixChannel(first.G, second.G, share), MixChannel(first.B, second.B, share));
    }

    private static byte MixChannel(byte first, byte second, double share)
    {
        return (byte)Math.Round(first + (second - first) * share);
    }

    // Draws the borders between the second mode's values (not coasts), dashed, on a light edge.
    private void PaintReferenceBorders(DrawingContext context, ProvinceShapes shapes, BoundingBox visible, int level, Viewport viewport)
    {
        if (!ReferenceBorders || Reference is not IRegionNaming naming)
        {
            return;
        }

        Dictionary<string, string?> keyOf = new Dictionary<string, string?>();
        HashSet<string> seen = new HashSet<string>();
        StreamGeometry lines = new StreamGeometry();
        bool any = false;
        using (StreamGeometryContext draw = lines.Open())
        {
            foreach (string provinceId in shapes.Index.FindTouching(visible))
            {
                foreach (ProvinceRing ring in shapes.ProvinceOf(provinceId).Rings)
                {
                    foreach (BorderStep step in ring.Steps)
                    {
                        if (seen.Add(step.BorderId) && shapes.ProvincesUsing(step.BorderId).Count == 2
                            && SeparatesValues(shapes, naming, step.BorderId, keyOf))
                        {
                            AddLine(draw, shapes.BorderLineAt(step.BorderId, level));
                            any = true;
                        }
                    }
                }
            }
        }

        if (!any)
        {
            return;
        }

        double width = ReferenceBorderPixels / viewport.Scale;
        Pen edge = new Pen(BrushOf(ReferenceEdgeColour), 2 * width, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        Pen dashed = new Pen(BrushOf(ReferenceInk), width, new DashStyle(new double[] { 3, 1.5 }, 0), PenLineCap.Flat, PenLineJoin.Round);
        context.DrawGeometry(null, edge, lines);
        context.DrawGeometry(null, dashed, lines);
    }

    /// <summary>Writes the names of the second map mode's regions (when there is one and its borders and names are on).</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="shapes">The prepared provinces, or null.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    public void PaintReferenceNames(DrawingContext context, ProvinceShapes? shapes, Viewport viewport, Size size)
    {
        if (Reference == null || !ReferenceBorders)
        {
            return;
        }

        ReferenceNames.Paint(context, shapes, Reference as IRegionNaming, ReferenceLookOf(Look), viewport, size);
    }

    // The map's look for the second mode's names: always shown, smaller, in
    // italics and in the second mode's colour, so they read as the "other"
    // names when the shown mode's names are written too. Made again only when the map's look changes,
    // so the names are not placed again at every picture (NameLabels.cs).
    private MapLook ReferenceLookOf(MapLook look)
    {
        if (referenceLook == null || !ReferenceEquals(referenceLookFrom, look))
        {
            referenceLookFrom = look;
            referenceLook = look with
            {
                ShowNames = true,
                HiddenModes = new List<string>(),
                Italic = true,
                Bold = false,
                OutlineColour = new MapColour(0xFF, 0xFF, 0xFF),
                SizeFactor = look.SizeFactor * ReferenceNameSize,
                TextColour = new MapColour(ReferenceInk.R, ReferenceInk.G, ReferenceInk.B),
            };
        }

        return referenceLook;
    }
}
