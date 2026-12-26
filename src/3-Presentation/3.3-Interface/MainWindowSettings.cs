// MainWindowSettings.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the app's
// settings in the window: opening the settings window, following its
// changes at once (tool names, keys, autosave), and File > Open recent.
// The theme is followed by the whole app (App.axaml.cs).
//
// WHY AT ONCE, without an "OK" button: one sees what a setting does while
// choosing, as in Inkscape and Blender.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The app's settings in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private readonly PreferenceKeeper preferences;

    /// <summary>The app's settings on this computer.</summary>
    public PreferenceKeeper Preferences
    {
        get { return preferences; }
    }

    // Applies the settings now and after each change (once, when the window is made).
    private void ConnectPreferences()
    {
        preferences.Changed += OnPreferencesChanged;
        Closed += (sender, e) => preferences.Changed -= OnPreferencesChanged;
        ApplyPreferences();
        if (preferences.Problem != null)
        {
            MessageText.Text = preferences.Problem;
        }
    }

    private void OnPreferencesChanged(object? sender, EventArgs e)
    {
        ApplyPreferences();
        if (preferences.Problem != null)
        {
            MessageText.Text = preferences.Problem;
        }
    }

    private void ApplyPreferences()
    {
        AppPreferences now = preferences.Current;
        foreach (TextBlock name in toolNames)
        {
            name.IsVisible = now.ToolNames;
        }

        autosaveTimer.Interval = TimeSpan.FromMinutes(Math.Max(1, now.AutosaveMinutes));
        shortcutKeys = new ShortcutKeys(now.Keys);
        ShowShortcutKeys();
        FillRecentMenu(now.RecentMaps);
    }

    // Gives the player to its buttons, and to "View > Music" (hidden in a window without music).
    private void ConnectMusic(MusicPlayer? music)
    {
        MusicButtons.Player = music;  // MusicControl.cs
        MusicMenuItem.IsVisible = music != null;
        if (music != null)
        {
            music.Changed += ShowMusicTick;
            Closed += (sender, e) => music.Changed -= ShowMusicTick;
            ShowMusicTick();
        }
    }

    private void ShowMusicTick()
    {
        MusicMenuCheck.IsChecked = MusicButtons.Player?.IsPlaying == true;
    }

    private void OnMusicMenuClick(object? sender, RoutedEventArgs e)
    {
        MusicButtons.Player?.PlayOrPause();
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        SettingsWindow.Show(this, preferences, null, MusicButtons.Player);
    }

    // A map opened or saved goes first in "Open recent".
    private void RememberRecentMap(string path)
    {
        string full = System.IO.Path.GetFullPath(path);
        if (preferences.Current.RecentMaps.Count == 0 || preferences.Current.RecentMaps[0] != full)
        {
            preferences.Change(now => now.WithRecentMap(full));
        }
    }

    private void FillRecentMenu(IReadOnlyList<string> maps)
    {
        RecentMenu.Items.Clear();
        RecentMenu.IsEnabled = maps.Count > 0 && files != null;
        foreach (string path in maps)
        {
            // A text block, not a plain text: in a plain text menu header, "_" would mark a shortcut letter.
            MenuItem item = new MenuItem { Header = new TextBlock { Text = System.IO.Path.GetFileName(path) } };
            ToolTip.SetTip(item, path);
            item.Click += async (sender, e) =>
            {
                if (await ConfirmDropChangesAsync())
                {
                    await OpenFileAsync(path);
                }
            };
            RecentMenu.Items.Add(item);
        }
    }

    // Map > New attribute...
    private async void OnNewAttributeMenuClick(object? sender, RoutedEventArgs e)
    {
        await AttributeSidePanel.AskAndCreateAsync(this);
    }
}
