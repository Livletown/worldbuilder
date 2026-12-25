// LineagePresetKeeper.cs
//
// WHAT: the lineage generator's presets of this computer while the app
// runs (spec 5.2 and 5.3): read at start, replaced and saved when the user
// saves or removes a preset in the generator window, exported and
// imported to give them to friends. Also the description of the store
// (ILineagePresetStore) and a store in memory for tests.
//
// WHY AN INTERFACE: the interface set (3) never uses storage (2); the app
// host (subset 4.3, LineagePresetSettings.cs) does the file work, as for
// the name lists (INameListStore.cs, NameListKeeper.cs).
//
// NOT UNDONE BY CTRL+Z: presets are app settings, not part of the map.

using System;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Keeps the lineage presets of this computer (see the file header).</summary>
public interface ILineagePresetStore
{
    /// <summary>Reads the presets of this computer.</summary>
    /// <param name="problem">Set to the reason in words when they could not be read (the starting presets are returned then); null otherwise.</param>
    /// <returns>The presets ("Medieval", "Elves" and "Modern" on a new computer).</returns>
    LineagePresets Load(out string? problem);

    /// <summary>Saves the presets of this computer.</summary>
    /// <param name="presets">The presets.</param>
    /// <exception cref="Exception">When the file cannot be written; the message says why.</exception>
    void Save(LineagePresets presets);

    /// <summary>Writes presets to a file to give to someone.</summary>
    /// <param name="path">The file to create or replace.</param>
    /// <param name="presets">The presets to give.</param>
    /// <exception cref="Exception">When the file cannot be written; the message says why.</exception>
    void Export(string path, LineagePresets presets);

    /// <summary>Reads presets from a file someone gave.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The presets in it.</returns>
    /// <exception cref="Exception">When the file cannot be read or is not a file of presets; the message says why.</exception>
    LineagePresets Import(string path);
}

/// <summary>A store in memory only: presets last until the app closes (tests, and an app without settings).</summary>
public sealed class LineagePresetsInMemory : ILineagePresetStore
{
    private LineagePresets saved;

    /// <summary>Starts with some presets.</summary>
    /// <param name="start">The presets at first, or null for LineagePresets.Starting.</param>
    public LineagePresetsInMemory(LineagePresets? start = null)
    {
        saved = start ?? LineagePresets.Starting;
    }

    /// <inheritdoc/>
    public LineagePresets Load(out string? problem)
    {
        problem = null;
        return saved;
    }

    /// <inheritdoc/>
    public void Save(LineagePresets presets)
    {
        saved = presets;
    }

    /// <inheritdoc/>
    public void Export(string path, LineagePresets presets)
    {
        throw new NotSupportedException("Export needs the app's settings (this app was started without them).");
    }

    /// <inheritdoc/>
    public LineagePresets Import(string path)
    {
        throw new NotSupportedException("Import needs the app's settings (this app was started without them).");
    }
}

/// <summary>The lineage presets while the app runs (see the file header).</summary>
public sealed class LineagePresetKeeper
{
    private readonly ILineagePresetStore store;

    /// <summary>Reads the presets from a store.</summary>
    /// <param name="store">Where the presets are kept; null keeps them in memory only.</param>
    public LineagePresetKeeper(ILineagePresetStore? store = null)
    {
        this.store = store ?? new LineagePresetsInMemory();
        Presets = this.store.Load(out string? problem);
        LoadProblem = problem;
    }

    /// <summary>The presets now.</summary>
    public LineagePresets Presets { get; private set; }

    /// <summary>Why the saved presets could not be read at start, or null.</summary>
    public string? LoadProblem { get; }

    /// <summary>Replaces the presets and saves them.</summary>
    /// <param name="presets">The new presets.</param>
    /// <returns>Null when saved; else why saving failed (the presets are still used until the app closes).</returns>
    public string? Replace(LineagePresets presets)
    {
        ArgumentNullException.ThrowIfNull(presets);
        Presets = presets;
        try
        {
            store.Save(presets);
            return null;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return "The presets could not be saved: " + error.Message;
        }
    }

    /// <summary>Exports presets to a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="presets">The presets to give.</param>
    /// <returns>Null when written; else why not.</returns>
    public string? Export(string path, LineagePresets presets)
    {
        try
        {
            store.Export(path, presets);
            return null;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return "The presets could not be exported: " + error.Message;
        }
    }

    /// <summary>Reads presets from a file and adds them (a name already used gets " (2)"), then saves.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Null when imported and saved; else why not.</returns>
    public string? Import(string path)
    {
        LineagePresets read;
        try
        {
            read = store.Import(path);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return "The presets could not be imported: " + error.Message;
        }

        return Replace(Presets.WithImported(read.Presets));
    }
}
