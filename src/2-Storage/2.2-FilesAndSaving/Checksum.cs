// Checksum.cs
//
// WHAT: the CRC-32 checksum of some bytes, the one zip files store for each
// part.
// WHY: .NET does not compare it when it unpacks a part [observed with
// .NET 10: changed bytes were accepted], so a damaged map could open with
// other names or numbers in it, and the next save would keep them.
//
// HOW: the usual table method. Source: the PNG specification, annex D
// ("Sample CRC implementation"); PNG and zip use the same checksum.

using System;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Computes CRC-32 checksums (see the file header).</summary>
internal static class Checksum
{
    private static readonly uint[] Table = MakeTable();

    /// <summary>The checksum of some bytes. Example: the text "123456789" gives CBF43926 (hexadecimal).</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The checksum.</returns>
    public static uint Of(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        uint sum = 0xFFFFFFFF;
        foreach (byte one in bytes)
        {
            sum = Table[(sum ^ one) & 0xFF] ^ (sum >> 8);
        }

        return sum ^ 0xFFFFFFFF;
    }

    // What each possible byte does to the checksum, worked out once.
    private static uint[] MakeTable()
    {
        uint[] table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint value = i;
            for (int bit = 0; bit < 8; bit++)
            {
                value = (value & 1) == 1 ? 0xEDB88320 ^ (value >> 1) : value >> 1;
            }

            table[i] = value;
        }

        return table;
    }
}
