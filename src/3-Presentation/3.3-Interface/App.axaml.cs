// App.axaml.cs (subset 3.3 Interface)
//
// WHAT: the Avalonia "application" object. Avalonia creates it once at start-up,
// then calls OnFrameworkInitializationCompleted, where we open the main window.
//
// WHY HERE: the application object belongs to the interface (it decides which
// window appears). Starting the program itself (the Main method) is the job of
// set 4, which will later also hand this object the open/save services.

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace FantasyMap.Presentation.Interface;

/// <summary>
/// The Avalonia application: loads the theme and opens the main window.
/// </summary>
public sealed class App : Application
{
    /// <summary>
    /// Loads App.axaml (the theme). Avalonia calls this once, before anything is shown.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>
    /// Called by Avalonia when it is ready. On a desktop computer, opens the main window.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        // "Classic desktop" = a normal windowed app on Windows or macOS
        // (as opposed to a phone or a browser, which we do not target).
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
