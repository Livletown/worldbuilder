// AppUpdates.cs (subset 4.4 Updates)
//
// WHAT: carries out what the window asks (IAppUpdates, subset 3.3): asks
// GitHub for the versions, downloads an installer, starts it.
//
// WHAT IS SENT: a request for a public list, with the name "Worldbuilder" as
// GitHub requires a name. Nothing about the user, the computer or the maps.
// GitHub answers 60 such requests per hour and internet address [established:
// https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api].

using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Worldbuilder.Presentation.Interface;

namespace Worldbuilder.AppHost.Updates;

/// <summary>New versions of the app, from GitHub (see the file header).</summary>
public sealed class AppUpdates : IAppUpdates, IDisposable
{
    // The newest versions come first; ten leave room for some that do not count.
    // A Mac asks for a hundred (the most GitHub gives at once): few versions have
    // a file for it, so the newest one may be far down the list.
    private static readonly string ListAddress = "https://api.github.com/repos/Livletown/worldbuilder/releases?per_page="
        + (OperatingSystem.IsMacOS() ? "100" : "10");
    private static readonly TimeSpan LongestQuestion = TimeSpan.FromSeconds(20);

    private readonly HttpClient web;
    private readonly string folder;
    private readonly string musicFolder;

    /// <summary>Prepares the connection; nothing is sent yet.</summary>
    /// <param name="folder">Where installers are downloaded.</param>
    /// <param name="musicFolder">The music folder of this copy of the app.</param>
    public AppUpdates(string folder, string musicFolder)
    {
        this.folder = folder;
        this.musicFolder = musicFolder;
        web = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };  // each task below has its own limit
        web.DefaultRequestHeaders.UserAgent.ParseAdd("Worldbuilder");
        if (!OtherCopiesOpen)  // another copy may be about to use what it downloaded
        {
            Tidy();
        }
    }

    /// <inheritdoc/>
    public bool OtherCopiesOpen
    {
        get
        {
            using Process mine = Process.GetCurrentProcess();
            int count = 0;
            foreach (Process process in Process.GetProcessesByName(mine.ProcessName))
            {
                // Another person logged in on the same computer has their own copy.
                count += process.SessionId == mine.SessionId ? 1 : 0;
                process.Dispose();
            }

            return count > 1;
        }
    }

    /// <inheritdoc/>
    public async Task<AppUpdate?> LookAsync(CancellationToken cancel)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(LongestQuestion);
        try
        {
            using HttpResponseMessage answer = await web.GetAsync(ListAddress, limit.Token);
            if (answer.StatusCode == HttpStatusCode.Forbidden || answer.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new HttpRequestException("GitHub was asked too often from this internet connection. Try again in an hour.");
            }

            answer.EnsureSuccessStatusCode();
            string json = await answer.Content.ReadAsStringAsync(limit.Token);
            return ReleaseList.FindUpdate(json, ThisCopy.Read(musicFolder));
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new HttpRequestException("GitHub did not answer. Is the computer connected to the internet?");
        }
    }

    /// <inheritdoc/>
    public Task<string> DownloadAsync(AppUpdateFile file, IProgress<double> progress, CancellationToken cancel)
    {
        // Task.Run: writing 200 MB must not slow down the window's thread.
        return Task.Run(() => CheckedDownload.SaveAsync(web, file, folder, progress, cancel), cancel);
    }

    /// <inheritdoc/>
    public void StartInstaller(string installer, string? mapToReopen)
    {
        // The full path: the reopened app does not start in the same folder as this one.
        string? map = mapToReopen == null ? null : Path.GetFullPath(mapToReopen);
        using Process? started = Process.Start(InstallerStart(installer, map));
        if (started == null)
        {
            throw new InvalidOperationException("Windows did not start it.");
        }
    }

    /// <summary>How the installer is started: no questions, only its progress window.</summary>
    /// <param name="installer">The installer's path.</param>
    /// <param name="mapToReopen">The map to open after the update, or null.</param>
    /// <returns>The program and its options. /SILENT and /NORESTART belong to Inno Setup
    /// (https://jrsoftware.org/ishelp/topic_setupcmdline.htm); /update and /map are read by Worldbuilder.iss.</returns>
    internal static ProcessStartInfo InstallerStart(string installer, string? mapToReopen)
    {
        // Not started inside the app's own folder: Windows protects the folder a program works in.
        ProcessStartInfo start = new ProcessStartInfo(installer) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(installer) };
        start.ArgumentList.Add("/SILENT");
        start.ArgumentList.Add("/NORESTART");
        start.ArgumentList.Add("/update=yes");
        if (mapToReopen != null)
        {
            start.ArgumentList.Add("/map=" + mapToReopen);
        }

        return start;
    }

    /// <summary>Closes the connection.</summary>
    public void Dispose()
    {
        web.Dispose();
    }

    // Deletes the installers of earlier updates (50 to 240 MB each).
    private void Tidy()
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        try
        {
            foreach (string file in Directory.GetFiles(folder, "Worldbuilder-*"))
            {
                File.Delete(file);
            }
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            // The installer that has just reopened the app may still be ending: the next start deletes it.
        }
    }
}
