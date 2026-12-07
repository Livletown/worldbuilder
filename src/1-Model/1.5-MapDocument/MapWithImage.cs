// MapWithImage.cs
//
// WHAT: a map together with the bytes of its background image (the picture
// file itself, for example a PNG), as it is saved or opened; since format
// 1.20 also the bytes of its states' flag pictures, by file name.
//
// WHY IN THE MODEL: both the storage set (2), which writes and reads files,
// and the interface (3.3), which asks for saving and opening, need this
// pair. The architecture rules forbid set 3 to use set 2, so the shared
// type lives in the set both may use: the model. The model never looks
// inside the bytes; only the interface turns them into a picture.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A map and its background image's bytes. Example:
/// <c>new MapWithImage(editor.ToDocument(), File.ReadAllBytes("europe.png"))</c>.
/// </summary>
public sealed class MapWithImage
{
    /// <summary>Pairs a map with its image.</summary>
    /// <param name="map">The map.</param>
    /// <param name="imageBytes">
    /// The image file's bytes, or null: when the map has no background, or when
    /// its image file could not be found beside the map file.
    /// </param>
    public MapWithImage(MapDocument map, byte[]? imageBytes)
        : this(map, imageBytes, null)
    {
    }

    /// <summary>Pairs a map with its shown image and its other images (format 1.8).</summary>
    /// <param name="map">The map.</param>
    /// <param name="imageBytes">The shown image's bytes, or null (see the first constructor).</param>
    /// <param name="otherImageBytes">
    /// The other images' bytes, in the order of <c>map.OtherBackgrounds</c> (an entry is null
    /// when that file was not found); null means none known.
    /// </param>
    /// <exception cref="ArgumentException">The list does not have one entry per other image.</exception>
    public MapWithImage(MapDocument map, byte[]? imageBytes, IReadOnlyList<byte[]?>? otherImageBytes)
    {
        ArgumentNullException.ThrowIfNull(map);
        Map = map;
        ImageBytes = imageBytes;
        if (otherImageBytes != null && otherImageBytes.Count != map.OtherBackgrounds.Count)
        {
            throw new ArgumentException("Give one entry per other background image.", nameof(otherImageBytes));
        }

        List<byte[]?> others = new List<byte[]?>();
        for (int i = 0; i < map.OtherBackgrounds.Count; i++)
        {
            others.Add(otherImageBytes == null ? null : otherImageBytes[i]);
        }

        OtherImageBytes = others;
    }

    /// <summary>
    /// Pairs a map with its images and its flag pictures (format 1.20). Only
    /// the flags the map names are kept (Flags of its book of characters).
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="imageBytes">The shown image's bytes, or null (see the first constructor).</param>
    /// <param name="otherImageBytes">The other images' bytes (see the second constructor), or null.</param>
    /// <param name="flagBytes">
    /// Flag file name to the picture file's bytes; a flag missing here has
    /// no known picture (its file was not found). Null means none known.
    /// </param>
    public MapWithImage(MapDocument map, byte[]? imageBytes, IReadOnlyList<byte[]?>? otherImageBytes,
        IReadOnlyDictionary<string, byte[]>? flagBytes)
        : this(map, imageBytes, otherImageBytes)
    {
        Dictionary<string, byte[]> kept = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        if (flagBytes != null)
        {
            foreach (StateFlag flag in map.Characters.Flags)
            {
                if (flagBytes.TryGetValue(flag.FileName, out byte[]? bytes))
                {
                    kept[flag.FileName] = bytes;
                }
            }
        }

        FlagBytes = kept;
    }

    /// <summary>The map (its Background names the image and its place).</summary>
    public MapDocument Map { get; }

    /// <summary>The image file's bytes, or null (see the constructor).</summary>
    public byte[]? ImageBytes { get; }

    /// <summary>The other images' bytes, one entry per <c>Map.OtherBackgrounds</c> (null where the file was not found).</summary>
    public IReadOnlyList<byte[]?> OtherImageBytes { get; }

    /// <summary>The flag pictures' bytes by file name (format 1.20): only flags the map names; a missing name has no known picture.</summary>
    public IReadOnlyDictionary<string, byte[]> FlagBytes { get; } = new Dictionary<string, byte[]>(StringComparer.Ordinal);

    /// <summary>True when the map names a background image whose bytes are missing (the file was not found).</summary>
    public bool IsImageMissing
    {
        get { return Map.Background != null && ImageBytes == null; }
    }
}
