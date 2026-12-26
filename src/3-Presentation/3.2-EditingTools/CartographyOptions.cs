// CartographyOptions.cs
//
// WHAT: what the Cartography tool is set to: what a click does, which symbol
// or line it draws, how large, which lettering. The panel (subset 3.3,
// CartographyPanel) writes these; the tool reads them.
//
// WHY NOT SAVED: like the width of the paint brush, these belong to the
// hand at work, not to the map.

using System.Collections.Generic;
using Worldbuilder.Model.Cartography;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>What the Cartography tool does with the mouse.</summary>
public enum CartographyAction
{
    /// <summary>One symbol per click.</summary>
    Stamp,

    /// <summary>Many symbols while dragging, spread evenly.</summary>
    Brush,

    /// <summary>Symbols all over a clicked province.</summary>
    Fill,

    /// <summary>A line while dragging: a road, a wall...</summary>
    Line,

    /// <summary>Exactly what the hand draws while dragging.</summary>
    Pen,

    /// <summary>A text where one clicks.</summary>
    Text,

    /// <summary>Select, move and change drawings.</summary>
    Select,

    /// <summary>Erase the drawings under the cursor.</summary>
    Erase,
}

/// <summary>The settings of the Cartography tool (see the file header).</summary>
public sealed class CartographyOptions
{
    /// <summary>What a click does.</summary>
    public CartographyAction Action { get; set; } = CartographyAction.Stamp;

    /// <summary>The symbols drawn; the brush and Fill mix them. Empty only while the user's own pictures are chosen and there is none yet.</summary>
    public IReadOnlyList<SymbolKind> Kinds { get; set; } = new[] { SymbolKind.Find("old-mountain")! };

    /// <summary>The style "Decorate all" draws in; the user's own pictures have none, so it then uses the 1600s.</summary>
    public SymbolStyle Symbols { get; set; } = SymbolStyle.Medieval;

    /// <summary>The colour of the pen (PenColour.cs).</summary>
    public string PenColourId { get; set; } = PenColour.All[0].Id;

    /// <summary>True when what the pen draws is closed and filled with its colour.</summary>
    public bool PenFilled { get; set; }

    /// <summary>The kind of line.</summary>
    public string LineKindId { get; set; } = "road";

    /// <summary>How large symbols and lines are: 1 as usual, 2 twice as large.</summary>
    public double Size { get; set; } = 1;

    /// <summary>How close the brush and Fill put symbols: 1 as usual, 2 twice as close.</summary>
    public double Density { get; set; } = 1;

    /// <summary>The brush's radius on screen, in pixels.</summary>
    public double BrushPixels { get; set; } = 45;

    /// <summary>The words of the next text.</summary>
    public string Text { get; set; } = "";

    /// <summary>The lettering of the next text.</summary>
    public LetterStyle Style { get; set; } = LetterStyle.Roman;

    /// <summary>The height of its letters, compared with a mountain.</summary>
    public double TextSize { get; set; } = 0.8;

    /// <summary>How much it is turned, in degrees.</summary>
    public double Angle { get; set; }

    /// <summary>How much it is bent, from -1 to 1.</summary>
    public double Bend { get; set; }

    /// <summary>Extra space between its letters.</summary>
    public double Spacing { get; set; } = 0.1;
}
