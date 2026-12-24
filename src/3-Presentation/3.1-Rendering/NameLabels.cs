// NameLabels.cs
//
// WHAT: the names of regions written on the map (0.19.0, the project
// owner's request of 6 December 2026, after a Crusader Kings religion map):
// in the shown map mode, each area of touching provinces with the same
// value gets its name, large, along a gentle curve that follows its shape.
// Where each name goes is worked out by the model (subset 1.8,
// MapLabeller); this class measures the names in the chosen font, turns
// each letter into place along its path, and draws them with an outline.
//
// WHY KEPT, AND WHEN MADE AGAIN: placing every name takes some time (a
// grid per region), far too much for every pan or zoom. The names are kept
// in map units, so panning and zooming only move them; they are made again
// only when something they depend on changed: the provinces (the shapes'
// Version), the values (the map mode's ValuesVersion, a new attribute book
// at every change or date), the map mode, or a setting of the look that
// moves names (font, capitals, spacing, shape, size; see SameLayout).
//
// Small names: a name whose letters would be smaller on screen than the
// look's SmallestPixels is not drawn (zoom in to see it), as in Paradox games.
//
// Flags (format 1.20): in a map mode of states, a state's flag is drawn
// just before its name (NameLabelFlags.cs).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Makes, keeps and draws the names of regions (see the file header).</summary>
public sealed partial class NameLabels
{
    private List<DrawnName> names = new List<DrawnName>();

    // What the kept names were made from (compared by reference).
    private ProvinceShapes? madeFromShapes;
    private long madeFromVersion = -1;
    private IRegionNaming? madeFromNaming;
    private object? madeFromValues;
    private MapLook? madeFromLook;
    private LabelLetters? letters;
    private MapLook? lettersLook;

    /// <summary>How many names were placed the last time they were made (for tests).</summary>
    public int Count
    {
        get { return names.Count; }
    }

    /// <summary>How many names the last picture drew (for tests: small ones are skipped).</summary>
    public int LastDrawnCount { get; private set; }

    /// <summary>Draws the names of the shown map mode (making them again first if needed).</summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="shapes">The prepared provinces, or null.</param>
    /// <param name="naming">What to name: the shown map mode, or the substates over it (MapPainterSubstates.cs); null for nothing.</param>
    /// <param name="look">How names look, and whether they are shown in this map mode.</param>
    /// <param name="viewport">The current pan and zoom.</param>
    /// <param name="size">The size of the drawing area in pixels.</param>
    public void Paint(DrawingContext context, ProvinceShapes? shapes, IRegionNaming? naming, MapLook look, Viewport viewport, Size size)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(viewport);
        LastDrawnCount = 0;
        LastFlagCount = 0;
        if (shapes == null || naming == null || !look.ShowsNamesIn(naming.ModeKey))
        {
            return;
        }

