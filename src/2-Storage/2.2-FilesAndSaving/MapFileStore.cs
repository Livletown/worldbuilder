// MapFileStore.cs
//
// WHAT: saves a map to a file and opens a map from a file, together with its
// background image (saved as a copy BESIDE the map file: see BackgroundFiles).
//
// WHY "IN THE BACKGROUND" (async): writing or reading tens of megabytes takes
// a noticeable time; doing it on a background thread keeps the window
// responsive.
//
// WHY THE MAP CAN BE WRITTEN ON ANOTHER THREAD WHILE THE USER KEEPS DRAWING:
// the MapDocument given to SaveAsync is a read-only snapshot (MapEditor.
// ToDocument copies the lists, and the elements in them are never changed,
// only replaced). So the file holds the map exactly as it was when "Save"
// was pressed, even if the user draws meanwhile.
//
// ONE FILE FOR EVERYTHING (0.65.0): a path ending in ".worldmap" holds the
// map and all its pictures (MapPackage.cs). It is what the app offers first;
// the kinds below are still read and written.
//
// COMPRESSED FILES: a path ending in ".gz" (for example "europe.map.json.gz")
// is written as the same text, compressed with gzip, the standard used by
// .svgz files: often 5 to 10 times smaller for text [established range], so
// easier to send. When opening, the first two bytes tell whether a file is
// compressed (gzip files always start with 1F 8B), whatever its name.
//
// Files are UTF-8 text without a "byte order mark", the most common form for
// JSON files, readable by every text editor.

using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;

using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FormatAndVersions;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Saves and opens map files. Example: <c>await MapFileStore.SaveAsync(map, path);</c>.</summary>
public static class MapFileStore
{
    /// <summary>The usual ending of a map file name.</summary>
    public const string PlainExtension = ".map.json";

    /// <summary>The usual ending of a compressed map file name.</summary>
    public const string CompressedExtension = ".map.json.gz";

    // UTF-8 without the optional 3-byte "byte order mark" at the start.
    private static readonly UTF8Encoding Utf8WithoutMark = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    // UTF-8 that throws an error on bytes that are not valid UTF-8.
    private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Says whether a file name asks for a compressed file (it ends with ".gz", any letter case).</summary>
    /// <param name="filePath">The file's path or name.</param>
    /// <returns>True for "europe.map.json.gz".</returns>
    public static bool IsCompressedName(string filePath)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        return filePath.EndsWith(".gz", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Saves a map safely (see SafeFileWriter), writing in the background.</summary>
    /// <param name="map">The map to save (a read-only snapshot).</param>
    /// <param name="filePath">The file to create or replace; compressed when it ends with ".gz".</param>
    /// <returns>A task that ends when the file is fully written.</returns>
    /// <exception cref="MapFileException">The map is not consistent; nothing is written.</exception>
    public static Task SaveAsync(MapDocument map, string filePath)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(filePath);
        return Task.Run(() => Save(map, filePath));
    }

