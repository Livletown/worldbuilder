// JsonFieldReader.cs
//
// WHAT: a helper that reads the fields of ONE JSON object (one point, one
// border...) and writes down a precise problem for each missing or wrong
// field, instead of stopping at the first one.
//
// WHY: without it, MapJsonReader would repeat the same "is the field there?
// is it a number?" checks dozens of times. Every problem names its place in
// the file, such as "borders[3].start", so a person can find it in a text
// editor.
//
// When a field is missing or wrong, the methods return a harmless default
// (empty text, 0) so reading can go on and find the other problems; the file
// is then refused as a whole by MapJsonReader, so the defaults are never used.

using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using FantasyMap.Model.Geometry;

namespace FantasyMap.Storage.FormatAndVersions;

/// <summary>Reads the fields of one JSON object, collecting problems.</summary>
internal sealed class JsonFieldReader
{
    // Used to turn an unknown field back into text. The relaxed encoder keeps
    // letters such as "é" and signs such as ">" as they are, instead of
    // codes like "\u00e9" (see the same choice in MapJsonWriter).
    private static readonly JsonSerializerOptions RawTextOptions = new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly JsonObject source;
    private readonly List<string> problems;

    /// <summary>Creates a reader for one object.</summary>
    /// <param name="source">The JSON object to read.</param>
    /// <param name="path">Where the object is in the file, for example "points[4]".</param>
    /// <param name="problems">The shared list where problems are added.</param>
    public JsonFieldReader(JsonObject source, string path, List<string> problems)
    {
        this.source = source;
        Path = path;
        this.problems = problems;
    }

    /// <summary>Where the object is in the file, for example "points[4]" ("" for the top of the file).</summary>
    public string Path { get; }

    /// <summary>
    /// Joins a place and a field name: ("points[4]", "x") gives "points[4].x";
    /// ("", "points") gives "points" (the top of the file has no name).
    /// </summary>
    public static string Join(string parentPath, string name)
    {
        return parentPath.Length == 0 ? name : parentPath + "." + name;
    }

    /// <summary>True when the object has a field with this name (whatever its value).</summary>
    /// <param name="name">The field's name.</param>
    /// <returns>True when present.</returns>
    public bool Has(string name)
    {
        return source.ContainsKey(name);
    }

    /// <summary>Reads a required text field. Returns "" if missing or not text.</summary>
    public string Text(string name)
    {
        JsonNode? node = Required(name);
        if (node == null)
        {
            return "";
        }

        if (node.GetValueKind() != JsonValueKind.String)
        {
            AddProblem(name, "must be text in quotes");
            return "";
        }

        try
        {
            return node.GetValue<string>();
        }
        catch (InvalidOperationException)
        {
            // For example "\ud800": half of a two-part character, which is not real text.
            AddProblem(name, "contains invalid text (a broken \\u escape)");
            return "";
        }
    }

    /// <summary>Reads a required number field. Returns 0 if missing or not a number.</summary>
    public double Number(string name)
    {
        JsonNode? node = Required(name);
        if (node == null)
        {
            return 0;
        }

        return NumberFrom(node, Join(Path, name), problems);
    }

    /// <summary>Reads a required whole-number field (32-bit). Returns 0 if missing or wrong.</summary>
    public int WholeNumber(string name)
    {
        JsonNode? node = Required(name);
        if (node == null)
        {
            return 0;
        }

        if (node.GetValueKind() == JsonValueKind.Number && node.AsValue().TryGetValue(out int value))
        {
            return value;
        }

        AddProblem(name, "must be a whole number between -2147483648 and 2147483647");
        return 0;
    }

    /// <summary>Reads a required true/false field. Returns false if missing or wrong.</summary>
    public bool TrueOrFalse(string name)
    {
        JsonNode? node = Required(name);
        if (node == null)
        {
            return false;
        }

        JsonValueKind kind = node.GetValueKind();
        if (kind == JsonValueKind.True)
        {
            return true;
        }

        if (kind != JsonValueKind.False)
        {
            AddProblem(name, "must be true or false");
        }

        return false;
    }

    /// <summary>Reads a required list field. Returns an empty list if missing or not a list.</summary>
    public JsonArray List(string name)
    {
        JsonNode? node = Required(name);
        if (node == null)
        {
            return new JsonArray();
        }

        if (node.GetValueKind() != JsonValueKind.Array)
        {
            AddProblem(name, "must be a list in square brackets [ ]");
            return new JsonArray();
        }

        return node.AsArray();
    }

