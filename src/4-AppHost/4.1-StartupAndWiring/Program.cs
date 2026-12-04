// Program.cs (subset 4.1 Startup and wiring)
//
// WHAT: the program's entry point. When a user double-clicks the app, the
// operating system runs Main, which starts Avalonia with our App.
//
// WHY HERE: set 4 is the only place that knows about every other set. Later
// steps will create the storage services (set 2) here and hand them to the
// interface (set 3), so that set 3 never needs to know how files work.

using System;
using Avalonia;
using FantasyMap.Presentation.Interface;

namespace FantasyMap.AppHost.StartupAndWiring;

/// <summary>
/// Starts the application.
/// </summary>
public static class Program
{
    /// <summary>
    /// Entry point called by the operating system.
    /// </summary>
    /// <param name="args">Command-line arguments (unused for now; later, a map file to open).</param>
    // [STAThread] is required on Windows for windows, clipboard and drag-and-drop to work.
    [STAThread]
    public static void Main(string[] args)
    {
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>
    /// Describes how Avalonia should start: which App class, which platform, which font.
    /// Kept separate from Main because Avalonia's design tools also call it.
    /// </summary>
    /// <returns>An Avalonia builder, ready to start.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()   // picks Windows or macOS automatically
            .WithInterFont()       // bundled "Inter" font: same text look on every computer
            .LogToTrace();         // Avalonia's own messages go to the debug output
    }
}