        MakeIfOutdated(shapes, naming, look);
        BoundingBox visible = viewport.VisibleMapBox(size.Width, size.Height);
        IBrush fill = new ImmutableSolidColorBrush(ToColour(look.TextColour));
        Pen? outline = look.OutlineWidth > 0
            ? new Pen(new ImmutableSolidColorBrush(ToColour(look.OutlineColour)), 2 * look.OutlineWidth * LabelLetters.MadeSize, lineJoin: PenLineJoin.Round)
            : null;
        Matrix mapToScreen = new Matrix(viewport.Scale, 0, 0, viewport.Scale, viewport.OffsetX, viewport.OffsetY);
        using (context.PushClip(new Rect(size)))
        using (context.PushTransform(mapToScreen))
        {
            foreach (DrawnName name in names)
            {
                if (name.Size * viewport.Scale < look.SmallestPixels || !name.Box.Touches(visible))
                {
                    continue;
                }

                using (context.PushOpacity(look.TextOpacity))
                {
                    // Every outline first, then every letter, so one letter's
                    // outline never covers its neighbour.
                    if (outline != null)
                    {
                        DrawLetters(context, name, null, outline);
                    }

                    DrawLetters(context, name, fill, null);
                }

                // At full opacity: the look's text opacity makes letters faint, not pictures.
                DrawFlag(context, name, naming);  // format 1.20, NameLabelFlags.cs

                LastDrawnCount++;
            }
        }
    }

    private static void DrawLetters(DrawingContext context, DrawnName name, IBrush? fill, Pen? pen)
    {
        foreach (PlacedLetter letter in name.Letters)
        {
            using (context.PushTransform(letter.Where))
            {
                context.DrawGeometry(fill, pen, letter.Shape);
            }
        }
    }

    /// <summary>Makes the names again when anything they depend on changed (see the file header), without drawing them.</summary>
    /// <param name="shapes">The prepared provinces.</param>
    /// <param name="naming">What to name.</param>
    /// <param name="look">How names look.</param>
    public void MakeIfOutdated(ProvinceShapes shapes, IRegionNaming naming, MapLook look)
    {
        object? values = naming.ValuesVersion;
        bool upToDate = ReferenceEquals(shapes, madeFromShapes) && shapes.Version == madeFromVersion
            && ReferenceEquals(naming, madeFromNaming) && ReferenceEquals(values, madeFromValues)
            && madeFromLook != null && SameLayout(look, madeFromLook);
        if (upToDate)
        {
            return;
        }

        if (letters == null || lettersLook == null || lettersLook.FontFamily != look.FontFamily
            || lettersLook.Bold != look.Bold || lettersLook.Italic != look.Italic)
        {
            letters = new LabelLetters(look);
            lettersLook = look;
        }

        names = Make(shapes, naming, look, letters);
        madeFromShapes = shapes;
        madeFromVersion = shapes.Version;
        madeFromNaming = naming;
        madeFromValues = values;
        madeFromLook = look;
    }

    /// <summary>
    /// The names of a map mode with their paths and their final font size
    /// (the look's size factor applied), without drawing anything: for the
    /// SVG export, which writes them as text along a path.
    /// </summary>
    /// <param name="shapes">The prepared provinces.</param>
    /// <param name="naming">The map mode.</param>
    /// <param name="look">How names look (font, capitals, shape, size).</param>
    /// <returns>The names, largest first; empty when the look hides names in this map mode.</returns>
    public static List<PlacedLabel> Place(ProvinceShapes shapes, IRegionNaming naming, MapLook look)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(naming);
        ArgumentNullException.ThrowIfNull(look);
        if (!look.ShowsNamesIn(naming.ModeKey))
        {
            return new List<PlacedLabel>();
        }

        return Placed(shapes, naming, look, new LabelLetters(look));
    }

    private static List<DrawnName> Make(ProvinceShapes shapes, IRegionNaming naming, MapLook look, LabelLetters letters)
    {
        List<DrawnName> made = new List<DrawnName>();
        foreach (PlacedLabel label in Placed(shapes, naming, look, letters))
        {
            made.Add(LabelPath.Lay(label, look.LetterSpacing, letters));
        }

        return made;
    }

    // The names as the model places them, at their final size.
    private static List<PlacedLabel> Placed(ProvinceShapes shapes, IRegionNaming naming, MapLook look, LabelLetters letters)
    {
        ProvinceMap map = shapes.Map;
        return MapLabeller.Label(
            map,
            naming.RegionKeyOf,
            key => TextOf(naming, key, map, look),
            shapes.FullBorderLine,
            line => letters.WidthPerSize(line, look.LetterSpacing),
            look.Shape,
            look.SizeFactor);
    }

    // The text to write for a region. Only the substates' names (0.50.0) have
    // several lines; a line break inside any other name is written as a space.
    private static string TextOf(IRegionNaming naming, string key, ProvinceMap map, MapLook look)
    {
        string text = naming.NameOfRegion(key, map);
        if (naming is not SubstateNaming)
        {
            text = text.Replace('\n', ' ');
        }

        return look.Capitals ? text.ToUpperInvariant() : text;
    }

    // True when two looks place names alike: colours, opacity, outline and
    // the smallest size shown are read at each drawing, so changing them
    // (for example dragging the Opacity slider) never places names again.
    private static bool SameLayout(MapLook a, MapLook b)
    {
        return a.FontFamily == b.FontFamily && a.Bold == b.Bold && a.Italic == b.Italic && a.Capitals == b.Capitals
            && a.LetterSpacing == b.LetterSpacing && a.Shape == b.Shape && a.SizeFactor == b.SizeFactor;
    }

    private static Color ToColour(MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }
}

/// <summary>One letter of a name, ready to draw: its shape (at size 100) and where it goes (scale, turn, move).</summary>
/// <param name="Shape">The letter's outline (LabelLetters).</param>
/// <param name="Where">From the letter's own units to map units.</param>
internal sealed record PlacedLetter(Geometry Shape, Matrix Where);

/// <summary>One name, ready to draw: its letters, its font size and its box, in map units.</summary>
/// <param name="Letters">The letters that have a shape (spaces are left out).</param>
/// <param name="Size">The font size in map units.</param>
/// <param name="Box">A box around the whole name, to skip names off screen.</param>
internal sealed record DrawnName(IReadOnlyList<PlacedLetter> Letters, double Size, BoundingBox Box)
{
    /// <summary>The region's key (IRegionNaming.RegionKeyOf), to find the state of a flag.</summary>
    public string Key { get; init; } = "";

    /// <summary>Where the name begins, on its path, in map units.</summary>
    public Position Start { get; init; }

    /// <summary>The name's direction where it begins (a unit vector; (1, 0) for a level name).</summary>
    public Position StartDirection { get; init; } = new Position(1, 0);
}
