// ElectionColours.cs
//
// WHAT: the colours given to new parties and new values, one after another.
// The user can change each one.
//
// WHY THIS LIST: neighbours in the list are far apart in hue and in lightness,
// so two lines of a chart are told apart, also by people who confuse red and
// green. The colours are Paul Tol's "bright" and "muted" schemes, made for
// that purpose (https://personal.sron.nl/~pault/).

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Elections;

/// <summary>Colours for new parties and values (see the file header).</summary>
public static class ElectionColours
{
    private static readonly IReadOnlyList<MapColour> List = new List<MapColour>
    {
        new MapColour(0x44, 0x77, 0xAA), new MapColour(0xEE, 0x66, 0x77), new MapColour(0x22, 0x88, 0x33), new MapColour(0xCC, 0xBB, 0x44),
        new MapColour(0x66, 0xCC, 0xEE), new MapColour(0xAA, 0x33, 0x77), new MapColour(0xCC, 0x66, 0x33), new MapColour(0x33, 0x22, 0x88),
        new MapColour(0x44, 0xAA, 0x99), new MapColour(0x88, 0x22, 0x55), new MapColour(0x99, 0x99, 0x33), new MapColour(0x77, 0x77, 0x77),
    };

    /// <summary>The colour of the n-th thing; the list starts again after its end.</summary>
    /// <param name="index">0 or more.</param>
    /// <returns>The colour.</returns>
    public static MapColour At(int index)
    {
        return List[index % List.Count];
    }
}
