// ExportSettings.cs (subset 3.4 Export)
//
// WHAT: how one exported picture should look: SVG or PNG, how wide, which
// part of the map, and which extras (legend, rivers, cities, city names)
// are drawn on it. Two settings are for SVG only (the project owner's
// wish, 5 December 2026): every history date as its own layer, and the
// attribute values of each province and city stored in the file.
//
// WHY A SEPARATE RECORD: the same settings serve every picture of a batch
// (for example "every date"), and the SVG writer and the PNG painter both
// read them, so the two formats can never disagree about what is shown.
// Lone lines (unfinished lines in orange) and the background image to trace
// over are never exported: they are working aids, not part of the map.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Export;

/// <summary>The two picture formats.</summary>
public enum ExportFormat
{
    /// <summary>SVG: a vector picture (lines and shapes), sharp at any size, editable in Inkscape.</summary>
    Svg,

    /// <summary>PNG: a picture made of pixels, readable everywhere.</summary>
    Png,
}

/// <summary>
/// How one exported picture should look (see the file header).
/// Example: <c>new ExportSettings(ExportFormat.Png, 4000, null, true, true, true, true, true, true)</c>
/// is a PNG 4,000 pixels wide of the whole map with every extra.
/// </summary>
/// <param name="Format">SVG or PNG.</param>
/// <param name="Width">The picture's width in pixels (SVG: its usual display width), between <see cref="SmallestWidth"/> and <see cref="LargestWidth"/>.</param>
/// <param name="Area">The part of the map to show, in map units, or null for the whole map.</param>
/// <param name="ShowLegend">True to draw the legend in the lower-left corner.</param>
/// <param name="ShowRivers">True to draw the rivers.</param>
/// <param name="ShowCities">True to draw the cities' squares.</param>
/// <param name="ShowCityNames">True to write the cities' names (only when cities are drawn).</param>
/// <param name="AllDates">SVG only: true for one layer per history date, false for the shown date alone.</param>
/// <param name="StoreValues">SVG only: true to store each province's and city's attribute values in the file.</param>
public sealed record ExportSettings(
    ExportFormat Format,
    int Width,
    BoundingBox? Area,
    bool ShowLegend,
    bool ShowRivers,
    bool ShowCities,
    bool ShowCityNames,
    bool AllDates,
    bool StoreValues)
{
    /// <summary>True for a picture on parchment, drawn as by an old cartographer (CartographerPicture.cs); false for the map as on screen.</summary>
    public bool CartographerStyle { get; init; }

    /// <summary>Cartographer style only: the title written in an ornate frame, or "" for none.</summary>
    public string Title { get; init; } = "";

    /// <summary>Cartographer style only: true for a compass rose, ships and monsters in the open sea.</summary>
    public bool SeaDecorations { get; init; } = true;

    /// <summary>The narrowest picture allowed, in pixels.</summary>
    public const int SmallestWidth = 200;

    /// <summary>
    /// The widest picture allowed, in pixels. A PNG keeps 4 bytes per pixel
    /// in memory while it is drawn: 10,000 by 10,000 pixels is 400 MB, about
    /// what an ordinary computer can spare [inferred].
    /// </summary>
    public const int LargestWidth = 10000;

    /// <summary>The usual settings: a PNG 4,000 pixels wide of the whole map, with every extra (and, for SVG, every date and the values).</summary>
    public static readonly ExportSettings Default = new ExportSettings(ExportFormat.Png, 4000, null, true, true, true, true, true, true);
}
