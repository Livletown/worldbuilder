// LineagePresets.cs
//
// WHAT: the presets of the lineage generator (spec 5.2): named sets of its
// numbers ("Medieval", "Elves", "Modern"), saved in the app's settings so they are
// there in every map on this computer, and given to friends by export and
// import (spec 5.3, as for name lists).
//
// THE PRESETS AT FIRST: the spec names "Medieval" and "Elves" as examples,
// and the project owner asked for "Modern" (0.52.0), so a computer without
// saved presets starts with these three; the user may change or remove them
// like any other. A computer that saved its presets before "Modern" existed
// is given it once (LineagePresetsFile.LoadSettings, subset 2.2).
//
// WHY NAMES ARE UNIQUE: "Save preset" under a name already used replaces
// that preset (the user typed its name on purpose), while an IMPORT keeps
// both ("Elves (2)"), so nothing the user had is replaced without asking,
// as for name lists. Names are compared ignoring capitals, as a user would.
//
// A preset book is never changed: "With..." methods return a changed copy.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Generators;

/// <summary>A named set of the generator's numbers.</summary>
/// <param name="Name">The preset's name, for example "Medieval" (never empty).</param>
/// <param name="Settings">The numbers.</param>
public sealed record LineagePreset(string Name, LineageSettings Settings);

/// <summary>
/// The presets of this computer (see the file header).
/// Example: <c>LineagePresets.Starting.WithSaved("Dwarves", LineageSettings.Medieval with { LifespanMax = 200 })</c>.
/// </summary>
public sealed class LineagePresets
{
    /// <summary>The name of the "Modern" preset.</summary>
    public const string ModernName = "Modern";

    private LineagePresets(IReadOnlyList<LineagePreset> presets)
    {
        Presets = presets;
    }

    /// <summary>What a computer without saved presets starts with: "Medieval", "Elves" and "Modern".</summary>
    public static LineagePresets Starting { get; } = new LineagePresets(new List<LineagePreset>
    {
        new LineagePreset("Medieval", LineageSettings.Medieval),
        new LineagePreset("Elves", LineageSettings.Elves),
        new LineagePreset(ModernName, LineageSettings.Modern),
    });

    /// <summary>No presets at all (for example a file that holds none).</summary>
    public static LineagePresets Empty { get; } = new LineagePresets(new List<LineagePreset>());

    /// <summary>The presets, in the order the user sees them.</summary>
    public IReadOnlyList<LineagePreset> Presets { get; }

    /// <summary>Makes a preset book from presets read from a file; a name used twice is kept both ("X (2)").</summary>
    /// <param name="presets">The presets.</param>
    /// <returns>The book.</returns>
    public static LineagePresets From(IEnumerable<LineagePreset> presets)
    {
        ArgumentNullException.ThrowIfNull(presets);
        return Empty.WithImported(presets);
    }

    /// <summary>Finds a preset by its name (capitals ignored).</summary>
    /// <param name="name">The name.</param>
    /// <returns>The preset, or null.</returns>
    public LineagePreset? Find(string? name)
    {
        string wanted = (name ?? "").Trim();
        foreach (LineagePreset preset in Presets)
        {
            if (string.Equals(preset.Name, wanted, StringComparison.OrdinalIgnoreCase))
            {
                return preset;
            }
        }

        return null;
    }

    /// <summary>The names of the presets, in order.</summary>
    /// <returns>The names.</returns>
    public List<string> Names()
    {
        List<string> names = new List<string>();
        foreach (LineagePreset preset in Presets)
        {
            names.Add(preset.Name);
        }

        return names;
    }

    /// <summary>A copy where the preset of this name holds these numbers (replaced when it exists, added at the end otherwise).</summary>
    /// <param name="name">The preset's name (spaces around it removed).</param>
    /// <param name="settings">The numbers (checked first, see LineageSettings.Checked).</param>
    /// <returns>The changed copy.</returns>
    /// <exception cref="ArgumentException">When the name is empty.</exception>
    public LineagePresets WithSaved(string name, LineageSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        string clean = (name ?? "").Trim();
        if (clean.Length == 0)
        {
            throw new ArgumentException("A preset needs a name.", nameof(name));
        }

        List<LineagePreset> list = new List<LineagePreset>(Presets);
        LineagePreset saved = new LineagePreset(clean, settings.Checked());
        int index = list.FindIndex(preset => string.Equals(preset.Name, clean, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
        {
            list[index] = saved;
        }
        else
        {
            list.Add(saved);
        }

        return new LineagePresets(list);
    }

    /// <summary>A copy without the preset of this name (the same book when there is none).</summary>
    /// <param name="name">The name.</param>
    /// <returns>The changed copy.</returns>
    public LineagePresets Without(string name)
    {
        List<LineagePreset> list = new List<LineagePreset>(Presets);
        list.RemoveAll(preset => string.Equals(preset.Name, (name ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
        return new LineagePresets(list);
    }

    /// <summary>A copy with imported presets added at the end; a name already used gets " (2)", " (3)"...</summary>
    /// <param name="imported">The presets read from a file.</param>
    /// <returns>The changed copy.</returns>
    public LineagePresets WithImported(IEnumerable<LineagePreset> imported)
    {
        ArgumentNullException.ThrowIfNull(imported);
        LineagePresets result = this;
        foreach (LineagePreset preset in imported)
        {
            string clean = (preset.Name ?? "").Trim();
            if (clean.Length == 0)
            {
                continue;
            }

            string name = clean;
            for (int number = 2; result.Find(name) != null; number++)
            {
                name = clean + " (" + number + ")";
            }

            List<LineagePreset> list = new List<LineagePreset>(result.Presets) { new LineagePreset(name, preset.Settings.Checked()) };
            result = new LineagePresets(list);
        }

        return result;
    }
}
