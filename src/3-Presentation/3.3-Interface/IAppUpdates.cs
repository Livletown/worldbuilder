// IAppUpdates.cs (subset 3.3 Interface)
//
// WHAT: what the window asks for to update the app: is there a newer
// version, download it, install it. The answers come from the app host
// (subset 4.4 Updates), which knows GitHub and the installer.
//
// WHY AN INTERFACE: windows and buttons (set 3) must not know how the
// internet or an installer works, and tests can pretend there is a new version.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A version of the app newer than the one running.</summary>
/// <param name="Version">Its number, for example "0.96.0".</param>
/// <param name="PageAddress">The web page of this version, for people who download it by hand.</param>
/// <param name="File">The file that updates this copy of the app; null when this copy cannot replace itself (portable copy, Mac).</param>
/// <param name="News">What changed since the running version, the newest version first; empty when it is not known.</param>
public sealed record AppUpdate(string Version, string PageAddress, AppUpdateFile? File, IReadOnlyList<VersionNews> News);

/// <summary>What one version changed.</summary>
/// <param name="Version">Its number, for example "0.98.0".</param>
/// <param name="Changes">One sentence for each change.</param>
public sealed record VersionNews(string Version, IReadOnlyList<string> Changes);

/// <summary>The installer of a new version, on GitHub.</summary>
/// <param name="Name">The file's name.</param>
/// <param name="Address">Where to download it.</param>
/// <param name="Size">Its size in bytes.</param>
/// <param name="Sha256">Its SHA-256 fingerprint: 64 hexadecimal digits that change if a single byte of the file does.</param>
public sealed record AppUpdateFile(string Name, string Address, long Size, string Sha256);

/// <summary>Finds, downloads and installs new versions of the app (see the file header).</summary>
public interface IAppUpdates
{
    /// <summary>True while another window (another running copy) of the app is open: the installer could not replace the program.</summary>
    bool OtherCopiesOpen { get; }

    /// <summary>Asks whether there is a newer version.</summary>
    /// <param name="cancel">Stops waiting.</param>
    /// <returns>The newest version, or null when the running one is the newest.</returns>
    /// <exception cref="Exception">When the answer could not be had (no internet, for example); the message says why.</exception>
    Task<AppUpdate?> LookAsync(CancellationToken cancel);

    /// <summary>Downloads an installer and checks that it is exactly the published file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="progress">Told how much is done, from 0 to 1.</param>
    /// <param name="cancel">Stops the download.</param>
    /// <returns>The path of the file on this computer.</returns>
    /// <exception cref="Exception">When it could not be downloaded, or is not the published file; the message says why.</exception>
    Task<string> DownloadAsync(AppUpdateFile file, IProgress<double> progress, CancellationToken cancel);

    /// <summary>Starts a downloaded installer. It waits until the app is closed, replaces it, and opens it again.</summary>
    /// <param name="installer">What DownloadAsync returned.</param>
    /// <param name="mapToReopen">The map file to open afterwards, or null.</param>
    /// <exception cref="Exception">When it could not be started; the message says why. The app must then stay open.</exception>
    void StartInstaller(string installer, string? mapToReopen);
}