    /// <summary>
    /// Saves a map and its pictures: all in one file when the path ends with
    /// ".worldmap" (MapPackage). Otherwise the image is copied beside the map
    /// file first (named after the map, see BackgroundFiles), then the map,
    /// which names that copy. When the image bytes are missing, the map keeps
    /// its old image name and no image is written. The flags' pictures
    /// (format 1.20) and the portraits (format 1.29) are written beside it first too (PictureFiles).
    /// </summary>
    /// <param name="content">The map (a read-only snapshot) and its image's bytes.</param>
    /// <param name="filePath">The map file to create or replace.</param>
    /// <param name="privateFolder">True for the app's own autosave folder, where pictures of the same name may be replaced.</param>
    /// <returns>A task that ends when both files are fully written.</returns>
    /// <exception cref="MapFileException">The map is not consistent; nothing is written.</exception>
    public static Task SaveWithImageAsync(MapWithImage content, string filePath, bool privateFolder = false)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(filePath);
        return Task.Run(() =>
        {
            if (MapPackage.IsPackageName(filePath) || IsRenamedPackage(filePath))
            {
                MapPackage.Write(content, filePath);
                return;
            }

            PictureFiles.WriteBeside(content, filePath, replaceOthers: privateFolder);  // flags and portraits keep their names
            MapDocument map = BackgroundFiles.WriteBeside(content, filePath);
            Save(map, filePath);
        });
    }

    /// <summary>Opens a map file, reading and checking it in the background.</summary>
    /// <param name="filePath">The file to open (plain or compressed).</param>
    /// <param name="upgrades">Upgrades files of older major versions (subset 2.3), or null for none.</param>
    /// <returns>The map.</returns>
    /// <exception cref="MapFileException">The file is not a valid map; Problems lists why.</exception>
    /// <exception cref="IOException">The file could not be read (missing, locked...).</exception>
    /// <exception cref="UnauthorizedAccessException">The user has no permission to read the file.</exception>
    public static Task<MapDocument> LoadAsync(string filePath, MigrationChain? upgrades = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        return Task.Run(() => Load(filePath, upgrades));
    }

    /// <summary>
    /// Opens a map with its pictures: a one-file map (MapPackage), or
    /// a map file and the background image beside it, and its flags'
    /// pictures (format 1.20) and portraits (format 1.29). A missing image does not stop the map from
    /// opening: its bytes are then null (see MapWithImage.IsImageMissing);
    /// a missing flag or portrait is left out of MapWithImage.PictureBytes.
    /// </summary>
    /// <param name="filePath">The file to open.</param>
    /// <param name="upgrades">Upgrades files of older major versions (subset 2.3), or null for none.</param>
    /// <returns>The map and its image.</returns>
    /// <exception cref="MapFileException">The file is not a valid map; Problems lists why.</exception>
    /// <exception cref="IOException">The map file could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The user has no permission to read the file.</exception>
    public static Task<MapWithImage> LoadWithImageAsync(string filePath, MigrationChain? upgrades = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        return Task.Run(() =>
        {
            if (MapPackage.IsPackage(filePath))
            {
                return MapPackage.Read(filePath, upgrades);
            }

            MapDocument map = Load(filePath, upgrades);
            byte[]? image = BackgroundFiles.ReadBeside(map, filePath);
            return new MapWithImage(map, image, BackgroundFiles.ReadOthersBeside(map, filePath), PictureFiles.ReadBeside(map, filePath));
        });
    }

    // A one-file map renamed "Europe.zip" stays one file when it is saved. A
    // name ending in ".json" or ".gz" asks for a text map, whatever was there.
    private static bool IsRenamedPackage(string filePath)
    {
        return !filePath.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !IsCompressedName(filePath)
            && File.Exists(filePath) && MapPackage.IsPackage(filePath);
    }

    /// <summary>A map as the bytes of its text; the map is checked.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The bytes (UTF-8).</returns>
    /// <exception cref="MapFileException">The map is not consistent.</exception>
    internal static byte[] ToBytes(MapDocument map)
    {
        return Utf8WithoutMark.GetBytes(MapJsonWriter.Write(map));
    }

    private static void Save(MapDocument map, string filePath)
    {
        if (MapPackage.IsPackageName(filePath))
        {
            MapPackage.Write(new MapWithImage(map, null), filePath);
            return;
        }

        // The text is made (and the map checked) BEFORE the file is opened:
        // a map that fails the checks leaves the old file untouched.
        byte[] bytes = ToBytes(map);
        bool compress = IsCompressedName(filePath);
        SafeFileWriter.Write(filePath, stream =>
        {
            if (compress)
            {
                // leaveOpen: SafeFileWriter still needs the stream after this
                // (to push it to the disk). Disposing the GZipStream writes
                // the end of the compressed data.
                using GZipStream zip = new GZipStream(stream, CompressionLevel.Optimal, leaveOpen: true);
                zip.Write(bytes, 0, bytes.Length);
            }
            else
            {
                stream.Write(bytes, 0, bytes.Length);
            }
        });
    }

    private static MapDocument Load(string filePath, MigrationChain? upgrades)
    {
        if (MapPackage.IsPackage(filePath))
        {
            return MapPackage.Read(filePath, upgrades).Map;
        }

        byte[] bytes = File.ReadAllBytes(filePath);
        if (bytes.Length >= 2 && bytes[0] == 0x1F && bytes[1] == 0x8B)
        {
            bytes = Decompress(bytes);
        }

        return FromBytes(bytes, upgrades);
    }

    /// <summary>Reads a map from the bytes of its text.</summary>
    /// <param name="bytes">The bytes (UTF-8), not compressed.</param>
    /// <param name="upgrades">Upgrades files of older major versions, or null for none.</param>
    /// <returns>The map.</returns>
    /// <exception cref="MapFileException">The text is not a valid map.</exception>
    internal static MapDocument FromBytes(byte[] bytes, MigrationChain? upgrades)
    {
        string text;
        try
        {
            // Strict UTF-8: a file saved in another encoding by some old
            // editor is refused, instead of having its accented letters
            // silently replaced by "?" signs (which saving would make
            // permanent). A byte order mark at the start is skipped.
            text = StrictUtf8.GetString(bytes);
            if (text.Length > 0 && text[0] == '﻿')
            {
                text = text.Substring(1);
            }
        }
        catch (DecoderFallbackException)
        {
            throw new MapFileException(new[] { "The file is not UTF-8 text. Open it in a text editor and save it as \"UTF-8\"." });
        }

        return MapJsonReader.Read(text, upgrades ?? MigrationChain.WithoutUpgrades());
    }

    private static byte[] Decompress(byte[] compressed)
    {
        byte[] unpacked;
        try
        {
            using MemoryStream source = new MemoryStream(compressed);
            using GZipStream zip = new GZipStream(source, CompressionMode.Decompress);
            using MemoryStream result = new MemoryStream();
            zip.CopyTo(result);
            unpacked = result.ToArray();
        }
        catch (InvalidDataException)
        {
            unpacked = Array.Empty<byte>();
        }

        // A file cut short may unpack to nothing without an error; a file cut
        // later unpacks to text cut short, which the reader then refuses.
        if (unpacked.Length == 0)
        {
            throw new MapFileException(new[] { "The file looks compressed (gzip) but is damaged: it could not be unpacked." });
        }

        return unpacked;
    }
}
