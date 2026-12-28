// AppFolders.cs (subset 4.2 OS services)
//
// WHAT: where the app keeps its own private files on this computer.
//
// WHY HERE: Windows and macOS put such files in different places; this is
// the one file that knows them.
//   Windows: C:\Users\<name>\AppData\Local\Worldbuilder
//   macOS:   /Users/<name>/Library/Application Support/Worldbuilder
// (.NET's "LocalApplicationData" gives these two folders [established for
// .NET 8 and later on macOS].)

using System;
using System.IO;

namespace Worldbuilder.AppHost.OsServices;

/// <summary>The app's private folders on this computer.</summary>
public static class AppFolders
{
    /// <summary>The app's own folder (created when first used, by whoever writes in it).</summary>
    /// <returns>For example "C:\Users\YourName\AppData\Local\Worldbuilder".</returns>
    public static string AppData()
    {
        string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(root))
        {
            // Very unusual (no user profile): fall back to the temporary folder.
            root = Path.GetTempPath();
        }

        return Path.Combine(root, "Worldbuilder");
    }

    /// <summary>Where autosaved copies of maps are kept for crash recovery.</summary>
    /// <returns>The "Recovery" folder inside AppData().</returns>
    public static string Recovery()
    {
        return Path.Combine(AppData(), "Recovery");
    }

    /// <summary>Where new versions of the app are downloaded before they are installed.</summary>
    /// <returns>The "Updates" folder inside AppData().</returns>
    public static string Updates()
    {
        return Path.Combine(AppData(), "Updates");
    }

    /// <summary>Where the music that comes with the app is.</summary>
    /// <returns>
    /// The "music" folder beside the program (put there by the build:
    /// Worldbuilder.AppHost.csproj). In the macOS app, the folder
    /// "Contents/Resources/music": Apple wants only programs in
    /// "Contents/MacOS", so packaging/macos/make-macos.sh moves it.
    /// </returns>
    public static string Music()
    {
        string program = AppContext.BaseDirectory;
        string inMacApp = Path.GetFullPath(Path.Combine(program, "..", "Resources", "music"));
        return Directory.Exists(inMacApp) ? inMacApp : Path.Combine(program, "music");
    }
}
