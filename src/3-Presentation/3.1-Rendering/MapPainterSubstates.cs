// MapPainterSubstates.cs
//
// WHAT: another part of the MapPainter class ("partial class"): the names
// of SUBSTATES written over the shown map mode (0.50.0), while the provinces
// keep the colour of the state above them (SubstateNaming.cs says which).
//
// HOW THE TWO SETS OF NAMES STAY READABLE: the shown mode's own names (large,
// "FRANCE") are drawn first and paler, like a watermark; the substates'
// names come on top, in ordinary letters even when the look asks for
// capitals, so the two are never mistaken for each other. When no substate
// has a name to write (no state is under another), nothing is made paler.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The names of substates over the shown map mode (see the file header).</summary>
public sealed partial class MapPainter
{
    /// <summary>How opaque the shown mode's own names stay under the substates' names (0.35 = 35 % of the look's opacity).</summary>
    public const double UpperNameOpacity = 0.35;

    /// <summary>How large the substates' names are, compared with the look's size (0.8 = 80 %).</summary>
    public const double SubstateNameSize = 0.8;

    // The looks last made from the map's look (kept, so names are not placed again at every picture).
    private MapLook? substateLooksFrom;
    private MapLook? substateLook;
    private MapLook? upperLook;

    /// <summary>What to write for the substates, or null (the default) to write none.</summary>
    public IRegionNaming? Substates { get; set; }

    /// <summary>The names of the substates, kept between pictures.</summary>
    public NameLabels SubstateLabels { get; } = new NameLabels();

    /// <summary>The look of the substates' names, made from the map's look (also used by the SVG export).</summary>
    /// <param name="look">The map's look.</param>
    /// <returns>The same font and colours; always shown, a little smaller, in ordinary letters.</returns>
    public static MapLook SubstateLookOf(MapLook look)
    {
        return look with
        {
            ShowNames = true,
            HiddenModes = new List<string>(),
            Capitals = false,
            SizeFactor = look.SizeFactor * SubstateNameSize,
        };
    }

    /// <summary>The look of the shown mode's own names under the substates' names: the map's look, paler.</summary>
    /// <param name="look">The map's look.</param>
    /// <returns>The paler look.</returns>
    public static MapLook UpperLookOf(MapLook look)
    {
        return look with { TextOpacity = look.TextOpacity * UpperNameOpacity };
    }

    // Writes the shown mode's names (paler when substates are written), then the substates' names.
    private void PaintNamesAndSubstates(DrawingContext context, ProvinceShapes? shapes, Viewport viewport, Size size)
    {
        if (Substates == null || shapes == null)
        {
            Names.Paint(context, shapes, Colouring as IRegionNaming, Look, viewport, size);
            return;
        }

        if (!ReferenceEquals(substateLooksFrom, Look) || substateLook == null || upperLook == null)
        {
            substateLooksFrom = Look;
            substateLook = SubstateLookOf(Look);
            upperLook = UpperLookOf(Look);
        }

        SubstateLabels.MakeIfOutdated(shapes, Substates, substateLook);
        MapLook lookBelow = SubstateLabels.Count > 0 ? upperLook : Look;
        Names.Paint(context, shapes, Colouring as IRegionNaming, lookBelow, viewport, size);
        SubstateLabels.Paint(context, shapes, Substates, substateLook, viewport, size);
    }
}
