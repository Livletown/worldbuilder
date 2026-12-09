// NotesJson.cs
//
// WHAT: reads and writes the history texts (format 1.25, subset 1.12): the
// optional top-level "historyNotes" object, one entry per date's ID (and
// "start" for the text before the first date). Example:
//   "historyNotes": {
//     "dt-1": { "text": "The king died.\n• Riots in the north",
//               "styles": [ { "from": 4, "length": 4, "bold": true } ] },
//     "start": { "text": "Before the war." } }
// "text" is the plain text ("\n" ends a line; a bullet line starts with
// "• "). "styles" lists its styled parts: "from" (the first character,
// from 0, counting C# characters: StyledSpan.cs), "length", and "bold",
// "italic", "underline" (each left out when false). "styles" is left out
// when the text has no style. Entries are written sorted by key, so the
// same map always gives the same file.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside an entry are KEPT, so a newer app can add
//     fields to a text in a minor version;
//   - unknown fields inside a styled part are IGNORED and not kept (as in
//     ring steps): a part is tidied (joined, cut) when the text is edited,
//     so a field of its own would no longer know which letters it meant.
//     A newer style (a colour, say) must therefore be a field of the entry;
//   - an entry for a date that does not exist is kept: an older app may
//     have deleted the date, and Ctrl+Z or a friend may bring it back;
//   - a part that does not fit in its text, or a wrong field, refuses the
//     file with the reason, like every other wrong field.
//
// OLDER APPS: an app of format 1.24 keeps "historyNotes" as an unknown
// top-level field and writes it back unchanged.

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the history texts (see the file header).</summary>
internal static class NotesJson
{
    private const string TextField = "text";
    private const string StylesField = "styles";
    private const string From = "from";
    private const string Length = "length";
    private const string Bold = "bold";
    private const string Italic = "italic";
    private const string Underline = "underline";

    private static readonly string[] KnownInNote = { TextField, StylesField };

    /// <summary>Writes the "historyNotes" object (left out when there is no text).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="notes">The texts.</param>
    public static void Write(Utf8JsonWriter writer, HistoryNotes notes)
    {
        if (notes.Count == 0)
        {
            return;
        }

        writer.WriteStartObject(FieldNames.HistoryNotes);
        foreach (KeyValuePair<string, RichText> note in notes.All)
        {
            writer.WriteStartObject(note.Key);
            writer.WriteString(TextField, note.Value.Text);
            if (note.Value.Spans.Count > 0)
            {
                writer.WriteStartArray(StylesField);
                foreach (StyledSpan span in note.Value.Spans)
                {
                    WriteSpan(writer, span);
                }

                writer.WriteEndArray();
            }

            MapJsonWriter.WriteExtras(writer, note.Value.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    /// <summary>Reads the "historyNotes" object (no texts when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added (the file is then refused).</param>
    /// <returns>The texts read.</returns>
    public static HistoryNotes Read(JsonFieldReader top, List<string> problems)
    {
        JsonObject? source = top.OptionalObject(FieldNames.HistoryNotes);
        if (source == null)
        {
            return HistoryNotes.Empty;
        }

        List<KeyValuePair<string, RichText>> notes = new List<KeyValuePair<string, RichText>>();
        foreach (KeyValuePair<string, JsonNode?> field in source)
        {
            string path = JsonFieldReader.Join(FieldNames.HistoryNotes, field.Key);
            if (field.Key.Length == 0)
            {
                problems.Add(path + ": a text needs the ID of its date, or \"" + HistoryNotes.BeforeFirstDate + "\"");
                continue;
            }

            if (field.Value == null || field.Value.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            RichText? text = ReadNote(new JsonFieldReader(field.Value.AsObject(), path, problems), problems);
            if (text != null)
            {
                notes.Add(new KeyValuePair<string, RichText>(field.Key, text));
            }
        }

        return HistoryNotes.From(notes);
    }

    private static void WriteSpan(Utf8JsonWriter writer, StyledSpan span)
    {
        writer.WriteStartObject();
        writer.WriteNumber(From, span.Start);
        writer.WriteNumber(Length, span.Length);
        if ((span.Style & TextStyle.Bold) != 0)
        {
            writer.WriteBoolean(Bold, true);
        }

        if ((span.Style & TextStyle.Italic) != 0)
        {
            writer.WriteBoolean(Italic, true);
        }

        if ((span.Style & TextStyle.Underline) != 0)
        {
            writer.WriteBoolean(Underline, true);
        }

        writer.WriteEndObject();
    }

    // One entry; null (with problems added) when it is wrong.
    private static RichText? ReadNote(JsonFieldReader entry, List<string> problems)
    {
        int before = problems.Count;
        string text = entry.Text(TextField);
        List<StyledSpan> spans = new List<StyledSpan>();
        if (entry.Has(StylesField))
        {
            JsonArray list = entry.List(StylesField);
            for (int i = 0; i < list.Count; i++)
            {
                string spanPath = JsonFieldReader.Join(entry.Path, StylesField) + "[" + i + "]";
                StyledSpan? span = ReadSpan(list[i], spanPath, text.Length, problems);
                if (span != null)
                {
                    spans.Add(span);
                }
            }
        }

        if (problems.Count > before)
        {
            return null;
        }

        return new RichText(text, spans, entry.Extras(KnownInNote));
    }

    // One styled part; null when it is wrong (a problem says why) or has no style.
    private static StyledSpan? ReadSpan(JsonNode? node, string path, int textLength, List<string> problems)
    {
        if (node == null || node.GetValueKind() != JsonValueKind.Object)
        {
            problems.Add(path + ": must be an object in curly brackets { }");
            return null;
        }

        int before = problems.Count;
        JsonFieldReader part = new JsonFieldReader(node.AsObject(), path, problems);
        int from = part.WholeNumber(From);
        int length = part.WholeNumber(Length);
        TextStyle style = TextStyle.None;
        style |= OptionalTrue(part, Bold) ? TextStyle.Bold : TextStyle.None;
        style |= OptionalTrue(part, Italic) ? TextStyle.Italic : TextStyle.None;
        style |= OptionalTrue(part, Underline) ? TextStyle.Underline : TextStyle.None;
        if (problems.Count > before)
        {
            return null;
        }

        // "from + length" is worked out in long numbers: two big ints could overflow.
        if (from < 0 || length < 1 || (long)from + length > textLength)
        {
            problems.Add(path + ": the part (from " + from + ", length " + length + ") does not fit in the text of "
                + textLength + " characters");
            return null;
        }

        // A part with no style (every style false) is allowed, and simply means nothing.
        return style == TextStyle.None ? null : new StyledSpan(from, length, style);
    }

    // An optional true/false field: false when it is left out.
    private static bool OptionalTrue(JsonFieldReader part, string name)
    {
        return part.Has(name) && part.TrueOrFalse(name);
    }
}
