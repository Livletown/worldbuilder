// MapPainterFlags.cs
//
// WHAT: another part of the MapPainter class ("partial class"): the FLAG of
// a state as the fill of its provinces (0.51.0, the project owner's request
// of 24 December 2026: flags "shouldn't appear as titles either but as the
// fill of provinces instead"). In a map mode of states, one flag covers the
// state's whole territory: it is made just large enough to cover the box
// around all its provinces, centred there, and cut to their shape. A state
// without a flag keeps its plain colour.
//
// WHY THE FLAG KEEPS ITS PROPORTIONS: pulled to the exact shape of a long
// thin state, a flag would be hard to recognise. So the part that sticks
// out of the box is cut off instead [inferred: the owner asked only for a fill].
//
// WHY THE SCREEN ASKS THROUGH A FUNCTION (FlagOfState): which flag a state
// has depends on the date shown and on the pictures the session keeps
// (EditingSession, subset 3.3); this subset only draws. Without the
// function (an export, a test) plain colours are drawn: the owner's
// characters-and-states spec 2.6 leaves flags out of exports for now.
//
// ORDER: the flags are drawn before the provinces; a province under a flag
// then gets only its border (PaintMap), so borders stay on top of flags.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Flags as the fill of provinces (see the file header).</summary>
public sealed partial class MapPainter
{
    private readonly StateAreas stateAreas = new StateAreas();

    // The states whose flag the picture being drawn shows.
    private readonly HashSet<string> flaggedStates = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// Gives the flag picture of a state at the date shown (by state ID), or
    /// null for none; null (the default) draws no flag at all.
    /// </summary>
    public Func<string, IImage?>? FlagOfState { get; set; }

    /// <summary>True (the default): states with a flag are filled with it. False: with their colour.</summary>
    public bool ShowFlags { get; set; } = true;

    /// <summary>How many flags the last picture drew (for tests).</summary>
    public int LastFlagCount
    {
        get { return flaggedStates.Count; }
    }

    // Draws the flag of every visible state that has one (the context is
    // already in map units) and remembers those states for HasFlagFill.
    private void PaintFlags(DrawingContext context, ProvinceShapes shapes, BoundingBox visible, int level)
    {
        flaggedStates.Clear();
        if (!ShowFlags || FlagOfState == null || Colouring is not IRegionNaming naming)
        {
            return;
        }

        foreach (KeyValuePair<string, StateArea> state in stateAreas.For(shapes, naming))
        {
            StateArea area = state.Value;
            IImage? flag = area.Box.Touches(visible) ? FlagOfState(state.Key) : null;
            if (flag == null || !(flag.Size.Width > 0) || !(flag.Size.Height > 0))
            {
                continue;
            }

            PaintFlag(context, flag, area, shapes, visible, level);
            flaggedStates.Add(state.Key);
        }
    }

    // Draws one state's fill, cut to its shape: its colour (for flags with
    // see-through parts), its flag, then the second map mode's colours.
    // The cut comes first: see-through fills need a separate sheet, which
    // is then only as large as the state, not as the window (much faster).
    private void PaintFlag(DrawingContext context, IImage flag, StateArea area, ProvinceShapes shapes, BoundingBox visible, int level)
    {
        Color colour = Shown(Colouring.ColourOf(shapes.ProvinceOf(area.ProvinceIds[0])));  // the same for all of them
        double opacity = Math.Clamp(FillOpacity, 0.0, 1.0);

        // "Full opacity handling": the layers are first put together, then
        // made see-through as ONE picture. Otherwise each part of the flag
        // would show the parts below it. Not needed (and slow) when solid.
        using (context.PushGeometryClip(area.ShapeAt(shapes, level)))
        using (context.PushRenderOptions(new RenderOptions { RequiresFullOpacityHandling = opacity < 1 }))
        using (context.PushOpacity(opacity))
        {
            BoundingBox box = area.Box;
            context.DrawRectangle(BrushOf(colour), null, new Rect(box.MinX, box.MinY, box.MaxX - box.MinX, box.MaxY - box.MinY));

            // The picture is drawn at its own size, scaled and moved by a
            // transform: Avalonia's vector pictures (DrawingImage) are placed
            // wrongly when asked to fill a far-away, resized rectangle directly
            // (their move is scaled too, and their clip then hides them).
            Rect place = CoveringPlace(flag.Size, box);
            Matrix move = Matrix.CreateScale(place.Width / flag.Size.Width, place.Height / flag.Size.Height)
                * Matrix.CreateTranslation(place.X, place.Y);
            using (context.PushTransform(move))
            {
                context.DrawImage(flag, new Rect(flag.Size));
            }

            if (ReferenceBlends)
            {
                PaintReferenceOverFlag(context, area, shapes, visible, level);
            }
        }
    }

    // Lays the second map mode's colours (0.45.0) over a flag, province by
    // province. Edges are not smoothed here ("Aliased"): two smoothed edges
    // side by side let a thin line of the flag through, which would show
    // every province inside one value.
    private void PaintReferenceOverFlag(DrawingContext context, StateArea area, ProvinceShapes shapes, BoundingBox visible, int level)
    {
        using (context.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased }))
        {
            foreach (string provinceId in area.ProvinceIds)
            {
                if (shapes.BoxOf(provinceId).Touches(visible))
                {
                    Color other = Shown(Reference!.ColourOf(shapes.ProvinceOf(provinceId)));
                    context.DrawGeometry(BrushOf(LaidColour(other)), null, shapes.GeometryAt(provinceId, level));
                }
            }
        }
    }

    /// <summary>
    /// Where a flag goes to cover a box: the smallest size that covers it
    /// without changing the flag's proportions, centred on the box.
    /// Example: a 3:2 flag over a box 100 wide and 100 high becomes 150
    /// wide and 100 high, and sticks out 25 on the left and on the right.
    /// </summary>
    /// <param name="flag">The flag picture's own size (not empty).</param>
    /// <param name="box">The box to cover, in map units.</param>
    /// <returns>The flag's rectangle, in map units.</returns>
    internal static Rect CoveringPlace(Size flag, BoundingBox box)
    {
        double boxWidth = box.MaxX - box.MinX;
        double boxHeight = box.MaxY - box.MinY;
        double scale = Math.Max(boxWidth / flag.Width, boxHeight / flag.Height);
        Size size = flag * scale;
        return new Rect(
            box.MinX + ((boxWidth - size.Width) / 2), box.MinY + ((boxHeight - size.Height) / 2),
            size.Width, size.Height);
    }

    // True when the picture being drawn fills this province with a flag.
    private bool HasFlagFill(string provinceId)
    {
        if (flaggedStates.Count == 0 || Colouring is not IRegionNaming naming)
        {
            return false;
        }

        string? key = naming.RegionKeyOf(provinceId);
        string? stateId = key == null ? null : naming.StateIdOfRegion(key);
        return stateId != null && flaggedStates.Contains(stateId);
    }
}
