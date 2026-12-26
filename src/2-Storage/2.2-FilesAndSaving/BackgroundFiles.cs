// BackgroundFiles.cs
//
// WHAT: keeps a map's background image as a file BESIDE the map file, named
// after the map: "Europe.map.json" gets "Europe.background.png".
//
// A map with several images (format 1.8: one shown, others kept) names
// EVERY copy after its content instead: "Europe.background-3f9a0c1d2e4b.jpg"
// (12 letters from a SHA-256 fingerprint of the picture's bytes). So a save
// never writes one picture over the file of another one that the map file
// on disk still names: if the app stops in the middle of a save (after
// "Next image" swapped the order, for example), every picture is still
// there. The same picture always gets the same name, so saving again only
// rewrites identical files. Known limit: copies that the map no longer
// names (a removed image) stay in the folder; they do no harm.
//
// WHY BESIDE: the project owner's choice (5 December 2026). The map file stays small,
// plain text; the picture stays an ordinary image file anyone can open. The
// cost: to share a map with its picture, both files must be sent (the
// install guide says so).
//
// WHY A COPY NAMED AFTER THE MAP (and not the original picture's path): the
// map then works on any computer, as long as the two files travel together,
// and "Save as" in another folder takes the picture along.
//
// WHY THE IMAGE IS WRITTEN FIRST: if the app stops between the two writes,
// the old map still names an image that exists (the new image is written
// safely beside it), so a map never names a half-written picture.

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Writes and reads background images beside map files (see the file header).</summary>
public static class BackgroundFiles
{
    // Endings removed from a map's name to get its base name, longest first.
    private static readonly string[] MapEndings = { MapPackage.Extension, ".map.json.gz", ".map.json", ".json.gz", ".json", ".gz" };

    /// <summary>
    /// The name of the image file that goes with a map file.
    /// Example: <c>NameBeside("C:\maps\Europe.map.json", ".png")</c> gives <c>"Europe.background.png"</c>.
    /// </summary>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <param name="imageExtension">The image's extension with its dot, for example ".png" (may be empty).</param>
    /// <returns>A plain file name, without folder.</returns>
    public static string NameBeside(string mapFilePath, string imageExtension)
    {
        return NameBeside(mapFilePath, imageExtension, null);
    }

    /// <summary>
    /// The name of an image file that goes with a map file, with a tag after
    /// "background" (null for none). Example:
    /// <c>NameBeside("Europe.map.json", ".jpg", "3f9a0c1d2e4b")</c> gives <c>"Europe.background-3f9a0c1d2e4b.jpg"</c>.
    /// </summary>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <param name="imageExtension">The image's extension with its dot (may be empty).</param>
    /// <param name="tag">Letters added after "background-", or null for the plain name.</param>
    /// <returns>A plain file name, without folder.</returns>
    public static string NameBeside(string mapFilePath, string imageExtension, string? tag)
    {
        ArgumentNullException.ThrowIfNull(mapFilePath);
        ArgumentNullException.ThrowIfNull(imageExtension);
        string name = Path.GetFileName(mapFilePath);
        string baseName = Path.GetFileNameWithoutExtension(name);
        foreach (string ending in MapEndings)
        {
            if (name.Length > ending.Length && name.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            {
                baseName = name.Substring(0, name.Length - ending.Length);
                break;
            }
        }

        string suffix = tag == null ? "" : "-" + tag;
        return baseName + ".background" + suffix + imageExtension;
    }

    /// <summary>
    /// Writes the images beside the map file (each one whose bytes are known)
    /// and returns the map as it must be saved: naming those copies.
    /// </summary>
    /// <param name="content">The map and its images' bytes.</param>
    /// <param name="mapFilePath">Where the map file will be saved.</param>
    /// <returns>The map to save.</returns>
    /// <exception cref="IOException">An image could not be written; the map is then not saved either.</exception>
    public static MapDocument WriteBeside(MapWithImage content, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        BackgroundImage? background = content.Map.Background;
        if (background == null)
        {
            return content.Map;
        }

        // An image whose bytes were lost (file not found when opening) is
        // saved as it is, still naming its old file. With one image the copy
        // has the plain name, as before format 1.8; with several, each copy
        // is named after its content (see the file header).
        bool several = content.Map.OtherBackgrounds.Count > 0;
        BackgroundImage shown = WriteOne(background, content.ImageBytes, mapFilePath, several);
        List<BackgroundImage> others = new List<BackgroundImage>();
        for (int i = 0; i < content.Map.OtherBackgrounds.Count; i++)
        {
            others.Add(WriteOne(content.Map.OtherBackgrounds[i], content.OtherImageBytes[i], mapFilePath, true));
        }

        return content.Map.WithBackground(shown, others);
    }

    // Writes one image beside the map (named after its content when
    // "byContent"); returns the image naming that copy (or unchanged when
    // its bytes are unknown).
    private static BackgroundImage WriteOne(BackgroundImage image, byte[]? bytes, string mapFilePath, bool byContent)
    {
        if (bytes == null)
        {
            return image;
        }

        string? tag = byContent ? ContentTag(bytes) : null;
        string imageName = NameBeside(mapFilePath, Path.GetExtension(image.FileName), tag);
        string folder = Path.GetDirectoryName(Path.GetFullPath(mapFilePath)) ?? "";
        SafeFileWriter.Write(Path.Combine(folder, imageName), stream => stream.Write(bytes, 0, bytes.Length));
        return new BackgroundImage(imageName, image.Area, image.AngleDegrees);
    }

    // 12 lowercase letters and digits from the SHA-256 fingerprint of the
    // bytes (a standard fingerprint: two different pictures practically
    // never share one; 12 letters keep the name short).
    internal static string ContentTag(byte[] bytes)
    {
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash, 0, 6).ToLowerInvariant();
    }

    /// <summary>Reads the image a map names, from the map file's folder.</summary>
    /// <param name="map">The map, just opened.</param>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <returns>The image's bytes, or null when the map has no image or the file cannot be read.</returns>
    public static byte[]? ReadBeside(MapDocument map, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        return map.Background == null ? null : ReadOne(map.Background, mapFilePath);
    }

    /// <summary>Reads the other images a map names (format 1.8), from the map file's folder.</summary>
    /// <param name="map">The map, just opened.</param>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <returns>One entry per <c>map.OtherBackgrounds</c>: the bytes, or null when that file cannot be read.</returns>
    public static List<byte[]?> ReadOthersBeside(MapDocument map, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        List<byte[]?> found = new List<byte[]?>();
        foreach (BackgroundImage image in map.OtherBackgrounds)
        {
            found.Add(ReadOne(image, mapFilePath));
        }

        return found;
    }

    private static byte[]? ReadOne(BackgroundImage image, string mapFilePath)
    {
        // The name was checked when reading (a plain name, no folders), so
        // this path is always inside the map file's own folder.
        string folder = Path.GetDirectoryName(Path.GetFullPath(mapFilePath)) ?? "";
        try
        {
            return File.ReadAllBytes(Path.Combine(folder, image.FileName));
        }
        catch (IOException)
        {
            return null; // missing or locked: the map opens without its picture
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
