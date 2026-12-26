// PortraitPictures.cs
//
// WHAT: the portraits of the open map's characters (format 1.29), kept for
// the whole editing session: for each portrait file name
// ("portrait-3f9a0c1d2e4b.png"), the file's bytes (to save them beside the
// map) and, once it has been shown, the picture made from them.
//
// Another store of this class keeps the user's own symbols of the Cartography
// layer (format 1.32), at a larger size (CartographyPainter.LargestOwnPicture).
//
// WHY NOT FlagPictures.cs: a map has a few dozen flags, small and all shown
// at once, but it can have hundreds of portraits, each a photo-sized
// picture. So a portrait is
//   - turned into a picture only the first time it is shown;
//   - then kept no larger than LargestSide pixels: a 4000 x 3000 picture
//     would take 48 MB of memory, 512 x 384 takes under 1 MB.
// The file's own bytes are not changed; they stay in memory while the map
// is open (a known limit: 300 portraits of 5 MB each take 1.5 GB).
//
// WHY THE BYTES ARE KEPT EVEN WHEN NOBODY USES THEM ANY MORE: undo can bring
// a removed portrait back. Saving writes only those the map still names
// (MapWithImage keeps only those).
//
// WHY THE FIRST BYTES ARE CHECKED: a map file can come from a friend and
// name any file of its folder; a file that is not a picture must not be
// copied beside the map at the next save. The size written at the start of
// every PNG and JPEG file (PictureSize.cs) says so at once, while reading
// hundreds of whole pictures would be slow. It also lets the app refuse a
// small file holding a huge picture (MostPixels).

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
    /// <summary>The longest side of a portrait kept in memory, in pixels (a store may be given another one).</summary>
    public const int LargestSide = 512;

    /// <summary>The most pixels (width times height) a portrait may have: 50 million, more than most cameras give.</summary>
    public const long MostPixels = 50_000_000;

    private readonly Dictionary<string, byte[]> bytesByName = new Dictionary<string, byte[]>(StringComparer.Ordinal);

    private readonly int largestSide;

    // Filled by Find; null for bytes that could not be read as a picture (not tried again).
    private readonly Dictionary<string, Bitmap?> picturesByName = new Dictionary<string, Bitmap?>(StringComparer.Ordinal);

    /// <summary>Creates an empty store.</summary>
    /// <param name="largestSide">The longest side of a picture kept in memory, in pixels.</param>
    public PortraitPictures(int largestSide = LargestSide)
    {
        this.largestSide = largestSide;
    }

    /// <summary>Every kept portrait's bytes, by file name.</summary>
    public IReadOnlyDictionary<string, byte[]> Bytes
    {
        get { return bytesByName; }
    }

    /// <summary>Keeps a portrait under its file name, when its bytes start like a PNG or a JPEG picture of a reasonable size.</summary>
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

        PixelSize? size = PictureSize.Read(bytes);
        if (size == null || (long)size.Value.Width * size.Value.Height > MostPixels || bytes.Length > CharacterPortrait.MostBytes || !CharacterPortrait.IsPortraitFileName(fileName))
        {
            return false;
        }

        bytesByName[fileName] = bytes;
        return true;
    }

    /// <summary>The picture of a portrait, made the first time it is asked for.</summary>
    /// <param name="fileName">The portrait's file name, or null.</param>
    /// <returns>The picture (at most as wide and high as this store allows), or null when none is known or it cannot be read.</returns>
    public Bitmap? Find(string? fileName)
    {
        if (fileName == null || !bytesByName.TryGetValue(fileName, out byte[]? bytes))
        {
            return null;
        }

        if (!picturesByName.TryGetValue(fileName, out Bitmap? picture))
        {
            picture = Decode(bytes, PictureSize.Read(bytes)!.Value);  // TryAdd kept only bytes with a size
            picturesByName[fileName] = picture;
        }

        return picture;
    }

    // The picture made from the bytes, made smaller when it is large; null when they are not a picture.
    private Bitmap? Decode(byte[] bytes, PixelSize size)
    {
        try
        {
            using MemoryStream stream = new MemoryStream(bytes);
            if (Math.Max(size.Width, size.Height) <= largestSide)
            {
                return new Bitmap(stream);
            }

            // Read directly at the smaller size (the other side follows, keeping the shape).
            return size.Width >= size.Height
                ? Bitmap.DecodeToWidth(stream, largestSide, BitmapInterpolationMode.HighQuality)
                : Bitmap.DecodeToHeight(stream, largestSide, BitmapInterpolationMode.HighQuality);
        }
        catch (Exception)
        {
            // Every kind of error means "not a picture": the picture reader
            // (Skia, inside Avalonia) does not say which errors it may give.
            return null;
        }
    }
}
