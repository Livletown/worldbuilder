// MainWindowUpdates.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): new versions
// of the app. At start it asks whether there is one (unless the settings say
// no) and then shows a button in the menu bar; it also ends an update: save
// the map, start the installer, close.
//
// WHY A BUTTON AND NOT A QUESTION: someone who opens the app wants to work on
// a map. The button waits, and the version can be skipped.
//
// WHY SILENT WITHOUT INTERNET: the app works without it, so a check that was
// not asked for never complains. "Check for updates..." says what went wrong.

using System;
using System.Threading.Tasks;
using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>New versions of the app in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private AppUpdateDesk? updateDesk;
    private bool installing;

    /// <summary>The update under way, or null in a window that cannot update (tests, design tools).</summary>
    public AppUpdateDesk? Updates
    {
        get { return updateDesk; }
    }

    // Once, when the window is made.
    private void ConnectUpdates(IAppUpdates? updates)
    {
        UpdatesMenuItem.IsVisible = updates != null;
        if (updates == null)
        {
            return;
        }

        updateDesk = new AppUpdateDesk(updates);
        updateDesk.Changed += (sender, e) => ShowUpdateBadge();
        preferences.Changed += OnPreferencesChangedForUpdates;
        Closed += (sender, e) => preferences.Changed -= OnPreferencesChangedForUpdates;
    }

    // Once, when the window is on screen. Problems stay in the desk, unseen.
    private void LookForUpdatesAtStart()
    {
        if (updateDesk != null && preferences.Current.LookForUpdates)
        {
            _ = updateDesk.LookAsync();
        }
    }

    private void OnPreferencesChangedForUpdates(object? sender, EventArgs e)
    {
        ShowUpdateBadge();  // a version may just have been skipped
    }

    private void ShowUpdateBadge()
    {
        string? version = updateDesk?.Update?.Version;
        UpdateBadge.IsVisible = version != null && version != preferences.Current.SkippedVersion;
        UpdateBadge.Content = updateDesk?.Step == UpdateStep.Ready ? "Version " + version + " ready to install" : "Version " + version + " available";
    }

    private void OnUpdateBadgeClick(object? sender, RoutedEventArgs e)
    {
        ShowUpdateWindow();
    }

    private async void OnUpdatesClick(object? sender, RoutedEventArgs e)
    {
        if (updateDesk != null)
        {
            ShowUpdateWindow();
            await updateDesk.LookAsync();
        }
    }

    private void ShowUpdateWindow()
    {
        if (updateDesk != null)
        {
            UpdateWindow.Show(this, updateDesk, preferences, () => _ = InstallUpdateAsync());
        }
    }

    /// <summary>Installs the downloaded version: asks about unsaved changes, starts the installer, and closes the app.</summary>
    /// <returns>True when the app is closing; false when the update waits (a question answered with Cancel, a window open, a problem).</returns>
    public async Task<bool> InstallUpdateAsync()
    {
        // A question or a file window on screen (IsEnabled, fileWindows) is
        // about the present map: the update waits for a click on Install.
        if (updateDesk == null || installing || !IsEnabled || fileWindows > 0 || !updateDesk.MayInstall())
        {
            return false;
        }

        installing = true;
        try
        {
            // The installer starts before the app closes: if it cannot start, nothing
            // is lost. It waits by itself until the app is closed.
            if (!await ConfirmDropChangesAsync() || !updateDesk.StartInstaller(currentPath))
            {
                return false;
            }

            await CloseWithoutAskingAsync();
            return true;
        }
        catch (Exception problem)
        {
            MessageText.Text = "Something went wrong: " + problem.Message;
            return false;
        }
        finally
        {
            installing = false;
        }
    }
}
