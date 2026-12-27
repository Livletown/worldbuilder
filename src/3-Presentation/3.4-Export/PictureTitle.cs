// PictureTitle.cs (subset 3.4 Export)
//
// WHAT: the title of a picture in the cartographer style: an ornate frame and
// the words inside it, with their places on the map.
//
// WHY APART FROM THE OTHER DRAWINGS: symbols, towns and names lie on top of
// the ornaments of the Cartography layer. When only a part of the map is
// exported, they would cover the title; so it is drawn last, over everything.

using System;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>The title of a picture (see the file header).</summary>
/// <param name="Frame">The ornate frame.</param>
/// <param name="Words">The words.</param>
public sealed record PictureTitle(DrawnSymbol Frame, DrawnText Words)
{
    // Compared with an "ornament", a fortieth of the picture's longer side.
    private const double UsualSize = 10;
    private const double WidestSize = 13;
    private const double Gap = 0.4;

    // The frame's drawing, compared with its size (OrnamentDrawings.TitleFrame).
    private const double DrawnTop = 0.38;
    private const double DrawnBottom = 0.31;
    private const double PanelWidth = 0.66;
    private const double LetterHeight = 0.17;

    /// <summary>The highest place the title and the empty space over it need, in map units.</summary>
    /// <param name="ornament">The size of an ornament.</param>
    /// <returns>The top.</returns>
    public double TopWithGap(double ornament)
    {
        return Frame.Place.Y - (Frame.Size * DrawnTop) - (Gap * ornament);
    }

    /// <summary>A title standing just above the map.</summary>
    /// <param name="words">The words, not empty.</param>
    /// <param name="map">The box round the map and its drawings.</param>
    /// <param name="sheet">The box inside the picture's frame.</param>
    /// <param name="ornament">The size of an ornament.</param>
    /// <returns>The title; it may reach above the sheet, which then has to grow.</returns>
    public static PictureTitle Above(string words, BoundingBox map, BoundingBox sheet, double ornament)
    {
        double size = Math.Min(WishedSize(words, ornament), (sheet.MaxX - sheet.MinX) * 0.6);
        return At(words, size, (sheet.MinX + sheet.MaxX) / 2, map.MinY - (Gap * ornament) - (size * DrawnBottom));
    }

    /// <summary>A title at the top of one part of the map, over it.</summary>
    /// <param name="words">The words, not empty.</param>
    /// <param name="part">The part of the map.</param>
    /// <param name="ornament">The size of an ornament.</param>
    /// <returns>The title, at most about a quarter of the part's height.</returns>
    public static PictureTitle Inside(string words, BoundingBox part, double ornament)
    {
        double size = Math.Min(WishedSize(words, ornament), Math.Min((part.MaxX - part.MinX) * 0.6, (part.MaxY - part.MinY) * 0.36));
        return At(words, size, (part.MinX + part.MaxX) / 2, part.MinY + (Gap * ornament) + (size * DrawnTop));
    }

    // A long title gets a wider frame, up to a limit; then its letters get smaller (At).
    private static double WishedSize(string words, double ornament)
    {
        return Math.Clamp(LengthOf(words) * ornament * 1.1 / PanelWidth, UsualSize * ornament, WidestSize * ornament);
    }

    private static PictureTitle At(string words, double size, double x, double y)
    {
        double letters = Math.Min(size * LetterHeight, size * PanelWidth / LengthOf(words));

        // The panel's middle is a little above the drawing's.
        return new PictureTitle(
            new DrawnSymbol("", "title", new Position(x, y), size, 0, false, ExtraFields.None),
            new DrawnText("", words, LetterStyle.Gothic, new Position(x, y - (size * 0.015)), letters, 0, 0, 0, ExtraFields.None));
    }

    // The words' length, for letters of size 1.
    private static double LengthOf(string words)
    {
        return Math.Max(new CartographyLetters().Lay(words, LetterStyle.Gothic, 0, 0).Length, 0.1);
    }
}
