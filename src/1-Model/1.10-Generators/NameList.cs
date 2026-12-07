// NameList.cs
//
// WHAT: one named list of names the user typed (spec 5.1), for example
// "Runian names": male first names, female first names, lineage names,
// state names and province names. The generator only ever picks names
// from such lists; it never invents names (the project owner's choice).
//
// WHY NAMED: lists are kept in the app's settings, not in a map (spec
// 5.3), so a map points to a list by its NAME (a culture's value
// "Runian" -> list "Runian names"). A map opened on a computer without
// that list still works; only Generate needs the list.
//
// THE NAMES: blank lines are dropped and spaces around a name are
// removed. A name typed twice is KEPT twice (inferred): it is then picked
// twice as often, a simple way to make some names more common.
//
// A list is never changed: "With..." methods return a changed copy, like
// the map's own objects.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Generators;

/// <summary>
/// A named list of names (see the file header).
/// Example: <c>NameList.Empty("Runian names").With(NameKind.MaleFirstName, new[] { "Aldric", "Edwin" })</c>.
/// </summary>
public sealed class NameList
{
    private readonly Dictionary<NameKind, IReadOnlyList<string>> parts;

    private NameList(string name, Dictionary<NameKind, IReadOnlyList<string>> parts)
    {
        Name = name;
        this.parts = parts;
    }

    /// <summary>The list's name, for example "Runian names" (never empty, no spaces around it).</summary>
    public string Name { get; }

    /// <summary>A list with a name and no names in it yet.</summary>
    /// <param name="name">The list's name; spaces around it are removed.</param>
    /// <returns>The new list.</returns>
    /// <exception cref="ArgumentException">When the name is empty.</exception>
    public static NameList Empty(string name)
    {
        string cleanName = CleanListName(name);
        Dictionary<NameKind, IReadOnlyList<string>> empty = new Dictionary<NameKind, IReadOnlyList<string>>();
        foreach (NameKind kind in Enum.GetValues<NameKind>())
        {
            empty[kind] = new List<string>();
        }

        return new NameList(cleanName, empty);
    }

    /// <summary>The names of one part of the list, in the order typed.</summary>
    /// <param name="kind">Which part.</param>
    /// <returns>The names (possibly none).</returns>
    public IReadOnlyList<string> Names(NameKind kind)
    {
        return parts[kind];
    }

    /// <summary>A copy with one part replaced.</summary>
    /// <param name="kind">Which part.</param>
    /// <param name="names">The new names; blank ones are dropped and each is trimmed.</param>
    /// <returns>The changed copy.</returns>
    public NameList With(NameKind kind, IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        List<string> clean = new List<string>();
        foreach (string name in names)
        {
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length > 0)
            {
                clean.Add(trimmed);
            }
        }

        Dictionary<NameKind, IReadOnlyList<string>> copy = new Dictionary<NameKind, IReadOnlyList<string>>(parts);
        copy[kind] = clean;
        return new NameList(Name, copy);
    }

    /// <summary>A copy with names added at the end of one part; a name the part already has (case ignored) is not added again.</summary>
    /// <param name="kind">Which part.</param>
    /// <param name="names">The names to add, for example those pasted from a CSV text.</param>
    /// <param name="added">How many names were really added.</param>
    /// <returns>The changed copy.</returns>
    public NameList WithAdded(NameKind kind, IEnumerable<string> names, out int added)
    {
        ArgumentNullException.ThrowIfNull(names);
        List<string> all = new List<string>(parts[kind]);
        HashSet<string> known = new HashSet<string>(all, StringComparer.OrdinalIgnoreCase);
        added = 0;
        foreach (string name in names)
        {
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length > 0 && known.Add(trimmed))
            {
                all.Add(trimmed);
                added++;
            }
        }

        return With(kind, all);
    }

    /// <summary>A copy with another name (same names inside).</summary>
    /// <param name="newName">The new list name.</param>
    /// <returns>The renamed copy.</returns>
    /// <exception cref="ArgumentException">When the new name is empty.</exception>
    public NameList Renamed(string newName)
    {
        return new NameList(CleanListName(newName), new Dictionary<NameKind, IReadOnlyList<string>>(parts));
    }

    /// <summary>Reads names typed one per line in a text box.</summary>
    /// <param name="text">The text, for example "Aldric\nEdwin\n".</param>
    /// <returns>The names, blank lines left out.</returns>
    public static List<string> FromLines(string? text)
    {
        List<string> names = new List<string>();
        string[] lines = (text ?? "").Split('\n');
        foreach (string line in lines)
        {
            // Windows text boxes may end lines with "\r\n": Trim removes the "\r".
            string trimmed = line.Trim();
            if (trimmed.Length > 0)
            {
                names.Add(trimmed);
            }
        }

        return names;
    }

    /// <summary>Writes names one per line, for a text box.</summary>
    /// <param name="names">The names.</param>
    /// <returns>The text, for example "Aldric\nEdwin".</returns>
    public static string ToLines(IEnumerable<string> names)
    {
        return string.Join("\n", names);
    }

    // The list's name, trimmed; an empty name is refused because maps
    // point to lists by name.
    private static string CleanListName(string? name)
    {
        string trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("A name list needs a name.", nameof(name));
        }

        return trimmed;
    }
}
