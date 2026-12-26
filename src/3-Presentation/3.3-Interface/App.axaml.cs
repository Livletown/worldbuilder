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
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// The Avalonia application: loads the theme and opens the main window.
/// </summary>
public sealed class App : Application
{
    private readonly IMapFiles? files;
    private readonly string? startupFile;
    private readonly IMapExport? exporter;
    private readonly INameListStore? nameLists;
    private readonly ILineagePresetStore? lineagePresets;
    private readonly PreferenceKeeper preferences = new PreferenceKeeper();
    private readonly MusicPlayer? music;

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
    public App(IMapFiles files, string? startupFile, IMapExport? exporter = null, INameListStore? nameLists = null,
        ILineagePresetStore? lineagePresets = null, IPreferenceStore? preferences = null, MusicPlayer? music = null)
    {
        this.preferences = new PreferenceKeeper(preferences);
        this.music = music;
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
        return new MainWindow(files, startupFile, exporter, nameLists, lineagePresets, preferences, music);
    }
}
