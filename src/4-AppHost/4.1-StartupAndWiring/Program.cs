// Program.cs (subset 4.1 Startup and wiring)
//
// WHAT: the program's entry point. When a user double-clicks the app, the
// operating system runs Main, which starts Avalonia with our App.
//
// WHY HERE: set 4 is the only place that knows about every other set. It
// creates the file services (MapFilesConnector, which uses set 2) and hands
// them to the interface (set 3), so that set 3 never needs to know how
// files work.

using System;
using Avalonia;
using Worldbuilder.AppHost.OsServices;
using Worldbuilder.AppHost.Settings;
using Worldbuilder.AppHost.Updates;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.AppHost.StartupAndWiring;

/// <summary>
/// Starts the application.
/// </summary>
public static class Program
{
    /// <summary>
    /// Entry point called by the operating system.
    /// </summary>
    /// <param name="args">Command-line arguments: the first one, if any, is a map file to open.</param>
    // [STAThread] is required on Windows for windows, clipboard and drag-and-drop to work.
    [STAThread]
    public static void Main(string[] args)
    {
        using RunningMark running = new RunningMark();  // tells the installer that the app is open (4.4)
        string? startupFile = args.Length > 0 ? args[0] : null;
        using MapFilesConnector files = new MapFilesConnector(AppFolders.Recovery());
        MapExportConnector exporter = new MapExportConnector();
        NameListSettings nameLists = new NameListSettings(AppFolders.AppData());  // the name lists of this computer (4.3)
        LineagePresetSettings presets = new LineagePresetSettings(AppFolders.AppData());  // the lineage generator's presets (4.3)
        AppPreferenceSettings preferences = new AppPreferenceSettings(AppFolders.AppData());  // the choices of the settings window (4.3)
        using SoundOutput sound = new SoundOutput(AppFolders.Music());  // the loudspeakers (4.2)
        MusicPlayer music = new MusicPlayer(MusicTracks.All, sound, new MusicSettings(AppFolders.AppData()));
        using FirstCopyMark firstCopy = new FirstCopyMark(AppFolders.AppData());
        music.StartsByItself = firstCopy.IsFirst;  // two open copies must not play two pieces at once
        WindowTitleBars.Start();  // the theme's colours on the title bars (4.2)
        using AppUpdates updates = new AppUpdates(AppFolders.Updates(), AppFolders.Music(), firstCopy.IsFirst);  // new versions of the app (4.4)
        BuildAvaloniaApp(() => new App(files, startupFile, exporter, nameLists, presets, preferences, music, updates)).StartWithClassicDesktopLifetime(args);
        music.Save();  // a volume changed just before closing

        // Reached when the app closes normally ("using" then releases the
        // autosave slot, so nothing is offered for recovery next time).
        // After a crash this line is never reached, and the autosaved
        // copy stays for the next start.
    }

    /// <summary>
    /// Describes how Avalonia should start: which App class, which platform, which font.
    /// Kept separate from Main because Avalonia's design tools also call it.
    /// </summary>
    /// <returns>An Avalonia builder, ready to start.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        return BuildAvaloniaApp(() => new App());
    }

    // The same, with a given way to make the App (Main hands it the file services).
    private static AppBuilder BuildAvaloniaApp(Func<App> makeApp)
    {
        return AppBuilder.Configure(makeApp)
            .UsePlatformDetect()   // picks Windows or macOS automatically
            .WithInterFont()       // bundled "Inter" font: same text look on every computer
            .LogToTrace();         // Avalonia's own messages go to the debug output
    }
}
