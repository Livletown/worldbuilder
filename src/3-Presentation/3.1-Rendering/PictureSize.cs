// PictureSize.cs
//
// WHAT: reads the width and height written at the start of a PNG or JPEG
// file, without reading the picture itself.
//
// WHY: a small file can hold a huge picture (a plain 20000 x 20000 PNG is
// about 1 MB on disk but over 1 GB once read). Knowing the size first, the
// app refuses such a picture before it fills the computer's memory
// (PortraitPictures.cs), and reads a large one directly at a smaller size.
//
// HOW (established: the PNG specification, section 11.2.2, and the JPEG
// standard ITU-T T.81, annex B):
//   - PNG: 8 fixed bytes, then the "IHDR" block: the width is in bytes 16
//     to 19 and the height in bytes 20 to 23, largest byte first;
//   - JPEG: the fixed bytes FF D8, then blocks: FF, a kind, and a length
//     in 2 bytes (which counts itself). The kinds C0 to CF, except C4, C8
//     and CC, start the picture: after the length come 1 byte, the height
//     (2 bytes) and the width (2 bytes).

using System;
using System.Buffers.Binary;
using Avalonia;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Reads the size of a PNG or JPEG picture from its first bytes (see the file header).</summary>
public static class PictureSize
{
    private static readonly byte[] PngStart = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    /// <summary>The size written in a PNG or JPEG file.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The width and height in pixels, or null when the bytes are not such a file (or are cut short before the size).</returns>
    public static PixelSize? Read(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        PixelSize? size = null;
        if (bytes.Length >= 24 && bytes.AsSpan().StartsWith(PngStart))
        {
            size = new PixelSize(
                BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)),
                BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)));
        }
        else if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xD8)
        {
            size = ReadJpeg(bytes);
        }

        return size != null && size.Value.Width > 0 && size.Value.Height > 0 ? size : null;
    }

    // Walks from block to block until the one holding the size.
    private static PixelSize? ReadJpeg(byte[] bytes)
    {
        int at = 2;  // after FF D8
        while (at + 9 <= bytes.Length)
        {
            if (bytes[at] != 0xFF)
            {
                return null;  // not a block: a damaged file
            }

            byte kind = bytes[at + 1];
            if (kind == 0xFF)
            {
                at = at + 1;  // extra FF bytes may stand before a kind
                continue;
            }

            if (kind >= 0xC0 && kind <= 0xCF && kind != 0xC4 && kind != 0xC8 && kind != 0xCC)
            {
                int height = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(at + 5));
                int width = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(at + 7));
                return new PixelSize(width, height);
            }

            // The 2 bytes of FF and kind, then the block. The length counts at least itself, so the walk always moves on.
            at = at + 2 + BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(at + 2));
        }

        return null;
    }
}
