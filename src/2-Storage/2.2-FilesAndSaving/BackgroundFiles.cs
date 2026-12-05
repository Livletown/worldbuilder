// BackgroundFiles.cs
//
// WHAT: keeps a map's background image as a file BESIDE the map file, named
// after the map: "Europe.map.json" gets "Europe.background.png".
//
// WHY BESIDE: Alban's choice (5 December 2026). The map file stays small,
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

        return baseName + ".background" + imageExtension;
    }

    /// <summary>
    /// Writes the image beside the map file (when there is one and its bytes are
    /// known) and returns the map as it must be saved: naming that copy.
    /// </summary>
    /// <param name="content">The map and its image's bytes.</param>
    /// <param name="mapFilePath">Where the map file will be saved.</param>
    /// <returns>The map to save.</returns>
    /// <exception cref="IOException">The image could not be written; the map is then not saved either.</exception>
    public static MapDocument WriteBeside(MapWithImage content, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        BackgroundImage? background = content.Map.Background;
        if (background == null || content.ImageBytes == null)
        {
            // No image, or its bytes were lost (file not found when opening):
            // the map is saved as it is, still naming its old image.
            return content.Map;
        }

        string extension = Path.GetExtension(background.FileName);
        string imageName = NameBeside(mapFilePath, extension);
        string folder = Path.GetDirectoryName(Path.GetFullPath(mapFilePath)) ?? "";
        byte[] bytes = content.ImageBytes;
        SafeFileWriter.Write(Path.Combine(folder, imageName), stream => stream.Write(bytes, 0, bytes.Length));
        return content.Map.WithBackground(new BackgroundImage(imageName, background.Area));
    }

    /// <summary>Reads the image a map names, from the map file's folder.</summary>
    /// <param name="map">The map, just opened.</param>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <returns>The image's bytes, or null when the map has no image or the file cannot be read.</returns>
    public static byte[]? ReadBeside(MapDocument map, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        if (map.Background == null)
        {
            return null;
        }

        // The name was checked when reading (a plain name, no folders), so
        // this path is always inside the map file's own folder.
        string folder = Path.GetDirectoryName(Path.GetFullPath(mapFilePath)) ?? "";
        try
        {
            return File.ReadAllBytes(Path.Combine(folder, map.Background.FileName));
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
