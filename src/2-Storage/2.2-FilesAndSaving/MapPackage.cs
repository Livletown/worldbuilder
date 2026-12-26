// MapPackage.cs
//
// WHAT: the map as ONE file ending in ".worldmap" (0.65.0): an ordinary zip
// file with, inside,
//   map.json                      the same text as a ".map.json" file
//   background-3f9a0c1d2e4b.jpg   the background images, if any
//   flag-0b1c2d3e4f5a.svg         the flags, if any
//   portrait-1c2d3e4f5a6b.png     the portraits, if any
//   symbol-2d3e4f5a6b7c.png       the user's own symbols (Cartography), if any
//
// WHY: with pictures beside the map file, a friend who received only the map
// saw it without its flags and portraits. One file cannot be separated.
//
// WHY A ZIP: Windows, macOS and every programming language can open it, so
// the data can be read without this app (rename "Europe.worldmap" to
// "Europe.zip"). Word (.docx) and Krita (.kra) files are made this way too
// [established]. The text is still the documented one, so nothing else of
// the format changes, and older kinds of files are read as before.
//
// NOTHING IS LOST BY SAVING. The file is made anew at each save, so what the
// app could not use must be written back: a picture it refused, and parts of
// a newer version it does not know. They travel in MapWithImage.KeptParts.
//
// SAFETY: nothing is unpacked on the disk, only into memory, and never more
// bytes than a limit: a file made to harm ("zip bomb": tiny, but huge once
// unpacked) is refused. Every part is compared with its checksum: a damaged
// map is refused, a damaged picture is treated as missing.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FormatAndVersions;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Writes and reads one-file maps (see the file header).</summary>
public static class MapPackage
{
    /// <summary>The ending of a one-file map.</summary>
    public const string Extension = ".worldmap";

    /// <summary>The name of the map's text inside the file.</summary>
    public const string MapEntryName = "map.json";

    // Far above any real map (5,000 provinces: 9 MB) or picture.
    private const long MostPartBytes = 1_000_000_000;
    private const long MostBytes = 1_500_000_000;

    // How the names of the app's own pictures begin (NameOne, StateFlag, CharacterPortrait, OwnPicture).
    private static readonly string[] PictureStarts = { "background-", "flag-", "portrait-", "symbol-" };

    /// <summary>Says whether a file name asks for a one-file map (any letter case).</summary>
    /// <param name="filePath">The file's path or name.</param>
    /// <returns>True for "Europe.worldmap".</returns>
    public static bool IsPackageName(string filePath)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        return filePath.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Says whether a file is a zip, by its first bytes (the letters "PK", then 3 and 4), whatever its name.</summary>
    /// <param name="filePath">The file.</param>
    /// <returns>True for a one-file map (or any other zip).</returns>
    /// <exception cref="IOException">The file could not be read.</exception>
    public static bool IsPackage(string filePath)
    {
        using FileStream stream = File.OpenRead(filePath);
        byte[] start = new byte[4];
        int read = stream.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        return read == 4 && start[0] == 'P' && start[1] == 'K' && start[2] == 3 && start[3] == 4;
    }

    /// <summary>Writes a map and all its pictures into one file, safely (SafeFileWriter).</summary>
    /// <param name="content">The map and its pictures' bytes. A picture whose bytes are unknown stays named, without its part.</param>
    /// <param name="filePath">The file to create or replace.</param>
    /// <exception cref="MapFileException">The map is not consistent; nothing is written.</exception>
    /// <exception cref="IOException">The file could not be written, or would be too large to be opened again; the old one is unchanged.</exception>
    public static void Write(MapWithImage content, string filePath)
    {
        ArgumentNullException.ThrowIfNull(content);
        Dictionary<string, byte[]> pictures = new Dictionary<string, byte[]>(content.PictureBytes, StringComparer.Ordinal);
        MapDocument map = NameBackgrounds(content, pictures);

        AddKeptParts(map, content.KeptParts, pictures);

        // Made, and so checked, before the file is touched.
        byte[] text = MapFileStore.ToBytes(map);
        CheckSize(text, pictures);
        SafeFileWriter.Write(filePath, stream =>
        {
            // leaveOpen: SafeFileWriter still has to push the file to the disk.
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
            AddPart(zip, MapEntryName, text);
            foreach (KeyValuePair<string, byte[]> picture in pictures)
            {
                AddPart(zip, picture.Key, picture.Value);
            }
        });
    }

