// PortraitPictures.cs
//
// WHAT: the portraits of the open map's characters (format 1.29), kept for
// the whole editing session: for each portrait file name
// ("portrait-3f9a0c1d2e4b.png"), the file's bytes (to save them beside the
// map) and, once it has been shown, the picture made from them.
//
// WHY NOT FlagPictures.cs: a map has a few dozen flags, small and all shown
// at once, but it can have hundreds of portraits, each a photo-sized
// picture. So a portrait is
//   - turned into a picture only the first time it is shown;
//   - then kept no larger than LargestSide pixels: a 4000 x 3000 picture
//     would take 48 MB of memory, 512 x 384 takes under 1 MB. The file
//     itself is never changed.
//
// WHY THE BYTES ARE KEPT EVEN WHEN NOBODY USES THEM ANY MORE: undo can bring
// a removed portrait back. Saving writes only those the map still names
// (MapWithImage keeps only those).
//
// WHY THE FIRST BYTES ARE CHECKED: a map file can come from a friend and
// name any file of its folder; a file that is not a picture must not be
// copied beside the map at the next save. Every PNG and every JPEG file
// starts with fixed bytes (established: the PNG and JPEG standards), and
// looking at them is instant, while reading hundreds of pictures is not.

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The portraits of a session, by file name (see the file header).</summary>
public sealed class PortraitPictures
{
    /// <summary>The longest side of a portrait kept in memory, in pixels.</summary>
    public const int LargestSide = 512;

    private static readonly byte[] PngStart = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly byte[] JpegStart = { 0xFF, 0xD8, 0xFF };

    private readonly Dictionary<string, byte[]> bytesByName = new Dictionary<string, byte[]>(StringComparer.Ordinal);

    // Filled by Find; null for bytes that could not be read as a picture (not tried again).
    private readonly Dictionary<string, Bitmap?> picturesByName = new Dictionary<string, Bitmap?>(StringComparer.Ordinal);

    /// <summary>Every kept portrait's bytes, by file name.</summary>
    public IReadOnlyDictionary<string, byte[]> Bytes
    {
        get { return bytesByName; }
    }

    /// <summary>Keeps a portrait under its file name, when its bytes start like a PNG or a JPEG picture.</summary>
    /// <param name="fileName">The portrait's file name, for example "portrait-3f9a0c1d2e4b.png".</param>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>True when kept (or already kept); false when it is not a portrait's name, not such a picture, or too large.</returns>
    public bool TryAdd(string fileName, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytesByName.ContainsKey(fileName))
        {
            return true;
        }

        bool startsRight = bytes.AsSpan().StartsWith(PngStart) || bytes.AsSpan().StartsWith(JpegStart);
        if (!startsRight || bytes.Length > CharacterPortrait.MostBytes || !CharacterPortrait.IsPortraitFileName(fileName))
        {
            return false;
        }

        bytesByName[fileName] = bytes;
        return true;
    }

    /// <summary>The picture of a portrait, made the first time it is asked for.</summary>
    /// <param name="fileName">The portrait's file name, or null.</param>
    /// <returns>The picture (at most LargestSide pixels wide and high), or null when none is known or it cannot be read.</returns>
    public Bitmap? Find(string? fileName)
    {
        if (fileName == null || !bytesByName.TryGetValue(fileName, out byte[]? bytes))
        {
            return null;
        }

        if (!picturesByName.TryGetValue(fileName, out Bitmap? picture))
        {
            picture = Decode(bytes);
            picturesByName[fileName] = picture;
        }

        return picture;
    }

    // The picture made from the bytes, made smaller when it is large; null when they are not a picture.
    private static Bitmap? Decode(byte[] bytes)
    {
        try
        {
            using MemoryStream stream = new MemoryStream(bytes);
            Bitmap whole = new Bitmap(stream);
            int longest = Math.Max(whole.PixelSize.Width, whole.PixelSize.Height);
            if (longest <= LargestSide)
            {
                return whole;
            }

            double scale = (double)LargestSide / longest;
            PixelSize smaller = new PixelSize(
                Math.Max(1, (int)Math.Round(whole.PixelSize.Width * scale)),
                Math.Max(1, (int)Math.Round(whole.PixelSize.Height * scale)));
            Bitmap reduced = whole.CreateScaledBitmap(smaller, BitmapInterpolationMode.HighQuality);
            whole.Dispose();
            return reduced;
        }
        catch (Exception)
        {
            // Every kind of error means "not a picture": the picture reader
            // (Skia, inside Avalonia) does not say which errors it may give.
            return null;
        }
    }
}
