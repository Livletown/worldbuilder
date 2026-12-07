// FlagFiles.cs
//
// WHAT: keeps the flag pictures of a map's states (format 1.20) as files
// BESIDE the map file, each under the name the map gives it, such as
// "flag-3f9a0c1d2e4b.svg" (StateFlag.NameFor, subset 1.9: "flag-" and 12
// letters of the picture's SHA-256 fingerprint).
//
// WHY BESIDE: the spec (decision 8c) handles flags like background images
// (BackgroundFiles.cs): the map file stays small plain text and each flag
// stays an ordinary picture anyone can open. The cost is the same: to share
// a map with its flags, the flag files must be sent with it.
//
// WHY THE NAME NEVER CHANGES AT SAVING (unlike a background image, which
// is named after the map): a flag's name comes from its content, so the
// same picture always has the same name, whichever map or folder it is
// saved in. A save therefore never writes one picture over another, and
// saving again only rewrites identical files. Two maps in one folder may
// share a flag file; that is harmless, because the same name always means
// the same picture. Known limit: files of flags the map no longer uses
// stay in the folder; they do no harm.
//
// WHY THE PICTURES ARE WRITTEN FIRST: if the app stops between the writes,
// the old map file still names pictures that exist, so a map never names a
// half-written picture (SafeFileWriter writes each file safely).

using System;
using System.Collections.Generic;
using System.IO;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Writes and reads flag pictures beside map files (see the file header).</summary>
public static class FlagFiles
{
    /// <summary>
    /// Writes beside the map file every flag picture whose bytes are known
    /// (a flag whose picture was not found when opening is left as it is).
    /// </summary>
    /// <param name="content">The map and its pictures' bytes.</param>
    /// <param name="mapFilePath">Where the map file will be saved.</param>
    /// <exception cref="IOException">A picture could not be written; the map is then not saved either.</exception>
    public static void WriteBeside(MapWithImage content, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        string folder = FolderOf(mapFilePath);
        foreach (KeyValuePair<string, byte[]> picture in content.FlagBytes)
        {
            // MapWithImage keeps only names of the map's flags, and a flag's
            // name is always a plain file name (StateFlag), so this path is
            // inside the map file's own folder.
            byte[] bytes = picture.Value;
            SafeFileWriter.Write(Path.Combine(folder, picture.Key), stream => stream.Write(bytes, 0, bytes.Length));
        }
    }

    /// <summary>Reads, from the map file's folder, the picture of every flag the map names.</summary>
    /// <param name="map">The map, just opened.</param>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <returns>Flag file name to the bytes read; a file that cannot be read is left out (the map opens without that picture).</returns>
    public static Dictionary<string, byte[]> ReadBeside(MapDocument map, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        Dictionary<string, byte[]> found = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        string folder = FolderOf(mapFilePath);
        foreach (StateFlag flag in map.Characters.Flags)
        {
            if (found.ContainsKey(flag.FileName))
            {
                continue;  // several states (or dates) may share one picture
            }

            byte[]? bytes = ReadOne(Path.Combine(folder, flag.FileName));
            if (bytes != null)
            {
                found[flag.FileName] = bytes;
            }
        }

        return found;
    }

    private static string FolderOf(string mapFilePath)
    {
        return Path.GetDirectoryName(Path.GetFullPath(mapFilePath)) ?? "";
    }

    private static byte[]? ReadOne(string path)
    {
        try
        {
            return File.ReadAllBytes(path);
        }
        catch (IOException)
        {
            return null;  // missing or locked: the map opens without this flag's picture
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
