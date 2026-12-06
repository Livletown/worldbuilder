// CharacterColours.cs
//
// WHAT: the colour of a character on the "Rulers" and "holders" map modes
// (format 1.15). Characters have no colour field: each one gets a colour
// worked out from its ID, so a ruler keeps the same colour on every
// computer, every time the map is opened, and a person ruling two states
// (a personal union, spec 3) colours both the same.
//
// HOW: the ID's characters are mixed into one number with the FNV-1a hash
// (Fowler, Noll and Vo; a well-known, very small hash made of plain
// integer steps, so it gives the same result on Windows and macOS,
// repository rule 7). The number picks one of 24 colours.
//
// KNOWN LIMIT: two neighbouring rulers have one chance in 24 of the same
// colour. A colour field the user can set could be added later.

using System;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>A character's colour on the map, from its ID (see the file header).</summary>
public static class CharacterColours
{
    // 24 colours around the colour wheel, mostly light, with a few deep ones
    // so that many rulers stay told apart.
    private static readonly MapColour[] Palette =
    {
        new MapColour(0xE5, 0x73, 0x73), new MapColour(0xF0, 0x62, 0x92), new MapColour(0xBA, 0x68, 0xC8), new MapColour(0x95, 0x75, 0xCD),
        new MapColour(0x79, 0x86, 0xCB), new MapColour(0x64, 0xB5, 0xF6), new MapColour(0x4F, 0xC3, 0xF7), new MapColour(0x4D, 0xD0, 0xE1),
        new MapColour(0x4D, 0xB6, 0xAC), new MapColour(0x81, 0xC7, 0x84), new MapColour(0xAE, 0xD5, 0x81), new MapColour(0xDC, 0xE7, 0x75),
        new MapColour(0xFF, 0xF1, 0x76), new MapColour(0xFF, 0xD5, 0x4F), new MapColour(0xFF, 0xB7, 0x4D), new MapColour(0xFF, 0x8A, 0x65),
        new MapColour(0xA1, 0x88, 0x7F), new MapColour(0x90, 0xA4, 0xAE), new MapColour(0xC6, 0x28, 0x28), new MapColour(0x6A, 0x1B, 0x9A),
        new MapColour(0x28, 0x35, 0x93), new MapColour(0x00, 0x83, 0x8F), new MapColour(0x2E, 0x7D, 0x32), new MapColour(0xEF, 0x6C, 0x00),
    };

    /// <summary>The colour of a character. Example: <c>CharacterColours.Of("ch-robert")</c> is always the same colour.</summary>
    /// <param name="characterId">The character's ID.</param>
    /// <returns>One of 24 colours.</returns>
    public static MapColour Of(string characterId)
    {
        ArgumentNullException.ThrowIfNull(characterId);

        // FNV-1a, 32 bits: start from the "offset basis", then for each
        // character mix it in (exclusive or) and multiply by the "FNV prime".
        // "unchecked" lets the multiplication wrap around, as the method wants.
        uint hash = 2166136261;
        foreach (char letter in characterId)
        {
            hash ^= letter;
            hash = unchecked(hash * 16777619);
        }

        return Palette[hash % (uint)Palette.Length];
    }
}
