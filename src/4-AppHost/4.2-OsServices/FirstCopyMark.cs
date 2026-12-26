// FirstCopyMark.cs (subset 4.2 OS services)
//
// WHAT: tells whether this is the only running copy of the app.
//
// WHY: with two maps open in two copies of the app, both would start their
// music and two pieces would be heard at once. Only the first copy starts
// music by itself; in the others, the play button still works.
//
// HOW: the first copy keeps a small file open and lets nobody else open it.
// The system frees it when the app ends, even after a crash.

using System;
using System.IO;

namespace Worldbuilder.AppHost.OsServices;

/// <summary>Held by the first running copy of the app (see the file header).</summary>
public sealed class FirstCopyMark : IDisposable
{
    private readonly FileStream? file;

    /// <summary>Tries to become the first copy.</summary>
    /// <param name="folder">The app's own folder; created if needed.</param>
    public FirstCopyMark(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "running.lock");
            file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            file = null;  // another copy holds it
        }
    }

    /// <summary>True when no other copy was running at the start of this one.</summary>
    public bool IsFirst
    {
        get { return file != null; }
    }

    /// <summary>Lets another copy be the first.</summary>
    public void Dispose()
    {
        file?.Dispose();
    }
}
