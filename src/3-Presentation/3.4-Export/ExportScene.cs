// ExportScene.cs (subset 3.4 Export)
//
// WHAT: everything an exported picture is made from: the provinces (and
// their prepared shapes), the rivers and cities, the attribute values with
// their history dates, and the map mode to colour by. For a given date it
// answers "which colours?" (ColouringAt), "which legend?" (LegendAt) and
// "what is this date called?" (DateLabel).
//
// WHY: the window on screen and the export must show the same thing, so
// this reuses the screen's own pieces: the colourings of subset 3.1
// (DistinctColouring, AttributeColouring), the legend of the model
// (MapLegend), and the values at a date from the time model
// (TimedAttributes.StateAt). Nothing here is drawn; SvgMapWriter and
// PngMapPainter do the drawing.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Export;

/// <summary>
/// What an exported picture is made from (see the file header).
/// Example: <c>new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, cultureId, null)</c>.
/// </summary>
public sealed class ExportScene
{
    /// <summary>The label used for the values before the first date.</summary>
    public const string StartingValuesLabel = "Start";

    // The values at each date already asked for (key "" = starting values):
    // working them out takes a moment on a big map, and a picture asks
    // several times (colours, legend, stored values).
    private readonly Dictionary<string, AttributeBook> books = new Dictionary<string, AttributeBook>(StringComparer.Ordinal);

    /// <summary>Gathers what the pictures are made from.</summary>
    /// <param name="map">The provinces. Only read.</param>
    /// <param name="shapes">The map's prepared shapes (subset 3.1).</param>
    /// <param name="features">The rivers and cities.</param>
    /// <param name="timed">The attribute values and their history dates.</param>
    /// <param name="attributeId">The attribute whose map mode colours the pictures, or null for plain provinces.</param>
    /// <param name="levelId">For a group family: the level shown; otherwise null.</param>
    public ExportScene(ProvinceMap map, ProvinceShapes shapes, MapFeatures features, TimedAttributes timed, string? attributeId, string? levelId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(timed);
        Map = map;
        Shapes = shapes;
        Features = features;
        Timed = timed;
        AttributeId = attributeId;
        LevelId = levelId;
    }

    /// <summary>The provinces.</summary>
    public ProvinceMap Map { get; }

    /// <summary>How names and borders look (0.19.0): pictures show the same names and borders as the screen.</summary>
    public MapLook Look { get; init; } = MapLook.Default;

    /// <summary>The characters and the functions they hold (format 1.15), for the "Rulers" and "holders" map modes.</summary>
    public CharacterBook Characters { get; init; } = CharacterBook.Empty;

    /// <summary>The Conquests view, when it is what the window shows: it takes the place of the map mode (0.107.0).</summary>
    public ConquestView? Conquests { get; init; }

    /// <summary>The Cartography layer (format 1.31): pictures show it when its look says "shown".</summary>
    public CartographyBook Cartography { get; init; } = CartographyBook.Empty;

    /// <summary>The user's own pictures used as symbols (format 1.32), or null for none.</summary>
    public PortraitPictures? OwnPictures { get; init; }

    /// <summary>The sheet of a picture in the cartographer style, or null for a picture as on screen (CartographerPicture.cs).</summary>
    public SheetPlan? Plan { get; init; }

    /// <summary>The title drawn over everything (cartographer style), or null for none.</summary>
    public PictureTitle? Title { get; init; }

    /// <summary>The colour of provinces without a value.</summary>
    public Color NoValueColour { get; init; } = AttributeColouring.NoValueColour;

    /// <summary>The provinces' prepared shapes.</summary>
    public ProvinceShapes Shapes { get; }

    /// <summary>The rivers and cities.</summary>
    public MapFeatures Features { get; }

    /// <summary>The attribute values and their history dates.</summary>
    public TimedAttributes Timed { get; }

    /// <summary>The attribute of the map mode, or null for plain provinces.</summary>
    public string? AttributeId { get; }

    /// <summary>For a group family: the level shown; otherwise null.</summary>
    public string? LevelId { get; }

    /// <summary>The attribute values at a date (null: the starting values).</summary>
    /// <param name="dateId">A date's ID, or null.</param>
    /// <returns>The values, as an ordinary attribute book.</returns>
    public AttributeBook BookAt(string? dateId)
    {
        string key = dateId ?? "";
        if (!books.TryGetValue(key, out AttributeBook? book))
        {
            book = Timed.StateAt(dateId);
            books.Add(key, book);
        }

        return book;
    }

