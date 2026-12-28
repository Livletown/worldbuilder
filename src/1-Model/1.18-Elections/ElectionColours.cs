// ElectionColours.cs
//
// WHAT: the colours given to new parties and new values, one after another.
// The user can change each one.
//
// WHY THIS LIST: neighbours in the list are far apart in hue and in lightness,
// so two lines of a chart are told apart, also by people who confuse red and
// green. The first eight were measured: neighbours stay apart for the three
// kinds of colour blindness, and each shows on parchment, on white and on the
// dark theme. The others are only for a very long list.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Elections;

/// <summary>Colours for new parties and values (see the file header).</summary>
public static class ElectionColours
{
    private static readonly IReadOnlyList<MapColour> List = new List<MapColour>
    {
        new MapColour(0x2F, 0x7F, 0xDD), new MapColour(0xE0, 0x48, 0x4A), new MapColour(0x0A, 0xAC, 0x8A), new MapColour(0xCC, 0x8A, 0x00),
        new MapColour(0x7A, 0x62, 0xE0), new MapColour(0x4C, 0x9A, 0x1E), new MapColour(0xE2, 0x60, 0x8F), new MapColour(0x00, 0x99, 0xBB),
        new MapColour(0x9A, 0x5B, 0x2E), new MapColour(0x5B, 0x7A, 0x8C), new MapColour(0x9A, 0x3B, 0x8E), new MapColour(0x77, 0x77, 0x77),
    };

    /// <summary>How many different colours there are.</summary>
    public static int Count
    {
        get { return List.Count; }
    }

    /// <summary>The colour of the n-th thing; the list starts again after its end.</summary>
    /// <param name="index">0 or more.</param>
    /// <returns>The colour.</returns>
    public static MapColour At(int index)
    {
        return List[index % List.Count];
    }

    /// <summary>The first colour that no party of a year has yet: two parties that never met may have the same.</summary>
    /// <param name="society">The society.</param>
    /// <param name="year">The year, or null to look at the parties of every year.</param>
    /// <returns>The colour.</returns>
    public static MapColour FreeIn(Society society, double? year)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<Party> parties = new List<Party>(society.Parties).FindAll(party => year == null || party.ExistsAt(year.Value));
        foreach (MapColour colour in List)
        {
            if (!parties.Exists(party => party.Colour == colour))
            {
                return colour;
            }
        }

        return At(society.Parties.Count);
    }
}
