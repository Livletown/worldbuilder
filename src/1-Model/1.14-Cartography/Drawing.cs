// Drawing.cs
//
// WHAT: one thing drawn on the Cartography layer: a symbol (a mountain, a
// ship...), a line (a road, a wall...) or a text.
//
// WHY APART FROM THE MAP: the layer is a picture laid over the map. A drawn
// town is not a city of the map: it has no values, belongs to no province,
// and changes no count. Provinces can be redrawn without touching the
// drawings, and the layer can be hidden without losing anything.
//
// NEVER CHANGED IN PLACE: moving a symbol makes a new one with the same ID,
// so undo simply keeps the old one.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Cartography;

/// <summary>One thing drawn on the Cartography layer (see the file header).</summary>
/// <param name="Id">Its ID, never used twice on a map (StableIds.NewDrawingId).</param>
/// <param name="Extras">Fields written by a newer app, kept unchanged.</param>
public abstract record Drawing(string Id, ExtraFields Extras)
{
    /// <summary>The box round it, in map units (roughly, for texts).</summary>
    public abstract BoundingBox Box { get; }

    /// <summary>The same drawing somewhere else.</summary>
    /// <param name="dx">How far to the right, in map units.</param>
    /// <param name="dy">How far down.</param>
    /// <returns>The moved drawing, with the same ID.</returns>
    public abstract Drawing MovedBy(double dx, double dy);
}

/// <summary>A symbol. It always stands upright, towards the north of the map.</summary>
/// <param name="Id">Its ID.</param>
/// <param name="Kind">Its kind's ID (SymbolKind), for example "mountain"; may be unknown to this app.</param>
/// <param name="Place">Where it stands: the middle of its foot; an ornament's centre.</param>
/// <param name="Size">Its width in map units, greater than 0.</param>
/// <param name="Variant">Which of its kind's drawings it is.</param>
/// <param name="Mirrored">True when flipped left to right.</param>
/// <param name="Extras">Fields written by a newer app.</param>
public sealed record DrawnSymbol(string Id, string Kind, Position Place, double Size, int Variant, bool Mirrored, ExtraFields Extras)
    : Drawing(Id, Extras)
{
    /// <summary>The file name of the user's own picture (OwnPicture.cs), or null for a drawing of the app.</summary>
    public string? PictureFile { get; init; }

    /// <summary>The height of the user's own picture, compared with its width.</summary>
    public double PictureHeight { get; init; } = 1;

    /// <summary>True for an ornament, which is centred on its place instead of standing on it.</summary>
    public bool IsCentred
    {
        get { return SymbolKind.Find(Kind)?.Group == SymbolGroup.Ornaments; }
    }

    /// <inheritdoc/>
    public override BoundingBox Box
    {
        get
        {
            double height = Size * (PictureFile != null ? PictureHeight : SymbolKind.Find(Kind)?.Height ?? 1);
            double half = Size / 2;
            return IsCentred
                ? new BoundingBox(Place.X - half, Place.Y - half, Place.X + half, Place.Y + half)
                : new BoundingBox(Place.X - half, Place.Y - height, Place.X + half, Place.Y + (Size * 0.1));
        }
    }

    /// <inheritdoc/>
    public override Drawing MovedBy(double dx, double dy)
    {
        return this with { Place = new Position(Place.X + dx, Place.Y + dy) };
    }
}

/// <summary>A line.</summary>
/// <param name="Id">Its ID.</param>
/// <param name="Kind">Its kind's ID (LineKind), for example "road"; may be unknown to this app.</param>
/// <param name="Points">Its points, at least two.</param>
/// <param name="Size">Its strength: the width of a mountain when it was drawn; the line's thickness follows it.</param>
/// <param name="Extras">Fields written by a newer app.</param>
public sealed record DrawnLine(string Id, string Kind, IReadOnlyList<Position> Points, double Size, ExtraFields Extras)
    : Drawing(Id, Extras)
{
    /// <summary>The colour of a pen line (PenColour.cs), or null for ink.</summary>
    public string? Colour { get; init; }

    /// <summary>True for a pen line that is a closed, coloured shape.</summary>
    public bool Filled { get; init; }

    /// <inheritdoc/>
    public override BoundingBox Box
    {
        get { return BoundingBox.Around(Points); }
    }

    /// <inheritdoc/>
    public override Drawing MovedBy(double dx, double dy)
    {
        List<Position> moved = new List<Position>(Points.Count);
        foreach (Position point in Points)
        {
            moved.Add(new Position(point.X + dx, point.Y + dy));
        }

        return this with { Points = moved };
    }
}

/// <summary>The lettering of a text.</summary>
public enum LetterStyle
{
    /// <summary>Upright letters, for lands.</summary>
    Roman,

    /// <summary>Slanted letters, for places and waters.</summary>
    Italic,

    /// <summary>Gothic letters, for titles.</summary>
    Gothic,
}

/// <summary>A text.</summary>
/// <param name="Id">Its ID.</param>
/// <param name="Text">The words, on one line.</param>
/// <param name="Style">The lettering.</param>
/// <param name="Place">Its middle.</param>
/// <param name="Size">The height of its letters, in map units, greater than 0.</param>
/// <param name="Angle">How much it is turned, in degrees, clockwise.</param>
/// <param name="Bend">How much it is bent: 0 straight, 1 a half circle upwards, -1 a half circle downwards.</param>
/// <param name="Spacing">Extra space between letters, compared with their height (0 = none).</param>
/// <param name="Extras">Fields written by a newer app.</param>
public sealed record DrawnText(string Id, string Text, LetterStyle Style, Position Place, double Size, double Angle, double Bend,
    double Spacing, ExtraFields Extras) : Drawing(Id, Extras)
{
    /// <inheritdoc/>
    public override BoundingBox Box
    {
        get
        {
            // About half a letter's height per letter, whatever the angle.
            double half = (Text.Length * Size * (0.5 + Spacing) / 2) + (Size / 2);
            double tall = Angle == 0 && Bend == 0 ? Size : half;
            return new BoundingBox(Place.X - half, Place.Y - tall, Place.X + half, Place.Y + tall);
        }
    }

    /// <inheritdoc/>
    public override Drawing MovedBy(double dx, double dy)
    {
        return this with { Place = new Position(Place.X + dx, Place.Y + dy) };
    }
}
