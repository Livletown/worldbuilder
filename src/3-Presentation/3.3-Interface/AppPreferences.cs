// AppPreferences.cs (subset 3.3 Interface)
//
// WHAT: the choices of the settings window (File > Settings...): theme,
// tool names, splash, what is open at start, autosave, changed shortcuts,
// and the maps opened lately. Also where they are kept (IPreferenceStore)
// and the object that holds them while the app runs (PreferenceKeeper).
//
// WHY AN INTERFACE: the interface set (3) never uses storage; the app host
// (subset 4.3, AppPreferenceSettings.cs) reads and writes the file, as for
// the name lists. Tests give nothing: the choices then live in memory.
//
// NOT UNDONE BY CTRL+Z and not saved in the map: they belong to this computer.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the app shows when it starts without a file.</summary>
public enum StartMap
{
    /// <summary>The map saved or opened last; the demo map when there is none.</summary>
    LastMap,

    /// <summary>The demo map.</summary>
    DemoMap,

    /// <summary>A new empty map.</summary>
    EmptyMap,
}

/// <summary>The app's settings on this computer (see the file header). Unchanging: a change makes a new one ("with").</summary>
public sealed record AppPreferences
{
    /// <summary>How many maps "Open recent" lists.</summary>
    public const int MostRecentMaps = 8;

    /// <summary>The settings of a new computer.</summary>
    public static readonly AppPreferences Default = new AppPreferences();

    /// <summary>The theme's name in UiThemes (subset 3.7), for example "dark".</summary>
    public string Theme { get; init; } = Look.UiThemes.All[0].Id;

    /// <summary>True to write the tools' names beside their icons.</summary>
    public bool ToolNames { get; init; } = true;

    /// <summary>True to show the welcome picture at start.</summary>
    public bool Splash { get; init; } = true;

    /// <summary>What is open at start.</summary>
    public StartMap StartWith { get; init; } = StartMap.LastMap;

    /// <summary>Minutes between two automatic recovery copies.</summary>
    public int AutosaveMinutes { get; init; } = 2;

    /// <summary>True to ask GitHub at each start whether there is a newer version of the app.</summary>
    public bool LookForUpdates { get; init; } = true;

    /// <summary>The version the user chose to skip, for example "0.97.0" ("" for none): it is not announced again.</summary>
    public string SkippedVersion { get; init; } = "";

    /// <summary>The files opened or saved lately, the newest first (full paths).</summary>
    public IReadOnlyList<string> RecentMaps { get; init; } = Array.Empty<string>();

    /// <summary>The shortcuts the user changed: command name (Shortcuts.cs) and keys, for example "Tool.Draw" and "Ctrl+D" ("" for no keys).</summary>
    public IReadOnlyDictionary<string, string> Keys { get; init; } = new Dictionary<string, string>();

    /// <summary>The same settings with a map put first among the recent ones.</summary>
    /// <param name="path">The map's full path.</param>
    /// <returns>The new settings.</returns>
    public AppPreferences WithRecentMap(string path)
    {
        List<string> maps = new List<string> { path };
        foreach (string known in RecentMaps)
        {
            if (known != path && maps.Count < MostRecentMaps)
            {
                maps.Add(known);
            }
        }

        return this with { RecentMaps = maps };
    }
}

/// <summary>Keeps the settings of this computer (see the file header).</summary>
public interface IPreferenceStore
{
    /// <summary>Reads the settings.</summary>
    /// <param name="problem">Set to the reason in words when they could not be read (the usual ones are returned then); null otherwise.</param>
    /// <returns>The settings; the usual ones on a new computer.</returns>
    AppPreferences Load(out string? problem);

    /// <summary>Saves the settings.</summary>
    /// <param name="preferences">The settings.</param>
    /// <exception cref="Exception">When the file cannot be written; the message says why.</exception>
    void Save(AppPreferences preferences);
}

/// <summary>The settings while the app runs (see the file header).</summary>
public sealed class PreferenceKeeper
{
    private readonly IPreferenceStore? store;

    /// <summary>Reads the settings from a store.</summary>
    /// <param name="store">Where they are kept; null keeps them in memory only.</param>
    public PreferenceKeeper(IPreferenceStore? store = null)
    {
        this.store = store;
        string? problem = null;
        Current = store == null ? AppPreferences.Default : store.Load(out problem);
        Problem = problem;
    }

    /// <summary>Raised after every change.</summary>
    public event EventHandler? Changed;

    /// <summary>The settings now.</summary>
    public AppPreferences Current { get; private set; }

    /// <summary>Why the settings could not be read or saved the last time, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Changes the settings, saves them, and tells whoever listens. Example: <c>keeper.Change(now => now with { ToolNames = false })</c>.</summary>
    /// <param name="change">Gives the new settings from those of now.</param>
    public void Change(Func<AppPreferences, AppPreferences> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        Current = change(Current);
        try
        {
            store?.Save(Current);
            Problem = null;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // Still used until the app closes.
            Problem = "The settings could not be saved: " + error.Message;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
