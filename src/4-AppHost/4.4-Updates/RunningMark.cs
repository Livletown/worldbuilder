// RunningMark.cs (subset 4.4 Updates)
//
// WHAT: a "mutex": a name that Windows keeps as long as a program holds it.
// Every running copy of the app holds it, and the installer
// (packaging/windows/Worldbuilder.iss, AppMutex) looks for it.
//
// WHY: Windows does not let anyone replace a running program. The installer
// must know when the app is closed, whatever closed it: Windows frees the
// name even after a crash.

using System;
using System.Threading;

namespace Worldbuilder.AppHost.Updates;

/// <summary>Held while the app runs (see the file header).</summary>
public sealed class RunningMark : IDisposable
{
    /// <summary>The name; the same is written in Worldbuilder.iss (a test compares them).</summary>
    public const string Name = "WorldbuilderIsRunning";

    private readonly Mutex? mark;

    /// <summary>Takes the mark. Several copies of the app can hold it together.</summary>
    public RunningMark()
    {
        // Only Windows has the installer that looks for it.
        if (OperatingSystem.IsWindows())
        {
            mark = new Mutex(false, Name);
        }
    }

    /// <summary>Gives the mark back.</summary>
    public void Dispose()
    {
        mark?.Dispose();
    }
}
