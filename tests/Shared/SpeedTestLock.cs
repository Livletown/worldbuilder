// SpeedTestLock.cs (shared by the Model and Presentation test projects)
//
// WHAT: a lock that lets only one speed test run at a time on the computer,
// even across the test projects.
//
// WHY: "dotnet test" runs the test projects at the same time. On GitHub's
// small macOS machines, the renderer's speed test (Presentation) then took
// processor time from the model's speed tests, and a 5-second limit failed
// by 28 ms (step 3, first CI run). Speed tests measure time, so they must
// not share the processor with each other. A "named mutex" is a lock the
// operating system shares between programs (Windows and macOS both have one).
// Heavy tests that are not speed tests (the terrain style tests of step 5,
// which generate hundreds of lines) take the same lock, so they never run
// beside a speed test either.

using System;
using System.Threading;

namespace Worldbuilder.Tests.Shared;

/// <summary>Only one speed test at a time, across test programs (see the file header).</summary>
internal static class SpeedTestLock
{
    private const string Name = "Worldbuilder-speed-tests";

    /// <summary>Waits (up to 10 minutes) until no other speed test runs, then holds the lock.</summary>
    /// <returns>Dispose it (for example with "using") to let the next speed test run.</returns>
    public static IDisposable Take()
    {
        Mutex mutex = new Mutex(false, Name);
        try
        {
            mutex.WaitOne(TimeSpan.FromMinutes(10));
        }
        catch (AbandonedMutexException)
        {
            // A test program that held the lock stopped without letting go;
            // the lock is now ours, which is fine.
        }

        return new Holder(mutex);
    }

    // Lets go of the lock once. It must be the same thread that took it,
    // which is the case for an ordinary (not "async") test.
    private sealed class Holder : IDisposable
    {
        private readonly Mutex mutex;
        private bool released;

        public Holder(Mutex mutex)
        {
            this.mutex = mutex;
        }

        public void Dispose()
        {
            if (!released)
            {
                released = true;
                mutex.ReleaseMutex();
                mutex.Dispose();
            }
        }
    }
}
