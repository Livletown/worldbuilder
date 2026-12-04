// MapFileStore.cs
//
// WHAT: saves a map to a file and opens a map from a file.
//
// WHY "IN THE BACKGROUND" (async): writing or reading tens of megabytes takes
// a noticeable time; doing it on a background thread keeps the window
// responsive.
//
// WHY A SNAPSHOT FIRST: SaveAsync turns the map into text immediately, on the
// caller's thread, and only then writes that text in the background. Once
// editing exists (step 4) the user may keep drawing while the file is being
// written; the file must hold the map exactly as it was when "Save" was
// pressed, not a mix of before and after.
// Known limit (inferred): making the text of a very large map may itself take
// a fraction of a second; to be measured in the step 3 benchmark.
//
// Files are UTF-8 text without a "byte order mark", the most common form for
// JSON files, readable by every text editor.

using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

using FantasyMap.Model.MapDocument;
using FantasyMap.Storage.FormatAndVersions;

namespace FantasyMap.Storage.FilesAndSaving;

/// <summary>Saves and opens map files. Example: <c>await MapFileStore.SaveAsync(map, path);</c>.</summary>
public static class MapFileStore
{
    // UTF-8 without the optional 3-byte "byte order mark" at the start.
    private static readonly UTF8Encoding Utf8WithoutMark = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Saves a map safely (see SafeFileWriter), writing in the background.</summary>
    /// <param name="map">The map to save; its text is made before this method returns.</param>
    /// <param name="filePath">The file to create or replace.</param>
    /// <returns>A task that ends when the file is fully written.</returns>
    /// <exception cref="MapFileException">The map is not consistent; nothing is written. Thrown immediately.</exception>
    public static Task SaveAsync(MapDocument map, string filePath)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(filePath);

        string text = MapJsonWriter.Write(map); // the snapshot (see the file header)
        byte[] bytes = Utf8WithoutMark.GetBytes(text);
        return Task.Run(() => SafeFileWriter.Write(filePath, stream => stream.Write(bytes, 0, bytes.Length)));
    }

    /// <summary>Opens a map file, reading and checking it in the background.</summary>
    /// <param name="filePath">The file to open.</param>
    /// <returns>The map.</returns>
    /// <exception cref="MapFileException">The file is not a valid map; Problems lists why.</exception>
    /// <exception cref="IOException">The file could not be read (missing, locked...).</exception>
    public static Task<MapDocument> LoadAsync(string filePath)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        return Task.Run(() =>
        {
            // Encoding.UTF8 also accepts files that DO start with a byte order mark.
            string text = File.ReadAllText(filePath, Encoding.UTF8);
            return MapJsonReader.Read(text);
        });
    }
}
