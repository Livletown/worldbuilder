// IMapExport.cs (subset 3.3 Interface)
//
// WHAT: what the window needs to export the map as a picture: one method
// that makes an SVG or PNG file from the map, the shown map mode and date,
// and the choices made in the Export window. Only the description (an
// "interface" in C#); the pictures are made by subset 3.4 Export, and the
// app host (4.1, MapExportConnector) connects the two and writes the file.
//
// WHY AN INTERFACE: in the architecture tree a subset only uses subsets
// with a lower number, so the interface (3.3) may not use export (3.4).
// The same trick as IMapFiles connects them: the window asks, the app
// host answers. It also lets the window's tests use a pretend exporter.

using System.Threading.Tasks;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// The choices of the Export window (step 11). Plain yes/no and numbers, so
/// the window does not need to know the export subset's own types.
/// </summary>
/// <param name="Svg">True for SVG, false for PNG.</param>
/// <param name="Width">The picture's width in pixels.</param>
/// <param name="ShownAreaOnly">True for the part of the map on screen, false for the whole map.</param>
/// <param name="Legend">True to draw the legend.</param>
/// <param name="Rivers">True to draw rivers.</param>
/// <param name="Cities">True to draw cities.</param>
/// <param name="CityNames">True to write cities' names.</param>
/// <param name="AllDates">SVG only: true for one layer per date, false for the shown date alone.</param>
/// <param name="StoreValues">SVG only: true to store each province's and city's attribute values in the file.</param>
public sealed record ExportChoices(
    bool Svg,
    int Width,
    bool ShownAreaOnly,
    bool Legend,
    bool Rivers,
    bool Cities,
    bool CityNames,
    bool AllDates,
    bool StoreValues)
{
    /// <summary>True for a picture on parchment, as drawn by an old cartographer; false for the map as on screen.</summary>
    public bool CartographerStyle { get; init; }

    /// <summary>Cartographer style only: the title of the picture, or "" for none.</summary>
    public string Title { get; init; } = "";

    /// <summary>Cartographer style only: true for a compass rose, ships and monsters in the open sea.</summary>
    public bool SeaDecorations { get; init; } = true;

    /// <summary>The longest title offered: a longer one would be too small to read in its frame.</summary>
    public const int LongestTitle = 60;

    /// <summary>
    /// The narrowest picture offered, in pixels. Must equal ExportSettings.SmallestWidth
    /// of subset 3.4, which this subset may not use (a test checks they agree).
    /// </summary>
    public const int SmallestWidth = 200;

    /// <summary>The widest picture offered, in pixels. Must equal ExportSettings.LargestWidth (a test checks it).</summary>
    public const int LargestWidth = 10000;

    /// <summary>The choices offered the first time: PNG, 4,000 pixels, whole map, everything on.</summary>
    public static readonly ExportChoices Default = new ExportChoices(false, 4000, false, true, true, true, true, true, true);
}

/// <summary>Everything one export needs (read on the window's thread; nothing is changed).</summary>
/// <param name="Map">The provinces.</param>
/// <param name="Features">The rivers and cities.</param>
/// <param name="Timed">The attribute values and their dates.</param>
/// <param name="AttributeId">The shown map mode's attribute, or null for plain provinces.</param>
/// <param name="LevelId">For a group family: the shown level; otherwise null.</param>
/// <param name="DateId">The shown date, or null for the starting values.</param>
/// <param name="ShownArea">The part of the map on screen, in map units.</param>
/// <param name="Choices">The Export window's choices.</param>
public sealed record MapExportRequest(
    ProvinceMap Map,
    MapFeatures Features,
    TimedAttributes Timed,
    string? AttributeId,
    string? LevelId,
    string? DateId,
    BoundingBox ShownArea,
    ExportChoices Choices)
{
    /// <summary>How names and borders look (0.19.0): the open map's look, so the picture matches the screen.</summary>
    public MapLook Look { get; init; } = MapLook.Default;

    /// <summary>The characters and the functions they hold (format 1.15), for the "Rulers" and "holders" map modes.</summary>
    public CharacterBook Characters { get; init; } = CharacterBook.Empty;

    /// <summary>The Cartography layer as shown on screen (format 1.31); drawn only when its look says "shown".</summary>
    public CartographyBook Cartography { get; init; } = CartographyBook.Empty;

    /// <summary>The Conquests view, when it is what the window shows instead of a map mode; otherwise null (0.107.0).</summary>
    public ConquestView? Conquests { get; init; }

    /// <summary>The user's own pictures the layer's symbols may show, or null for none.</summary>
    public PortraitPictures? OwnPictures { get; init; }
}

/// <summary>Exports the map as an SVG or PNG file (see the file header).</summary>
public interface IMapExport
{
    /// <summary>Makes the picture and writes it to a file (replacing any file of that name).</summary>
    /// <param name="request">What to export, and how.</param>
    /// <param name="path">The file to write.</param>
    /// <returns>A task that ends when the file is written.</returns>
    /// <exception cref="System.Exception">The picture could not be made or written; the message says why.</exception>
    Task ExportAsync(MapExportRequest request, string path);
}
