// MapPainterFlags.cs
//
// WHAT: another part of the MapPainter class ("partial class"): the FLAG of
// a state as the fill of its provinces (0.49.0, the project owner's request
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

            Color colour = Colouring.ColourOf(shapes.ProvinceOf(area.AnyProvinceId));
            PaintFlag(context, flag, area.Box, area.ShapeAt(shapes, level), colour);
            flaggedStates.Add(state.Key);
        }
    }

    // Draws one flag over a box, cut to a shape. The state's colour goes
    // under it, for flags with see-through parts.
    private void PaintFlag(DrawingContext context, IImage flag, BoundingBox box, Geometry shape, Color colour)
    {
        // The picture is drawn at its own size, scaled and moved by a
        // transform: Avalonia's vector pictures (DrawingImage) are placed
        // wrongly when asked to fill a far-away, resized rectangle directly
        // (their move is scaled too, and their clip then hides them).
        Rect place = CoveringPlace(flag, box);
        Matrix move = Matrix.CreateScale(place.Width / flag.Size.Width, place.Height / flag.Size.Height)
            * Matrix.CreateTranslation(place.X, place.Y);

        // "Full opacity handling": the colour and the flag are first put
        // together, then made see-through as ONE picture. Otherwise each
        // part of the flag would show the parts below it.
        using (context.PushRenderOptions(new RenderOptions { RequiresFullOpacityHandling = true }))
        using (context.PushOpacity(Math.Clamp(FillOpacity, 0.0, 1.0)))
        using (context.PushGeometryClip(shape))
        {
            context.DrawRectangle(BrushOf(colour), null, new Rect(box.MinX, box.MinY, box.MaxX - box.MinX, box.MaxY - box.MinY));
            using (context.PushTransform(move))
            {
                context.DrawImage(flag, new Rect(flag.Size));
            }
        }
    }

    /// <summary>
    /// Where a flag goes to cover a box: the smallest size that covers it
    /// without changing the flag's proportions, centred on the box.
    /// Example: a 3:2 flag over a box 100 wide and 100 high becomes 150
    /// wide and 100 high, and sticks out 25 on the left and on the right.
    /// </summary>
    /// <param name="flag">The flag picture.</param>
    /// <param name="box">The box to cover, in map units.</param>
    /// <returns>The flag's rectangle, in map units.</returns>
    internal static Rect CoveringPlace(IImage flag, BoundingBox box)
    {
        double boxWidth = box.MaxX - box.MinX;
        double boxHeight = box.MaxY - box.MinY;
        Size size = FlagPictures.SizeAtHeight(flag, boxHeight);
        if (size.Width < boxWidth)
        {
            size = size * (boxWidth / size.Width);
        }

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

    // What is drawn over a flag for one province: the second map mode's
    // colour when it is laid over the fills (0.45.0), and the border.
    private void PaintOverFlag(DrawingContext context, Province province, Geometry outline, Pen? borderPen)
    {
        IBrush? laid = null;
        if (ReferenceBlends)
        {
            laid = BrushOf(LaidColour(WithOpacity(Reference!.ColourOf(province))));
        }

        if (laid != null || borderPen != null)
        {
            context.DrawGeometry(laid, borderPen, outline);
        }
    }
}
