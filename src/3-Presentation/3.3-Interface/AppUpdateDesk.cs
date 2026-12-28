// AppUpdateDesk.cs (subset 3.3 Interface)
//
// WHAT: where the app is in the story of an update: nothing known, looking,
// up to date, new version found, downloading, ready to install, or a
// problem. The button in the menu bar and the Updates window both show it.
//
// WHY APART FROM THE WINDOW: the steps and their rules can be tested
// without a window, and the button knows them while the window is closed.

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The steps of an update.</summary>
public enum UpdateStep
{
    /// <summary>Nobody has asked yet.</summary>
    NotAsked,

    /// <summary>Waiting for GitHub's answer.</summary>
    Looking,

    /// <summary>The running version is the newest.</summary>
    UpToDate,

    /// <summary>There is a newer version.</summary>
    Found,

    /// <summary>The new version is being downloaded.</summary>
    Downloading,

    /// <summary>The new version is on this computer, not installed yet.</summary>
    Ready,
}

/// <summary>Follows one update from the question to the installer (see the file header).</summary>
public sealed class AppUpdateDesk
{
    private readonly IAppUpdates updates;
    private CancellationTokenSource? download;

    /// <summary>Creates a desk where nothing was asked yet.</summary>
    /// <param name="updates">Finds, downloads and installs.</param>
    public AppUpdateDesk(IAppUpdates updates)
    {
        ArgumentNullException.ThrowIfNull(updates);
        this.updates = updates;
    }

    /// <summary>Raised after every change of what is below.</summary>
    public event EventHandler? Changed;

    /// <summary>Where the update is.</summary>
    public UpdateStep Step { get; private set; } = UpdateStep.NotAsked;

    /// <summary>The newer version, once found.</summary>
    public AppUpdate? Update { get; private set; }

    /// <summary>How much is downloaded, from 0 to 1.</summary>
    public double Progress { get; private set; }

    /// <summary>What went wrong last, in words, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>The downloaded installer, or null.</summary>
    public string? Installer { get; private set; }

    /// <summary>Asks for the newest version. Does nothing while a question or a download is under way, or when one is ready.</summary>
    /// <returns>A task that ends with the answer; problems are in <see cref="Problem"/>.</returns>
    public async Task LookAsync()
    {
        if (Step == UpdateStep.Looking || Step == UpdateStep.Downloading || Step == UpdateStep.Ready)
        {
            return;
        }

        Show(UpdateStep.Looking, null);
        try
        {
            Update = await updates.LookAsync(CancellationToken.None);
            Show(Update == null ? UpdateStep.UpToDate : UpdateStep.Found, null);
        }
        catch (Exception problem) when (problem is not OutOfMemoryException)
        {
            Update = null;
            Show(UpdateStep.NotAsked, "Could not look for a new version. " + problem.Message);
        }
    }

    /// <summary>Downloads the version found. When it ends well, <see cref="Step"/> is Ready.</summary>
    /// <returns>A task that ends with the download; problems are in <see cref="Problem"/>.</returns>
    public async Task DownloadAsync()
    {
        if (Step != UpdateStep.Found || Update?.File == null)
        {
            return;
        }

        using CancellationTokenSource stop = new CancellationTokenSource();
        download = stop;
        Progress = 0;
        Show(UpdateStep.Downloading, null);

        // Progress<T> brings each report back to the window's thread. The last
        // ones may arrive after the end: ShowProgress then ignores them.
        Progress<double> progress = new Progress<double>(ShowProgress);
        try
        {
            string file = await updates.DownloadAsync(Update.File, progress, stop.Token);
            stop.Token.ThrowIfCancellationRequested();  // stopped just after the last byte: the user's choice still counts
            Installer = file;
            Show(UpdateStep.Ready, null);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            Show(UpdateStep.Found, null);  // the user's choice, not a problem
        }
        catch (Exception problem) when (problem is not OutOfMemoryException)
        {
            Show(UpdateStep.Found, "The download failed. " + problem.Message);
        }
        finally
        {
            download = null;
        }
    }

    /// <summary>Stops the download under way, if any.</summary>
    public void CancelDownload()
    {
        download?.Cancel();
    }

    /// <summary>Says whether the installer may start now; if not, <see cref="Problem"/> says what to do first.</summary>
    /// <returns>True when a downloaded installer may start.</returns>
    public bool MayInstall()
    {
        if (Step != UpdateStep.Ready)
        {
            return false;
        }

        if (updates.OtherCopiesOpen)
        {
            Show(UpdateStep.Ready, "Worldbuilder is open more than once. Close its other windows, then click Install.");
            return false;
        }

        return true;
    }

    /// <summary>Starts the downloaded installer; the app must then close at once.</summary>
    /// <param name="mapToReopen">The map file to open after the update, or null.</param>
    /// <returns>True when started; false with a <see cref="Problem"/> when not.</returns>
    public bool StartInstaller(string? mapToReopen)
    {
        if (Installer == null)
        {
            return false;
        }

        try
        {
            updates.StartInstaller(Installer, mapToReopen);
            return true;
        }
        catch (Exception problem) when (problem is not OutOfMemoryException)
        {
            // The file may be gone or blocked: a new download is the way out.
            Installer = null;
            Show(UpdateStep.Found, "The installer could not start. " + problem.Message);
            return false;
        }
    }

    private void ShowProgress(double done)
    {
        if (Step == UpdateStep.Downloading)
        {
            Progress = done;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Show(UpdateStep step, string? problem)
    {
        Step = step;
        Problem = problem;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
