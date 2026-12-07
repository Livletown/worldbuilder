// StartupSplash.cs (subset 3.3 Interface)
//
// WHAT: the order of things when the app starts:
//   1. the splash window (SplashWindow.cs) opens;
//   2. once it is on screen, the main window is built, hidden, behind it
//      (building it takes a moment, so the time is not lost);
//   3. after 3 seconds (or at once if the user clicks the splash or
//      presses a key), the main window is shown and the splash closes.
//
// WHY: the project owner asked for the splash to stay 3 seconds (0.34.0).
// The main window is shown BEFORE the splash closes, so the app never has
// zero windows open: with Avalonia's default rule ("close the app when the
// last window closes"), closing the splash first would quit the app.
// The timing is kept apart from the look (SplashWindow.cs) so tests can
// run it with a short time instead of waiting 3 real seconds.

using System;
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
        splash.Show();
    }

    private void OnSplashOpened(object? sender, EventArgs e)
    {
        // "Background" is the lowest priority: Avalonia first draws the
        // splash, and only then builds the main window.
        Dispatcher.UIThread.Post(BuildMainWindow, DispatcherPriority.Background);

        // The clock starts when the splash is really open, so it is seen the
        // full time. "_ =" says on purpose that nobody waits for this task.
        _ = WaitThenFinishAsync();
    }

    // Waits the show time without blocking the window (Task.Delay lets the
    // app keep drawing), then finishes. After "await", the code continues
    // on the window's thread, the only one allowed to open and close windows.
    private async Task WaitThenFinishAsync()
    {
        await Task.Delay(showTime);
        Finish();
    }

    private void BuildMainWindow()
    {
        if (mainWindow == null)
        {
            mainWindow = makeMainWindow();
        }
    }

    // Shows the main window and closes the splash. Called when the time is
    // over or by a click or key; the second call does nothing.
    private void Finish()
    {
        if (IsFinished)
        {
            return;
        }

        IsFinished = true;
        BuildMainWindow();   // in case the user skipped before it was built
        Window main = mainWindow!;
        main.Show();         // first show the main window...
        mainWindowShown(main);
        main.Activate();     // ...bring it to the front, with the keyboard...
        splash.Close();      // ...then close the splash (see the file header)
    }
}