    /// <summary>
    /// Reads a list of numbers "[x1, y1, x2, y2, ...]" as positions.
    /// An odd count of numbers is a problem (one Y would be missing).
    /// </summary>
    public List<Position> Positions(string name)
    {
        JsonArray numbers = List(name);
        List<Position> positions = new List<Position>();
        if (numbers.Count % 2 != 0)
        {
            AddProblem(name, "must hold pairs of numbers x, y (it has an odd count of numbers)");
            return positions;
        }

        for (int i = 0; i < numbers.Count; i += 2)
        {
            string listPath = Join(Path, name);
            double x = NumberFrom(numbers[i], listPath + "[" + i + "]", problems);
            double y = NumberFrom(numbers[i + 1], listPath + "[" + (i + 1) + "]", problems);
            positions.Add(new Position(x, y));
        }

        return positions;
    }

    /// <summary>Reads an optional object field. Returns null if it is absent.</summary>
    public JsonObject? OptionalObject(string name)
    {
        if (!source.TryGetPropertyValue(name, out JsonNode? node))
        {
            return null;
        }

        if (node == null || node.GetValueKind() != JsonValueKind.Object)
        {
            AddProblem(name, "must be an object in curly brackets { }");
            return null;
        }

        return node.AsObject();
    }

    /// <summary>
    /// Collects every field NOT in <paramref name="knownNames"/>, as raw text,
    /// so it can be written back unchanged (see ExtraFields).
    /// </summary>
    public ExtraFields Extras(IReadOnlyList<string> knownNames)
    {
        List<KeyValuePair<string, string>> extras = new List<KeyValuePair<string, string>>();
        foreach (KeyValuePair<string, JsonNode?> field in source)
        {
            bool known = false;
            foreach (string knownName in knownNames)
            {
                if (knownName == field.Key)
                {
                    known = true;
                }
            }

            if (!known)
            {
                // A field whose value is null has no node; its raw text is "null".
                // Other values are written back on one line, without the
                // file's original spaces and line breaks (same data, tidier).
                string rawText;
                try
                {
                    rawText = field.Value == null ? "null" : field.Value.ToJsonString(RawTextOptions);
                }
                catch (InvalidOperationException)
                {
                    AddProblem(field.Key, "contains invalid text (a broken \\u escape)");
                    continue;
                }

                extras.Add(new KeyValuePair<string, string>(field.Key, rawText));
            }
        }

        return extras.Count == 0 ? ExtraFields.None : new ExtraFields(extras);
    }

    /// <summary>
    /// The whole object this reader reads, as raw text on one line (to keep
    /// something made by a newer app version unchanged, step 7).
    /// </summary>
    /// <returns>The raw JSON text, or null when it holds invalid text (a problem is then added).</returns>
    public string? WholeRawText()
    {
        try
        {
            return source.ToJsonString(RawTextOptions);
        }
        catch (InvalidOperationException)
        {
            problems.Add(Path + ": contains invalid text (a broken \\u escape)");
            return null;
        }
    }

    /// <summary>One value as raw text on one line (see <see cref="WholeRawText"/>).</summary>
    /// <param name="node">The value; null stands for the JSON value null.</param>
    /// <param name="path">Where it is in the file, for messages.</param>
    /// <param name="problems">Where a problem is added.</param>
    /// <returns>The raw JSON text, or null when it holds invalid text.</returns>
    public static string? RawTextOf(JsonNode? node, string path, List<string> problems)
    {
        try
        {
            return node == null ? "null" : node.ToJsonString(RawTextOptions);
        }
        catch (InvalidOperationException)
        {
            problems.Add(path + ": contains invalid text (a broken \\u escape)");
            return null;
        }
    }

    /// <summary>Reads one finite number from a node, or records a problem and returns 0.</summary>
    public static double NumberFrom(JsonNode? node, string path, List<string> problems)
    {
        // double.IsFinite: JSON cannot hold "infinity", but a huge number such
        // as 1e999 would be read as infinity; we refuse it.
        if (node != null && node.GetValueKind() == JsonValueKind.Number
            && node.AsValue().TryGetValue(out double value) && double.IsFinite(value))
        {
            return value;
        }

        problems.Add(path + ": must be a number");
        return 0;
    }

    private JsonNode? Required(string name)
    {
        if (!source.TryGetPropertyValue(name, out JsonNode? node))
        {
            AddProblem(name, "is missing");
            return null;
        }

        if (node == null)
        {
            AddProblem(name, "must not be null");
            return null;
        }

        return node;
    }

    private void AddProblem(string fieldName, string what)
    {
        problems.Add(Join(Path, fieldName) + ": " + what);
    }
}
