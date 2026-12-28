// PretendUpdates.cs
//
// WHAT: an IAppUpdates without internet or installer, for testing the
// window's rules. The real one is tested in AppHost.Tests.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Worldbuilder.Presentation.Interface;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>New versions in memory (see the file header).</summary>
public sealed class PretendUpdates : IAppUpdates
{
    /// <summary>A version that this copy can install.</summary>
    public static readonly AppUpdate Newer = new AppUpdate("0.999.0", "https://github.com/Livletown/worldbuilder/releases/tag/v0.999.0",
        new AppUpdateFile("Worldbuilder-0.999.0-Windows-Update-Music1.exe", "https://example.org/a.exe", 57671680, new string('a', 64)),
        new[]
        {
            new VersionNews("0.999.0", new[] { "Rivers can be given a width at each of their points", "Dates can be dragged along the timeline" }),
            new VersionNews("0.998.0", new[] { "Maps with more than ten thousand provinces open twice as fast" }),
        });

    /// <summary>What LookAsync answers.</summary>
    public AppUpdate? Answer { get; set; } = Newer;

    /// <summary>When true, nothing answers.</summary>
    public bool Offline { get; set; }

    /// <summary>When set, a download waits for this.</summary>
    public TaskCompletionSource? SlowDownload { get; set; }

    /// <summary>When true, a slow download ends well even after being stopped (stopped just too late).</summary>
    public bool IgnoresCancel { get; set; }

    /// <summary>When true, the installer cannot start.</summary>
    public bool Blocked { get; set; }

    /// <summary>How many times LookAsync was asked.</summary>
    public int Asked { get; private set; }

    /// <summary>The map given to each installer started.</summary>
    public List<string?> Started { get; } = new List<string?>();

    /// <inheritdoc/>
    public bool OtherCopiesOpen { get; set; }

    /// <inheritdoc/>
    public Task<AppUpdate?> LookAsync(CancellationToken cancel)
    {
        Asked++;
        return Offline ? throw new HttpRequestException("No internet.") : Task.FromResult(Answer);
    }

    /// <inheritdoc/>
    public async Task<string> DownloadAsync(AppUpdateFile file, IProgress<double> progress, CancellationToken cancel)
    {
        if (Offline)
        {
            throw new HttpRequestException("No internet.");
        }

        if (SlowDownload != null)
        {
            await SlowDownload.Task.WaitAsync(IgnoresCancel ? CancellationToken.None : cancel);
        }

        return "/downloads/" + file.Name;
    }

    /// <inheritdoc/>
    public void StartInstaller(string installer, string? mapToReopen)
    {
        if (Blocked)
        {
            throw new InvalidOperationException("Blocked by the antivirus.");
        }

        Started.Add(mapToReopen);
    }
}