    /// <summary>The Cartography layer worked out for a picture.</summary>
    /// <param name="settings">Which rivers and cities are drawn.</param>
    /// <param name="dateId">The date (provinces may be water at one date and land at another), or null.</param>
    /// <returns>What it shows, or null when it is switched off: nothing is computed then.</returns>
    public CartographySheet? CartographyAt(ExportSettings settings, string? dateId)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!Cartography.Look.Shown)
        {
            return null;
        }

        CartographySheet sheet = new CartographySheet { Plan = Plan };
        sheet.Update(Map, Cartography, PngMapPainter.ShownFeatures(Features, settings), CartographyWater.Of(BookAt(dateId), Cartography.Look, Map));
        return sheet;
    }

    /// <summary>The colours of the map mode at a date.</summary>
    /// <param name="dateId">A date's ID, or null for the starting values.</param>
    /// <returns>The colouring (it also colours cities when it is an attribute's map mode).</returns>
    public IProvinceColouring ColouringAt(string? dateId)
    {
        if (Conquests != null)
        {
            return new ConquestColouring(Conquests);
        }

        if (AttributeId == null)
        {
            return new DistinctColouring();
        }

        AttributeBook book = BookAt(dateId);
        if (FunctionMapModes.IsFunctionMode(LevelId))
        {
            // Rulers and holders of functions (format 1.15): the same colours as on screen.
            CharacterBook people = Characters;
            double? number = NumberOf(dateId);
            return new FunctionColouring(() => book, () => people, () => number, AttributeId, LevelId!);
        }

        return new AttributeColouring(() => book, AttributeId, LevelId);
    }

    /// <summary>The names of substates at a date, as on screen (0.50.0).</summary>
    /// <param name="dateId">A date's ID, or null for the starting values.</param>
    /// <returns>What to name, or null when the look writes none or this map mode has none.</returns>
    public IRegionNaming? SubstatesAt(string? dateId)
    {
        AttributeBook book = BookAt(dateId);
        if (Conquests != null || !Look.Substates.Shown || AttributeId == null || LevelId == null || book.Find(AttributeId)?.Kind != AttributeKind.States)
        {
            return null;
        }

        CharacterBook people = Characters;
        double? number = NumberOf(dateId);
        return new SubstateNaming(() => book, () => people, () => number, AttributeId, LevelId, Look.Substates);
    }

    /// <summary>The legend of the map mode at a date, counting provinces and cities like the window does.</summary>
    /// <param name="dateId">A date's ID, or null for the starting values.</param>
    /// <returns>The legend.</returns>
    public MapLegend LegendAt(string? dateId)
    {
        if (Conquests != null)
        {
            return ConquestPalette.LegendOf(Conquests);
        }

        if (AttributeId == null)
        {
            return MapLegend.ForPlainProvinces(Map.ProvinceCount);
        }

        List<string> ids = new List<string>(Map.ProvinceCount + Features.Cities.Count);
        foreach (Province province in Map.Provinces)
        {
            ids.Add(province.Id);
        }

        foreach (City city in Features.Cities)
        {
            ids.Add(city.Id);
        }

        if (FunctionMapModes.IsFunctionMode(LevelId))
        {
            double at = FunctionMapModes.NumberLookedAt(NumberOf(dateId));
            return FunctionMapModes.LegendOf(BookAt(dateId), AttributeId, Characters, LevelId!, at, ids);
        }

        return MapLegend.For(BookAt(dateId), AttributeId, LevelId, ids);
    }

    /// <summary>The legend of a picture, laid out.</summary>
    /// <param name="layout">The picture's layout.</param>
    /// <param name="paperLook">The look of the Cartography layer in the picture, or null when it is off.</param>
    /// <param name="inner">The box inside that layer's frame, or null.</param>
    /// <param name="dateId">A date's ID, or null for the starting values.</param>
    /// <returns>Where each piece of the legend goes.</returns>
    internal LegendLayout LegendIn(ExportLayout layout, CartographyLook? paperLook, BoundingBox? inner, string? dateId)
    {
        LegendStyle style = LegendStyle.For(paperLook) with { NoValue = NoValueColour };
        BoundingBox? frame = paperLook == null || paperLook.Frame == FrameChoice.None ? null : inner;
        return LegendLayout.For(LegendAt(dateId), DateLabel(dateId), LegendStyle.RoomIn(layout, frame), style);
    }

    // The order number of a date (null for the starting values or an unknown date).
    private double? NumberOf(string? dateId)
    {
        return Timed.Timeline.Find(dateId)?.Order;
    }

    /// <summary>The name of a date as the date list shows it.</summary>
    /// <param name="dateId">A date's ID, or null for the starting values.</param>
    /// <returns>The date's label (for example "Year 1066"); <see cref="StartingValuesLabel"/> for null;
    /// "" when the map has no dates at all (a date line would mean nothing).</returns>
    public string DateLabel(string? dateId)
    {
        if (Timed.Timeline.Dates.Count == 0)
        {
            return "";
        }

        HistoryDate? date = Timed.Timeline.Find(dateId);
        return date == null ? StartingValuesLabel : date.Label;
    }

    /// <summary>The dates a picture set covers: the starting values (null), then every date in order.</summary>
    /// <returns>The date IDs; a map without dates gives only null. The Conquests view compares two dates:
    /// it gives the second one alone.</returns>
    public IReadOnlyList<string?> AllDateIds()
    {
        if (Conquests != null)
        {
            return new[] { Conquests.ToDateId };
        }

        List<string?> ids = new List<string?> { null };
        foreach (HistoryDate date in Timed.Timeline.Dates)
        {
            ids.Add(date.Id);
        }

        return ids;
    }
}
