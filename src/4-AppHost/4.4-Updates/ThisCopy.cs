// ThisCopy.cs (subset 4.4 Updates)
//
// WHAT: what must be known of the running copy of the app to choose its
// update: its version, whether the installer put it there, and the number
// of the music library beside it.
//
// WHY THE MUSIC: it is three quarters of the installer's size and seldom
// changes. A copy that already has the same music takes the light update.

using System;
using System.IO;
using System.Reflection;

namespace Worldbuilder.AppHost.Updates;

/// <summary>The kinds of copies, which are not updated in the same way.</summary>
public enum CopyKind
{
    /// <summary>Put on Windows by the installer: it can be updated by it.</summary>
    WindowsInstalled,

    /// <summary>On Windows, unzipped by hand, or built from the code: only told of new versions.</summary>
    WindowsPortable,

    /// <summary>On a Mac: only told of new versions.</summary>
    Mac,
}

/// <summary>The running copy of the app (see the file header).</summary>
/// <param name="Version">Its version, for example 0.96.0.</param>
/// <param name="Kind">How it came on this computer.</param>
/// <param name="MusicNumber">The number of its music library, or null when it is not known.</param>
public sealed record ThisCopy(Version Version, CopyKind Kind, string? MusicNumber)
{
    /// <summary>The file with the number of the music library, inside the music folder.</summary>
    public const string MusicNumberFile = "library-number.txt";

    // The program that Inno Setup puts beside the app to remove it. A
    // portable copy has none.
    private const string Uninstaller = "unins000.exe";

    /// <summary>Describes the copy that is running.</summary>
    /// <param name="musicFolder">Its music folder (AppFolders.Music() in 4.2).</param>
    /// <returns>The description.</returns>
    public static ThisCopy Read(string musicFolder)
    {
        CopyKind kind = !OperatingSystem.IsWindows() ? CopyKind.Mac
            : File.Exists(Path.Combine(AppContext.BaseDirectory, Uninstaller)) ? CopyKind.WindowsInstalled
            : CopyKind.WindowsPortable;

        // <Version> of Directory.Build.props, with a fourth number that is always 0.
        Version full = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
        return new ThisCopy(new Version(full.Major, full.Minor, Math.Max(0, full.Build)), kind, ReadMusicNumber(musicFolder));
    }

    private static string? ReadMusicNumber(string musicFolder)
    {
        try
        {
            return File.ReadAllText(Path.Combine(musicFolder, MusicNumberFile)).Trim();
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return null;  // the whole installer is then used, with the music
        }
    }
}
