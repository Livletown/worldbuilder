// CartographyLook.cs
//
// WHAT: how the whole Cartography layer looks: paper, ink, coasts, sea,
// frame, and how strongly the map mode's colours show through.
//
// WHY IT IS SAVED WITH THE MAP: a friend who opens the file must see the
// same picture. "Shown" is saved too: a layer switched off stays off.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Cartography;

/// <summary>The paper under the map.</summary>
public enum PaperChoice
{
    /// <summary>Yellowed paper with faint stains.</summary>
    Parchment,

    /// <summary>Clean, nearly white paper.</summary>
    White,
}

/// <summary>The colour of lines and letters.</summary>
public enum InkChoice
{
    /// <summary>Brown, as old iron ink becomes.</summary>
    Brown,

    /// <summary>Black printing ink.</summary>
    Black,
}

/// <summary>How the sea is drawn along the coasts.</summary>
public enum CoastChoice
{
    /// <summary>Only the coastline.</summary>
    Plain,

    /// <summary>Level lines (usual on printed maps of the 1600s).</summary>
    LevelLines,

    /// <summary>Short strokes pointing out to sea (usual after about 1570).</summary>
    Strokes,

    /// <summary>Lines that follow the coast, further and further apart (1700s and later).</summary>
    Ripples,
}

/// <summary>How the open sea is filled.</summary>
public enum SeaChoice
{
    /// <summary>Plain paper.</summary>
    Plain,

    /// <summary>Small waves.</summary>
    Waves,

    /// <summary>Fine dots.</summary>
    Dots,
}

/// <summary>The frame round the map.</summary>
public enum FrameChoice
{
    /// <summary>No frame: the sea fades out.</summary>
    None,

    /// <summary>Three lines.</summary>
    Plain,

    /// <summary>A band of dark and light parts, as for degrees of longitude and latitude.</summary>
    Degrees,

    /// <summary>The same band, with a wider one of leaves and flowers round it.</summary>
    Ornate,
}

/// <summary>How the Cartography layer looks (see the file header).</summary>
public sealed record CartographyLook
{
    /// <summary>The look of a new layer. It is not shown: a map without drawings looks as it always did.</summary>
    public static readonly CartographyLook Default = new CartographyLook();

    /// <summary>True when the layer is drawn. When false nothing of it is computed.</summary>
    public bool Shown { get; init; }

    /// <summary>The paper.</summary>
    public PaperChoice Paper { get; init; } = PaperChoice.Parchment;

    /// <summary>The ink.</summary>
    public InkChoice Ink { get; init; } = InkChoice.Brown;

    /// <summary>True for symbols coloured by hand, false for ink only.</summary>
    public bool Coloured { get; init; } = true;

    /// <summary>The coasts.</summary>
    public CoastChoice Coast { get; init; } = CoastChoice.LevelLines;

    /// <summary>The open sea.</summary>
    public SeaChoice Sea { get; init; } = SeaChoice.Plain;

    /// <summary>How strongly the map mode's colours show, from 0 (not drawn at all) to 100 (as usual).</summary>
    public double MapStrength { get; init; } = 40;

    /// <summary>The frame round the map.</summary>
    public FrameChoice Frame { get; init; } = FrameChoice.Degrees;

    /// <summary>True for wind lines that leave each compass rose across the sea.</summary>
    public bool WindLines { get; init; }

    /// <summary>True to draw the map's own cities and rivers in ink instead of squares and blue lines.</summary>
    public bool InkFeatures { get; init; } = true;

    /// <summary>
    /// The usual width of a mountain, in map units; 0 until the first drawing.
    /// Every new symbol is sized from it, so symbols match whatever the zoom.
    /// </summary>
    public double UnitSize { get; init; }

    /// <summary>The attribute that says which provinces are water, or null when none is (every province is land).</summary>
    public string? WaterAttributeId { get; init; }

    /// <summary>The value of that attribute that means water, or null.</summary>
    public string? WaterValueId { get; init; }

    /// <summary>Fields written by a newer app, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>This look with every number brought within its range.</summary>
    /// <returns>A look that is safe to use.</returns>
    public CartographyLook Checked()
    {
        double strength = double.IsFinite(MapStrength) ? Math.Clamp(MapStrength, 0, 100) : Default.MapStrength;
        double unit = double.IsFinite(UnitSize) ? Math.Max(0, UnitSize) : 0;
        return this with { MapStrength = strength, UnitSize = unit };
    }

    /// <summary>The usual width of a mountain for a map that has none yet.</summary>
    /// <param name="mapBox">The box round the map.</param>
    /// <returns>A fortieth of the map's longer side: about 40 mountains side by side.</returns>
    public static double UnitSizeFor(BoundingBox mapBox)
    {
        double longer = Math.Max(mapBox.MaxX - mapBox.MinX, mapBox.MaxY - mapBox.MinY);
        return longer > 0 ? longer / 40 : 25;
    }
}
