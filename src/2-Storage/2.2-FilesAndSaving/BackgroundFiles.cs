// BackgroundFiles.cs
//
// WHAT: keeps a map's background image as a file BESIDE the map file, named
// after the map: "Europe.map.json" gets "Europe.background.png".
//
// Other images (format 1.8: kept, not shown) go beside it too, numbered:
// "Europe.background-2.jpg", "Europe.background-3.png"...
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
using System.Globalization;
using System.IO;

using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Writes and reads background images beside map files (see the file header).</summary>
public static class BackgroundFiles
{
    // Endings removed from a map's name to get its base name, longest first.
    private static readonly string[] MapEndings = { ".map.json.gz", ".map.json", ".json.gz", ".json", ".gz" };

    /// <summary>
    /// The name of the image file that goes with a map file.
    /// Example: <c>NameBeside("C:\maps\Europe.map.json", ".png")</c> gives <c>"Europe.background.png"</c>.
    /// </summary>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <param name="imageExtension">The image's extension with its dot, for example ".png" (may be empty).</param>
    /// <returns>A plain file name, without folder.</returns>
    public static string NameBeside(string mapFilePath, string imageExtension)
    {
        return NameBeside(mapFilePath, imageExtension, 1);
    }

    /// <summary>
    /// The name of the image file number <paramref name="number"/> that goes with a map file:
    /// 1 is the shown image, 2 and more the other images.
    /// Example: <c>NameBeside("Europe.map.json", ".jpg", 2)</c> gives <c>"Europe.background-2.jpg"</c>.
    /// </summary>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <param name="imageExtension">The image's extension with its dot (may be empty).</param>
    /// <param name="number">1 for the shown image; 2, 3... for the others.</param>
    /// <returns>A plain file name, without folder.</returns>
    public static string NameBeside(string mapFilePath, string imageExtension, int number)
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

        string suffix = number <= 1 ? "" : "-" + number.ToString(CultureInfo.InvariantCulture);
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
        // saved as it is, still naming its old file.
        BackgroundImage shown = WriteOne(background, content.ImageBytes, mapFilePath, 1);
        List<BackgroundImage> others = new List<BackgroundImage>();
        for (int i = 0; i < content.Map.OtherBackgrounds.Count; i++)
        {
            others.Add(WriteOne(content.Map.OtherBackgrounds[i], content.OtherImageBytes[i], mapFilePath, i + 2));
        }

        return content.Map.WithBackground(shown, others);
    }

    // Writes one image as file number "number" beside the map; returns the
    // image naming that copy (or unchanged when its bytes are unknown).
    private static BackgroundImage WriteOne(BackgroundImage image, byte[]? bytes, string mapFilePath, int number)
    {
        if (bytes == null)
        {
            return image;
        }

        string imageName = NameBeside(mapFilePath, Path.GetExtension(image.FileName), number);
        string folder = Path.GetDirectoryName(Path.GetFullPath(mapFilePath)) ?? "";
        SafeFileWriter.Write(Path.Combine(folder, imageName), stream => stream.Write(bytes, 0, bytes.Length));
        return new BackgroundImage(imageName, image.Area);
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
