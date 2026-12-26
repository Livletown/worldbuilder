// PenColour.cs
//
// WHAT: the colours of the Cartography tool's pen.
//
// WHY A SHORT LIST and not any colour: the drawings keep the few inks and
// washes of an old map, and follow the layer's look (ink only, black ink).
//
// WHY TEXT IDS: as for symbols (SymbolKind.cs). Never reuse an ID.

using System.Collections.Generic;

namespace Worldbuilder.Model.Cartography;

/// <summary>One colour of the pen (see the file header).</summary>
/// <param name="Id">Its ID in map files, for example "red".</param>
/// <param name="Name">Its name on screen.</param>
public sealed record PenColour(string Id, string Name)
{
    /// <summary>The ID of blue: a shape filled with it counts as a lake (MapDecorator.cs).</summary>
    public const string Blue = "blue";

    /// <summary>Every colour, in the panel's order; the first one is ordinary ink.</summary>
    public static readonly IReadOnlyList<PenColour> All = new List<PenColour>
    {
        new("ink", "Ink"),
        new("red", "Red"),
        new("green", "Green"),
        new(Blue, "Blue"),
        new("gold", "Gold"),
        new("brown", "Pale brown"),
    };
}
