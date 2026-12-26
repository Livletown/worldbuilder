// InkPalette.cs
//
// WHAT: the colours of the Cartography layer: paper, ink, and the washes of
// colour a painter once added by hand to a printed map.
//
// WHERE THE COLOURS COME FROM: measured by eye on Speed's hand-coloured
// "Kingdome of China" (1626, Smithsonian Open Access): dull green hills,
// brick red roofs, blue-green water, warm yellowed paper. They are kept
// pale, so that ink and names stay readable on top.

using Avalonia.Media;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.InkDrawings;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The colours of the Cartography layer (see the file header).</summary>
public sealed class InkPalette
{
    private readonly bool coloured;

    /// <summary>Chooses the colours for a look.</summary>
    /// <param name="look">The layer's look.</param>
    public InkPalette(CartographyLook look)
    {
        System.ArgumentNullException.ThrowIfNull(look);
        coloured = look.Coloured;
        Ink = look.Ink == InkChoice.Black ? Color.FromRgb(0x22, 0x1E, 0x1C) : Color.FromRgb(0x4A, 0x30, 0x1C);
        Paper = look.Paper == PaperChoice.Parchment ? Color.FromRgb(0xEE, 0xDD, 0xB6) : Color.FromRgb(0xFB, 0xF8, 0xF0);
    }

    /// <summary>The colour of lines and letters.</summary>
    public Color Ink { get; }

    /// <summary>The colour of the paper.</summary>
    public Color Paper { get; }

    /// <summary>The colour of a line: ink, or a coloured ink, darker than the wash of the same name so that a thin line can be seen.</summary>
    /// <param name="tone">The line's tone.</param>
    /// <returns>The colour; ordinary ink when the look asks for ink only.</returns>
    public Color LineColourOf(InkTone tone)
    {
        if (!coloured)
        {
            return Ink;
        }

        return tone switch
        {
            InkTone.Roof => Color.FromRgb(0xA3, 0x3A, 0x26),
            InkTone.Foliage => Color.FromRgb(0x5E, 0x7A, 0x3C),
            InkTone.Water => Color.FromRgb(0x3E, 0x78, 0x86),
            InkTone.Gold => Color.FromRgb(0xB5, 0x86, 0x28),
            InkTone.Stone => Color.FromRgb(0x9A, 0x74, 0x46),
            _ => Ink,
        };
    }

    /// <summary>The colour of a filled shape.</summary>
    /// <param name="tone">What it is filled with (never None).</param>
    /// <returns>The colour; plain paper for every wash when the look asks for ink only.</returns>
    public Color ColourOf(InkTone tone)
    {
        if (tone == InkTone.Ink)
        {
            return Ink;
        }

        if (!coloured)
        {
            return Paper;
        }

        return tone switch
        {
            InkTone.Relief => Color.FromRgb(0xD0, 0xC8, 0x98),
            InkTone.Foliage => Color.FromRgb(0xA9, 0xB6, 0x7E),
            InkTone.Roof => Color.FromRgb(0xBF, 0x56, 0x3C),
            InkTone.Stone => Color.FromRgb(0xDC, 0xC3, 0x96),
            InkTone.Water => Color.FromRgb(0x92, 0xB4, 0xAE),
            InkTone.Gold => Color.FromRgb(0xDD, 0xB4, 0x5E),
            _ => Paper,
        };
    }
}
