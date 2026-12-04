// SafeFileWriter.cs
//
// WHAT: writes a file so that a crash, a full disk or a power cut during the
// write can never leave a half-written, broken file in its place.
//
// HOW (a standard technique, used by most editors and databases):
//   1. Write everything into a temporary file next to the real one
//      ("map.json.saving").
//   2. Ask the operating system to push it to the disk itself (Flush(true)),
//      not only into its memory cache.
//   3. Replace the real file with the temporary one in a single rename. On
//      macOS a rename is atomic (all or nothing; established). On Windows the
//      replacing rename (MoveFileEx) is all-or-nothing in practice on local
//      NTFS disks, without a formal guarantee (contested).
// If anything fails before step 3, the old file is untouched and the
// temporary file is deleted.
//
// The temporary file sits in the SAME folder as the real one because a
// rename can only be instant within one disk.

using System;
using System.IO;

namespace FantasyMap.Storage.FilesAndSaving;

/// <summary>Writes files safely (temporary file, then swap).</summary>
public static class SafeFileWriter
{
    /// <summary>Added to the file name for the temporary file: "map.json" becomes "map.json.saving".</summary>
    public const string TemporarySuffix = ".saving";

    /// <summary>
    /// Writes a file safely. Example:
    /// <c>SafeFileWriter.Write("map.json", stream => stream.Write(bytes));</c>.
    /// </summary>
    /// <param name="filePath">The file to create or replace.</param>
    /// <param name="writeContent">Writes the whole content into the stream it is given.</param>
    /// <exception cref="IOException">The disk could not be written; the old file (if any) is unchanged.</exception>
    public static void Write(string filePath, Action<Stream> writeContent)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(writeContent);

        string fullPath = Path.GetFullPath(filePath);
        string temporaryPath = fullPath + TemporarySuffix;
        try
        {
            // FileMode.Create also overwrites a temporary file left by an
            // earlier crash. FileShare.None: nobody else may touch it meanwhile.
            using (FileStream stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                writeContent(stream);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        catch
        {
            // Clean up, then let the caller see the original error ("throw;"
            // keeps it unchanged).
            DeleteIfPresent(temporaryPath);
            throw;
        }
    }

    private static void DeleteIfPresent(string path)
    {
        try
        {
            File.Delete(path); // does nothing if the file does not exist
        }
        catch (IOException)
        {
            // Cleaning up is a courtesy: the original error matters more.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }
}
