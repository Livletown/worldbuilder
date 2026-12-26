// MapViewCartography.cs
//
// WHAT: the part of the map view that shows the Cartography layer: a sheet
// under the ordinary map (paper, sea, coasts) and one above it (symbols, names).
//
// SWITCHED OFF, IT COSTS NOTHING (the project owner's demand: it must not
// slow the rest down): both sheets draw nothing, and the coasts are searched
// only when a sheet is drawn.

using System;
using System.Collections.Generic;
using Avalonia;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The Cartography layer of the map view (see the file header).</summary>
public sealed partial class MapView
{
    private HashSet<string>? waterIds;
    private bool sheetOutdated = true;

    /// <summary>The Cartography layer shown.</summary>
    public CartographyBook Cartography { get; private set; } = CartographyBook.Empty;

    /// <summary>The painter of the Cartography layer (the tool also uses it for its marks).</summary>
    public CartographyPainter CartographyPainter { get; } = new CartographyPainter();

    /// <summary>True when the Cartography layer is drawn.</summary>
    public bool ShowsCartography
    {
        get { return Cartography.Look.Shown; }
    }

    /// <summary>True while the symbols already drawn follow a pan or a zoom (for tests).</summary>
    internal bool CartographyIsSliding
    {
        get { return overLayer.RenderTransform != null; }
    }

    /// <summary>How long the map must be still before many symbols are drawn again (tests make it longer).</summary>
    internal TimeSpan CartographyStillFor
    {
        get { return overLayer.StillFor; }
        set { overLayer.StillFor = value; }
    }

    /// <summary>Shows another state of the Cartography layer (after a change, an undo, a new map or another date).</summary>
    /// <param name="book">The layer.</param>
    /// <param name="water">The provinces that are water, or null for none.</param>
    public void ShowCartography(CartographyBook book, HashSet<string>? water)
    {
        ArgumentNullException.ThrowIfNull(book);
        bool wasShown = ShowsCartography;
        Cartography = book;
        waterIds = water;
        sheetOutdated = true;
        if (!wasShown && !ShowsCartography)
        {
            return;
        }

        underLayer.IsVisible = ShowsCartography;
        overLayer.IsVisible = ShowsCartography;
        double strength = ShowsCartography ? book.Look.MapStrength / 100 : 1;
        painter.OnPaper = ShowsCartography;
        mapLayer.IsVisible = strength > 0;
        mapLayer.Opacity = strength;
        RedrawMap();
    }

    /// <summary>The layer worked out and up to date. Does nothing when nothing changed.</summary>
    /// <returns>What the layer shows.</returns>
    public CartographySheet CartographySheet()
    {
        if (sheetOutdated && Map != null)
        {
            sheetOutdated = false;
            CartographyPainter.Sheet.Update(Map, Cartography, Features, waterIds);
        }

        return CartographyPainter.Sheet;
    }

    /// <summary>The province at a place of the map.</summary>
    /// <param name="place">The place, in map units.</param>
    /// <returns>Its ID, or null.</returns>
    public string? ProvinceAt(Position place)
    {
        return picker?.FindAt(place);
    }

    /// <summary>True when a province is shown as water by the Cartography layer.</summary>
    /// <param name="provinceId">Its ID.</param>
    /// <returns>True for water.</returns>
    public bool IsWater(string provinceId)
    {
        return waterIds != null && waterIds.Contains(provinceId);
    }

    // Provinces or features changed: the layer must be worked out again.
    private void CartographyOutdated(bool provincesChanged)
    {
        sheetOutdated = true;
        if (provincesChanged)
        {
            CartographyPainter.Sheet.ForgetCoasts();
        }
    }

    // The whole map, with the frame and the drawings round it when they are shown.
    private BoundingBox? WholeBox()
    {
        BoundingBox? box = shapes?.MapBox();
        if (ShowsCartography && Map != null && CartographySheet().Inner is BoundingBox inner)
        {
            return inner.Grow(FrameDrawings.RoomOf(Cartography.Look.Frame) * CartographySheet().Unit);
        }

        return box;
    }
}
