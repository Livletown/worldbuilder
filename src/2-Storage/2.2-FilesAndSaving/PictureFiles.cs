// PictureFiles.cs
//
// WHAT: keeps the flag pictures of a map's states (format 1.20) and the
// portraits of its characters (format 1.29) as files BESIDE the map file,
// each under the name the map gives it, such as "flag-3f9a0c1d2e4b.svg" or
// "portrait-0b1c2d3e4f5a.png" (StateFlag.NameFor and
// CharacterPortrait.NameFor, subset 1.9: the kind and 12 letters of the
// picture's SHA-256 fingerprint). Both kinds follow the same rules, and so do
// the user's own symbols on the Cartography layer (format 1.32,
// "symbol-...", OwnPicture.NameFor, subset 1.14).
//
// WHY BESIDE: the spec (decision 8c) handles flags like background images
// (BackgroundFiles.cs): the map file stays small plain text and each picture
// stays an ordinary picture anyone can open. The cost is the same: to share
// a map with its pictures, their files must be sent with it.
//
// WHY THE NAME NEVER CHANGES AT SAVING (unlike a background image, which
// is named after the map): a picture's name comes from its content, so the
// same picture always has the same name, whichever map or folder it is
// saved in. A save therefore never writes one picture over another, and
// saving again only rewrites identical files. Two maps in one folder may
// share a picture file; that is harmless, because the same name always means
// the same picture. A file already there with the same bytes is not written
// again. A file already there with OTHER bytes is never replaced:
//   - under a name made by the app, the user changed the picture outside
//     the app (cropped a portrait, say): their file stays, the map is saved,
//     and the changed picture is shown when the map is opened again;
//   - under any other name (a map edited by hand), it may be a picture that
//     has nothing to do with the map: the save is refused.
// Only the app's own autosave folder is different (replaceOthers): it must
// hold what the app shows, and nothing there belongs to the user.
// Known limit: files of pictures the map no longer uses stay in
// the user's folder; they do no harm (the autosave folder is cleaned up,
// DeleteUnused).
//
// LETTER CASE: names are compared exactly, but Windows and macOS treat
// "Flag-A.svg" and "flag-a.svg" as one file. Names the app makes are always
// lowercase, so this matters only for names typed into a file by hand.
//
// WHY THE PICTURES ARE WRITTEN FIRST: if the app stops between the writes,
// the old map file still names pictures that exist, so a map never names a
// half-written picture (SafeFileWriter writes each file safely).

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Writes and reads flag pictures and portraits beside map files (see the file header).</summary>
public static class PictureFiles
{
    // A picture's file name as the app makes it (StateFlag.NameFor, CharacterPortrait.NameFor, OwnPicture.NameFor).
    private static readonly Regex AppMadeName = new Regex(@"(?:flag|portrait|symbol)-[0-9a-f]{12}\.(?:svg|png|jpg|jpeg)", RegexOptions.CultureInvariant);

    /// <summary>
    /// Writes beside the map file every flag, portrait and own symbol whose bytes are known
    /// (one whose picture was not found when opening is left as it is).
    /// </summary>
    /// <param name="content">The map and its pictures' bytes.</param>
    /// <param name="mapFilePath">Where the map file will be saved.</param>
    /// <param name="replaceOthers">True only for the app's own private folder (autosaves): a different picture there is replaced.</param>
    /// <exception cref="IOException">A picture could not be written; the map is then not saved either.</exception>
    public static void WriteBeside(MapWithImage content, string mapFilePath, bool replaceOthers = false)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        string folder = FolderOf(mapFilePath);
        foreach (KeyValuePair<string, byte[]> picture in content.PictureBytes)
        {
            // MapWithImage keeps only names of the map's flags and portraits, and
            // such a name is always a plain file name (StateFlag, Character), so this path is
            // inside the map file's own folder.
            string path = Path.Combine(folder, picture.Key);
            byte[] bytes = picture.Value;
            if (File.Exists(path) && !replaceOthers)
            {
                if (SameBytes(path, bytes))
                {
                    continue;  // already there: saving again writes nothing
                }

                if (IsAppMade(picture.Key))
                {
                    continue;  // the user changed this picture outside the app: their file stays (see the file header)
                }

                // Only possible with a name not made by the app (a map edited
                // by hand): never replace someone's own picture.
                throw new IOException("A different file named \"" + picture.Key + "\" is already in this folder; the map was not saved"
                    + " there, so that file stays as it is. Save the map in another folder.");
            }

            SafeFileWriter.Write(path, stream => stream.Write(bytes, 0, bytes.Length));
        }
    }

    /// <summary>
    /// Deletes, in a folder of maps (the autosave folder), the flags
    /// and portraits named like the app names them (such as "flag-" and 12 letters) that no map
    /// file of the folder names any more, once they are older than a given age
    /// (so a picture another running app has just written, before its map,
    /// is never deleted).
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="olderThan">How old an unused picture must be to be deleted.</param>
    public static void DeleteUnused(string folder, TimeSpan olderThan)
    {
        ArgumentNullException.ThrowIfNull(folder);
        HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
        foreach (string mapPath in Directory.GetFiles(folder, "*.map.json"))
        {
            string? text = ReadText(mapPath);
            if (text == null)
            {
                return;  // a map that cannot be read now: delete nothing, try again later
            }

            foreach (Match name in AppMadeName.Matches(text))
            {
                used.Add(name.Value);
            }
        }

        List<string> pictures = new List<string>(Directory.GetFiles(folder, "flag-*"));
        pictures.AddRange(Directory.GetFiles(folder, "portrait-*"));
        pictures.AddRange(Directory.GetFiles(folder, "symbol-*"));
        foreach (string path in pictures)
        {
            string name = Path.GetFileName(path);
            if (IsAppMade(name) && !used.Contains(name) && DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > olderThan)
            {
                try
                {
                    File.Delete(path);
                }
                catch (IOException)
                {
                    // In use: left for the next time.
                }
                catch (UnauthorizedAccessException)
                {
                    // Same as above.
                }
            }
        }
    }

    // True for a whole name as the app makes it, such as "flag-3f9a0c1d2e4b.svg".
    private static bool IsAppMade(string name)
    {
        return AppMadeName.Match(name).Value == name;
    }

    // True when the file holds exactly these bytes.
    private static bool SameBytes(string path, byte[] bytes)
    {
        byte[]? there = ReadOne(path);
        return there != null && there.AsSpan().SequenceEqual(bytes);
    }

    private static string? ReadText(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Reads, from the map file's folder, the picture of every flag, portrait and own symbol the map names.</summary>
    /// <param name="map">The map, just opened.</param>
    /// <param name="mapFilePath">The map file's path.</param>
    /// <returns>File name to the bytes read; a file that cannot be read is left out (the map opens without that picture).</returns>
    public static Dictionary<string, byte[]> ReadBeside(MapDocument map, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        Dictionary<string, byte[]> found = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        string folder = FolderOf(mapFilePath);
        foreach (string name in map.PictureFileNames())
        {
            byte[]? bytes = ReadOne(Path.Combine(folder, name));
            if (bytes != null)
            {
                found[name] = bytes;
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
            // Flags and portraits are small pictures (the same limit for both): a huge file is not read at all.
            if (new FileInfo(path).Length > StateFlag.MostBytes)
            {
                return null;
            }

            return File.ReadAllBytes(path);
        }
        catch (IOException)
        {
            return null;  // missing or locked: the map opens without this picture
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
