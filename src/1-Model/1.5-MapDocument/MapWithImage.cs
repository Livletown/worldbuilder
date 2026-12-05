// MapWithImage.cs
//
// WHAT: a map together with the bytes of its background image (the picture
// file itself, for example a PNG), as it is saved or opened.
//
// WHY IN THE MODEL: both the storage set (2), which writes and reads files,
// and the interface (3.3), which asks for saving and opening, need this
// pair. The architecture rules forbid set 3 to use set 2, so the shared
// type lives in the set both may use: the model. The model never looks
// inside the bytes; only the interface turns them into a picture.

using System;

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
    {
        ArgumentNullException.ThrowIfNull(map);
        Map = map;
        ImageBytes = imageBytes;
    }

    /// <summary>The map (its Background names the image and its place).</summary>
    public MapDocument Map { get; }

    /// <summary>The image file's bytes, or null (see the constructor).</summary>
    public byte[]? ImageBytes { get; }

    /// <summary>True when the map names a background image whose bytes are missing (the file was not found).</summary>
    public bool IsImageMissing
    {
        get { return Map.Background != null && ImageBytes == null; }
    }
}