    /// <summary>Reads a one-file map and its pictures.</summary>
    /// <param name="filePath">The file.</param>
    /// <param name="upgrades">Upgrades files of older major versions (subset 2.3), or null for none.</param>
    /// <returns>The map and its pictures; one that is missing or damaged is left out, as with separate files.</returns>
    /// <exception cref="MapFileException">The file is damaged, or holds no valid map.</exception>
    /// <exception cref="IOException">The file could not be read.</exception>
    public static MapWithImage Read(string filePath, MigrationChain? upgrades)
    {
        try
        {
            using ZipArchive zip = ZipFile.OpenRead(filePath);
            Dictionary<string, byte[]> parts = ReadParts(zip);
            if (!parts.Remove(MapEntryName, out byte[]? text))
            {
                throw new MapFileException(new[] { zip.GetEntry(MapEntryName) == null
                    ? "This file holds no map: there is no \"" + MapEntryName + "\" directly inside it (not in a folder)."
                    : "The file is damaged: the map inside it changed since it was saved." });
            }

            MapDocument map = MapFileStore.FromBytes(text, upgrades);
            List<byte[]?> others = new List<byte[]?>();
            foreach (BackgroundImage image in map.OtherBackgrounds)
            {
                others.Add(parts.GetValueOrDefault(image.FileName));
            }

            // MapWithImage picks the flags and portraits the map names; a huge one is not shown.
            Dictionary<string, byte[]> small = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, byte[]> part in parts)
            {
                if (part.Value.Length <= StateFlag.MostBytes)
                {
                    small.Add(part.Key, part.Value);
                }
            }

            byte[]? shown = map.Background == null ? null : parts.GetValueOrDefault(map.Background.FileName);
            return new MapWithImage(map, shown, others, small) { KeptParts = parts };
        }
        catch (InvalidDataException)
        {
            // Thrown by .NET for a zip cut short, or whose list of parts is damaged.
            throw new MapFileException(new[] { "The file is damaged: it could not be unpacked." });
        }
    }

    // Names each background image after its content, and puts its bytes with the other pictures.
    private static MapDocument NameBackgrounds(MapWithImage content, Dictionary<string, byte[]> pictures)
    {
        MapDocument map = content.Map;
        if (map.Background == null)
        {
            return map;
        }

        BackgroundImage shown = NameOne(map.Background, content.ImageBytes, pictures);
        List<BackgroundImage> others = new List<BackgroundImage>();
        for (int i = 0; i < map.OtherBackgrounds.Count; i++)
        {
            others.Add(NameOne(map.OtherBackgrounds[i], content.OtherImageBytes[i], pictures));
        }

        return map.WithBackground(shown, others);
    }

    private static BackgroundImage NameOne(BackgroundImage image, byte[]? bytes, Dictionary<string, byte[]> pictures)
    {
        if (bytes == null)
        {
            return image;  // its file was not found: the name is all that is left
        }

        string name = "background-" + BackgroundFiles.ContentTag(bytes) + Path.GetExtension(image.FileName);
        pictures[name] = bytes;
        return new BackgroundImage(name, image.Area, image.AngleDegrees);
    }

    // Adds what the app could not use when it opened the file, so that saving does not erase it.
    private static void AddKeptParts(MapDocument map, IReadOnlyDictionary<string, byte[]> kept, Dictionary<string, byte[]> pictures)
    {
        HashSet<string> named = new HashSet<string>(map.PictureFileNames(), StringComparer.Ordinal);
        foreach (BackgroundImage image in map.OtherBackgrounds)
        {
            named.Add(image.FileName);
        }

        if (map.Background != null)
        {
            named.Add(map.Background.FileName);
        }

        foreach (KeyValuePair<string, byte[]> part in kept)
        {
            // One of the app's own pictures that the map no longer names was removed by the user.
            if (named.Contains(part.Key) || !IsOwnPicture(part.Key))
            {
                pictures.TryAdd(part.Key, part.Value);
            }
        }
    }

    private static bool IsOwnPicture(string name)
    {
        foreach (string start in PictureStarts)
        {
            if (name.StartsWith(start, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    // Never write a file that Read would refuse.
    private static void CheckSize(byte[] text, Dictionary<string, byte[]> pictures)
    {
        long total = text.Length;
        foreach (byte[] picture in pictures.Values)
        {
            total += picture.Length;
        }

        if (total > MostBytes)
        {
            throw new IOException("The map and its pictures are larger than 1.5 GB together, too much for one file. Remove a background image, or choose a text map in \"Save as\".");
        }
    }

    private static void AddPart(ZipArchive zip, string name, byte[] bytes)
    {
        // PNG and JPEG pictures are compressed already: trying again costs time for nothing.
        bool isText = name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".svg", StringComparison.OrdinalIgnoreCase);
        ZipArchiveEntry part = zip.CreateEntry(name, isText ? CompressionLevel.Optimal : CompressionLevel.NoCompression);
        using Stream stream = part.Open();
        stream.Write(bytes, 0, bytes.Length);
    }

    // Every part by name, except the damaged ones and those inside folders (this app makes none).
    private static Dictionary<string, byte[]> ReadParts(ZipArchive zip)
    {
        Dictionary<string, byte[]> parts = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        long room = MostBytes;
        foreach (ZipArchiveEntry part in zip.Entries)
        {
            if (part.FullName.Contains('/') || part.FullName.Contains('\\') || parts.ContainsKey(part.FullName))
            {
                continue;
            }

            byte[]? bytes = ReadPart(part, Math.Min(room, MostPartBytes));
            if (bytes != null)
            {
                room -= bytes.Length;
                parts.Add(part.FullName, bytes);
            }
        }

        return parts;
    }

    // The bytes of one part, or null when it is damaged. The size written in
    // the file is not trusted: what is really unpacked is counted.
    private static byte[]? ReadPart(ZipArchiveEntry part, long mostBytes)
    {
        try
        {
            using Stream source = part.Open();
            using MemoryStream result = new MemoryStream();
            byte[] piece = new byte[81920];
            int read = source.Read(piece, 0, piece.Length);
            while (read > 0)
            {
                if (result.Length + read > mostBytes)
                {
                    throw new MapFileException(new[] { "The file holds more than 1.5 GB once unpacked: too much to be opened." });
                }

                result.Write(piece, 0, read);
                read = source.Read(piece, 0, piece.Length);
            }

            byte[] bytes = result.ToArray();
            return bytes.Length == part.Length && Checksum.Of(bytes) == part.Crc32 ? bytes : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }
}
