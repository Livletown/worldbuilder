// ExtraFields.cs
//
// WHAT: a bag of "fields this version of the app does not understand",
// attached to a map element (a point, a border, a province...) or to the map.
//
// WHY: friends may use different versions of the app. If a newer version adds
// a field (say "elevation" on points) and a friend opens the file with an
// older version and saves it, the elevation must NOT disappear. So the file
// reader puts every field it does not know into this bag, and the file writer
// writes the bag back out unchanged (design document, section 5).
//
// The model never looks inside the values: each value is the field's raw text
// exactly as it appeared in the file (for example "12.5" or "{\"a\": 1}").
// Fields are kept sorted by name so that saving the same map twice always
// gives exactly the same file.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// Read-only collection of fields from a newer file version, kept unchanged.
/// Example: a point read from a newer file may carry <c>"elevation" = "120"</c>.
/// </summary>
public sealed class ExtraFields
{
    /// <summary>An empty bag, used by elements that have no extra fields.</summary>
    public static readonly ExtraFields None = new ExtraFields(new Dictionary<string, string>());

    // Sorted by name with plain character-code ordering ("Ordinal"), which
    // gives the same order on every computer, whatever its language settings.
    private readonly SortedDictionary<string, string> fields;

    /// <summary>Creates a bag holding a copy of the given fields.</summary>
    /// <param name="fields">Field name to raw text of its value, as written in the file.</param>
    public ExtraFields(IEnumerable<KeyValuePair<string, string>> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        this.fields = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> field in fields)
        {
            // Adding the same name twice throws, which is what we want:
            // a duplicate would make it unclear which value to keep.
            this.fields.Add(field.Key, field.Value);
        }
    }

    /// <summary>How many extra fields there are (0 for most elements).</summary>
    public int Count
    {
        get { return fields.Count; }
    }

    /// <summary>All fields, sorted by name (a copy: changing it changes nothing here).</summary>
    public IReadOnlyList<KeyValuePair<string, string>> All
    {
        get { return new List<KeyValuePair<string, string>>(fields); }
    }

    /// <summary>Looks up one field by name.</summary>
    /// <param name="name">The field's name, for example "elevation".</param>
    /// <param name="rawText">The field's raw text if found, otherwise an empty string.</param>
    /// <returns>True if the field exists.</returns>
    public bool TryGet(string name, out string rawText)
    {
        if (fields.TryGetValue(name, out string? found))
        {
            rawText = found;
            return true;
        }

        rawText = "";
        return false;
    }
}
