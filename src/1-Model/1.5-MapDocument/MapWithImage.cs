// MapWithImage.cs
//
// WHAT: a map together with the bytes of its background image (the picture
// file itself, for example a PNG), as it is saved or opened; since format
// 1.20 also the bytes of its states' flag pictures and, since 1.29, of its
// characters' portraits, by file name.
//
// WHY IN THE MODEL: both the storage set (2), which writes and reads files,
// and the interface (3.3), which asks for saving and opening, need this
// pair. The architecture rules forbid set 3 to use set 2, so the shared
// type lives in the set both may use: the model. The model never looks
// inside the bytes; only the interface turns them into a picture.

using System;
using System.Collections.Generic;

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
    /// Pairs a map with its images, its flag pictures (format 1.20), its
    /// portraits (format 1.29) and the user's own symbols (format 1.32). Only
    /// the pictures the map names are kept (MapDocument.PictureFileNames).
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="imageBytes">The shown image's bytes, or null (see the first constructor).</param>
    /// <param name="otherImageBytes">The other images' bytes (see the second constructor), or null.</param>
    /// <param name="pictureBytes">
    /// File name to the picture file's bytes; a flag or portrait missing here has
    /// no known picture (its file was not found). Null means none known.
    /// </param>
    public MapWithImage(MapDocument map, byte[]? imageBytes, IReadOnlyList<byte[]?>? otherImageBytes,
        IReadOnlyDictionary<string, byte[]>? pictureBytes)
        : this(map, imageBytes, otherImageBytes)
    {
        Dictionary<string, byte[]> kept = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        if (pictureBytes != null)
        {
            foreach (string name in map.PictureFileNames())
            {
                if (pictureBytes.TryGetValue(name, out byte[]? bytes))
                {
                    kept[name] = bytes;
                }
            }
        }

        PictureBytes = kept;
    }

    /// <summary>The map (its Background names the image and its place).</summary>
    public MapDocument Map { get; }

    /// <summary>The image file's bytes, or null (see the constructor).</summary>
    public byte[]? ImageBytes { get; }

    /// <summary>The other images' bytes, one entry per <c>Map.OtherBackgrounds</c> (null where the file was not found).</summary>
    public IReadOnlyList<byte[]?> OtherImageBytes { get; }

    /// <summary>The bytes of flags, portraits and the user's own symbols by file name (formats 1.20, 1.29 and 1.32): only pictures the map names; a missing name has no known picture.</summary>
    public IReadOnlyDictionary<string, byte[]> PictureBytes { get; } = new Dictionary<string, byte[]>(StringComparer.Ordinal);

    /// <summary>
    /// The parts of the one-file map this map was opened from, by name
    /// (MapPackage, subset 2.2), given back when saving: a part the app does
    /// not know, or a picture it could not show, is then not lost.
    /// </summary>
    public IReadOnlyDictionary<string, byte[]> KeptParts { get; init; } = new Dictionary<string, byte[]>(StringComparer.Ordinal);

    /// <summary>True when the map names a background image whose bytes are missing (the file was not found).</summary>
    public bool IsImageMissing
    {
        get { return Map.Background != null && ImageBytes == null; }
    }
}
