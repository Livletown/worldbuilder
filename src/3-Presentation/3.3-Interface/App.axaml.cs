// App.axaml.cs (subset 3.3 Interface)
//
// WHAT: the Avalonia "application" object. Avalonia creates it once at start-up,
// then calls OnFrameworkInitializationCompleted, where we open the splash
// window, then the main window (0.37.0: StartupSplash.cs).
//
// WHY HERE: the application object belongs to the interface (it decides which
// window appears). Starting the program itself (the Main method) is the job of
// set 4, which also hands this object the file services (IMapFiles).

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// The Avalonia application: loads the theme and opens the main window.
/// </summary>
public sealed class App : Application
{
    private readonly IMapFiles? files;
    private string? startupFile;
    private MainWindow? mainWindow;
    private readonly IMapExport? exporter;
    private readonly INameListStore? nameLists;
    private readonly ILineagePresetStore? lineagePresets;
    private readonly PreferenceKeeper preferences = new PreferenceKeeper();
    private readonly MusicPlayer? music;
    private readonly IAppUpdates? updates;

    /// <summary>An app without file services (used by tests and design tools): open and save are off.</summary>
    public App()
    {
    }

    /// <summary>An app with file services.</summary>
    /// <param name="files">Opening, saving and autosaving maps.</param>
    /// <param name="startupFile">A map file to open at start, or null.</param>
    /// <param name="exporter">Making SVG and PNG pictures (step 11), or null to switch Export off.</param>
    /// <param name="nameLists">Where the name lists of this computer are kept (format 1.17), or null to keep them in memory only.</param>
    /// <param name="lineagePresets">Where the lineage generator's presets are kept, or null to keep them in memory only.</param>
    /// <param name="preferences">Where the app's settings are kept (theme, shortcuts...), or null to keep them in memory only.</param>
    /// <param name="music">The ambient music player, or null for an app without music.</param>
    /// <param name="updates">Finds and installs new versions of the app, or null for an app that never looks.</param>
    public App(IMapFiles files, string? startupFile, IMapExport? exporter = null, INameListStore? nameLists = null,
        ILineagePresetStore? lineagePresets = null, IPreferenceStore? preferences = null, MusicPlayer? music = null,
        IAppUpdates? updates = null)
    {
        this.preferences = new PreferenceKeeper(preferences);
        this.music = music;
        this.updates = updates;
        this.nameLists = nameLists;
        this.lineagePresets = lineagePresets;
        this.files = files;
        this.startupFile = startupFile;
        this.exporter = exporter;
    }

    /// <summary>
    /// Loads App.axaml (the theme). Avalonia calls this once, before anything is shown.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        UiThemes.Apply(this, preferences.Current.Theme);
        preferences.Changed += (sender, e) => UiThemes.Apply(this, preferences.Current.Theme);
    }

    /// <summary>
    /// Called by Avalonia when it is ready. On a desktop computer, shows the
    /// splash window for 3 seconds (unless the settings say no), then the main window.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        // "Classic desktop" = a normal windowed app on Windows or macOS
        // (as opposed to a phone or a browser, which we do not target).
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            ListenForFiles();
            if (!preferences.Current.Splash)
            {
                desktop.MainWindow = MakeMainWindow();
                base.OnFrameworkInitializationCompleted();
                return;
            }

            // The splash comes first; the main window is built behind it and
            // becomes the app's main window when the splash closes.
            StartupSplash startup = new StartupSplash(
                new SplashWindow(),
                MakeMainWindow,
                window => desktop.MainWindow = window,
                StartupSplash.ShowTime);
            startup.Start();
        }

        base.OnFrameworkInitializationCompleted();
    }

    // One place for both ways to start, so neither can forget a part (the music, for example).
    private MainWindow MakeMainWindow()
    {
        mainWindow = new MainWindow(files, startupFile, exporter, nameLists, lineagePresets, preferences, music, updates);
        return mainWindow;
    }

    // A Mac says here which file was double-clicked (MainWindowSystemOpen.cs).
    // On Windows the feature exists too, but never gives a file.
    private void ListenForFiles()
    {
        if (this.TryGetFeature<IActivatableLifetime>() is not IActivatableLifetime system)
        {
            return;
        }

        system.Activated += (sender, e) =>
        {
            if (e is FileActivatedEventArgs { Files.Count: > 0 } opened && opened.Files[0].TryGetLocalPath() is string path)
            {
                OpenFromSystem(path);
            }
        };
    }

    /// <summary>Opens a file the system asks for: at once, or with the window when it is not made yet.</summary>
    /// <param name="path">The file.</param>
    internal void OpenFromSystem(string path)
    {
        if (mainWindow == null)
        {
            startupFile = path;
            return;
        }

        _ = mainWindow.OpenFromSystemAsync(path);
    }
}
