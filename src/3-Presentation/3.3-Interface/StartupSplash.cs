// StartupSplash.cs (subset 3.3 Interface)
//
// WHAT: the order of things when the app starts:
//   1. the splash window (SplashWindow.cs) opens;
//   2. once it has faded in, the main window is built but not yet shown
//      (building it takes a fraction of a second, done during the wait);
//   3. after 3 seconds (or at once if the user clicks the splash or
//      presses a key), the main window is shown and the splash closes.
//
// WHY: the project owner asked for the splash to stay 3 seconds (0.37.0).
// The main window is shown BEFORE the splash closes, so the app never has
// zero windows open: with Avalonia's default rule ("close the app when the
// last window closes"), closing the splash first would quit the app.
// If anything goes wrong, the splash closes and the error is shown, so a
// window without a title bar never stays stuck on screen.
// The timing is kept apart from the look (SplashWindow.cs) so tests can
// run it with a short time instead of waiting 3 real seconds.

using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// Shows the splash window, then the main window (see the file header).
/// Example: <c>new StartupSplash(new SplashWindow(), () => new MainWindow(), w => desktop.MainWindow = w, StartupSplash.ShowTime).Start();</c>.
/// </summary>
public sealed class StartupSplash
{
    /// <summary>How long the splash stays on screen: 3 seconds, the project owner's choice.</summary>
    public static readonly TimeSpan ShowTime = TimeSpan.FromSeconds(3);

    private readonly SplashWindow splash;
    private readonly Func<Window> makeMainWindow;
    private readonly Action<Window> mainWindowShown;
    private readonly TimeSpan showTime;
    private Window? mainWindow;
    private bool finishing;   // true once Finish (or StopWithError) has started: later calls do nothing

    // How long the splash fades in (SplashWindow.cs) plus a little: the main
    // window is built after it.
    private static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(600);

    /// <summary>Prepares the sequence; nothing is shown before <see cref="Start"/>.</summary>
    /// <param name="splash">The splash window to show first.</param>
    /// <param name="makeMainWindow">Builds the main window (called once, while the splash is shown).</param>
    /// <param name="mainWindowShown">Told about the main window once it is shown (the app makes it its "main window").</param>
    /// <param name="showTime">How long the splash stays: <see cref="ShowTime"/> in the app, shorter in tests.</param>
    public StartupSplash(SplashWindow splash, Func<Window> makeMainWindow, Action<Window> mainWindowShown, TimeSpan showTime)
    {
        this.splash = splash;
        this.makeMainWindow = makeMainWindow;
        this.mainWindowShown = mainWindowShown;
        this.showTime = showTime;
    }

    /// <summary>True once the main window is shown and the splash closed.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>The main window, once built; null before.</summary>
    public Window? MainWindow
    {
        get { return mainWindow; }
    }

    /// <summary>Opens the splash window; the rest follows by itself.</summary>
    public void Start()
    {
        splash.SkipRequested += (sender, e) => Finish();
        splash.Opened += OnSplashOpened;
        splash.Closing += OnSplashClosing;
        splash.Show();
    }

    private void OnSplashOpened(object? sender, EventArgs e)
    {
        // "_ =" says on purpose that nobody waits for this task: it runs by
        // itself while the app goes on drawing the splash.
        _ = WaitThenFinishAsync();
    }

    // Someone closes the splash before its time (on Windows: "Close window"
    // in the taskbar, or Alt+F4). Without this, the app would have no open
    // window left and would quit. So the closing is cancelled and the main
    // window comes instead; Finish then closes the splash itself.
    private void OnSplashClosing(object? sender, WindowClosingEventArgs e)
    {
        if (!finishing)
        {
            e.Cancel = true;
            Dispatcher.UIThread.Post(Finish);
        }
    }

    // Waits the show time without blocking the window (Task.Delay lets the
    // app keep drawing), then finishes. After each "await", the code
    // continues on the window's thread, the only one allowed to open and
    // close windows. The main window is built only after the fade-in, so the
    // fade does not stutter while the main window is being built.
    private async Task WaitThenFinishAsync()
    {
        try
        {
            Stopwatch clock = Stopwatch.StartNew();
            await Task.Delay(showTime < FadeTime ? showTime : FadeTime);
            if (!finishing)
            {
                BuildMainWindow();
            }

            TimeSpan left = showTime - clock.Elapsed;
            if (left > TimeSpan.Zero)
            {
                await Task.Delay(left);
            }

            Finish();
        }
        catch (Exception problem)
        {
            StopWithError(problem);
        }
    }

    private void BuildMainWindow()
    {
        if (mainWindow == null)
        {
            mainWindow = makeMainWindow();
        }
    }

    // Shows the main window and closes the splash. Called when the time is
    // over, or by a click, a key or an early close; the second call does nothing.
    private void Finish()
    {
        if (finishing)
        {
            return;
        }

        finishing = true;
        try
        {
            BuildMainWindow();         // in case the user skipped before it was built
            Window main = mainWindow!; // never null here: BuildMainWindow just made sure of it
            main.Show();               // first show the main window...
            mainWindowShown(main);
            main.Activate();           // ...bring it to the front, with the keyboard...
            IsFinished = true;
            splash.Close();            // ...then close the splash (see the file header)
        }
        catch (Exception problem)
        {
            StopWithError(problem);
        }
    }

    // Something went wrong while building or showing the main window. The
    // splash has no title bar, so it must not stay on screen with no way
    // out: it closes, and the error is thrown again on the window's thread,
    // where it stops the app visibly, as it did before the splash existed.
    // (An error inside a task that nobody waits for would otherwise be lost.)
    private void StopWithError(Exception problem)
    {
        finishing = true;
        splash.Close();
        Dispatcher.UIThread.Post(() => throw new InvalidOperationException("The main window could not be opened.", problem));
    }
}
