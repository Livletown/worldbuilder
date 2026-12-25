// FlagsJson.cs
//
// WHAT: reads and writes the flags of states (format 1.20, subset 1.9,
// StateFlag.cs): the optional top-level "flags" list, one entry per flag
// of one state from one start. Example:
//   "flags": [
//     { "state": "st-1", "file": "flag-3f9a0c1d2e4b.svg" },
//     { "state": "st-1", "from": 1300, "file": "flag-0b1c2d3e4f5a.png" } ]
// "from" is left out for "from the start". "file" is the picture's plain
// file name, in the map file's own folder (the pictures themselves are
// written and read by subset 2.2, PictureFiles.cs).
//
// WHY ONE TOP-LEVEL LIST (and not "flags" inside each state): the states
// live inside the States attributes, whose layout older apps check; a
// separate list keeps the states as they were, and an older app keeps the
// whole list as an unknown top-level field (as for "stateValues").
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside a flag are KEPT, so a newer app can add fields
//     in a minor version;
//   - a flag naming a state that does not exist is kept and ignored (an
//     older app may have removed the state while keeping this list);
//   - a "file" that is not a plain .svg, .png or .jpg name (a folder, "..",
//     a device name: StateFlag.IsFlagFileName), or two flags of one state
//     with the same start: the file is refused with the reason, so a map
//     can never make the app read a file outside its own folder.
//
// OLDER APPS: an app of format 1.19 keeps "flags" as an unknown top-level
// field and writes it back unchanged (it does not copy the pictures when
// saving elsewhere, a known limit of older apps).

using System;
using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the flags of states (see the file header).</summary>
internal static class FlagsJson
{
    private const string StateField = "state";
    private const string From = "from";
    private const string FileField = "file";

    private static readonly string[] KnownInFlag = { StateField, From, FileField };

    /// <summary>Writes the "flags" list (left out when empty).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The book holding the flags.</param>
    public static void Write(Utf8JsonWriter writer, CharacterBook book)
    {
        if (book.Flags.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Flags);
        foreach (StateFlag flag in book.Flags)
        {
            writer.WriteStartObject();
            writer.WriteString(StateField, flag.StateId);
            if (flag.From != null)
            {
                writer.WriteNumber(From, flag.From.Value);
            }

            writer.WriteString(FileField, flag.FileName);
            MapJsonWriter.WriteExtras(writer, flag.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    /// <summary>Reads the "flags" list (empty when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The flags read (wrong ones are left out; problems say why, so the file is refused).</returns>
    public static List<StateFlag> Read(JsonFieldReader top, List<string> problems)
    {
        List<StateFlag> flags = new List<StateFlag>();
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.Flags, problems))
        {
            StateFlag? flag = ReadFlag(item, problems);
            if (flag != null)
            {
                flags.Add(flag);
            }
        }

        return flags;
    }

    /// <summary>Adds the rule's problems (StateFlagRules: two flags of one state with one start), named after the list.</summary>
    /// <param name="flags">The flags read.</param>
    /// <param name="problems">Where problems are added.</param>
    public static void AddRuleProblems(List<StateFlag> flags, List<string> problems)
    {
        List<string> flagProblems = new List<string>();
        StateFlagRules.AddProblems(flags, flagProblems);
        foreach (string problem in flagProblems)
        {
            problems.Add(FieldNames.Flags + ": " + problem);
        }
    }

    private static StateFlag? ReadFlag(JsonFieldReader entry, List<string> problems)
    {
        int before = problems.Count;
        string stateId = "";
        if (!entry.Has(StateField))
        {
            problems.Add(JsonFieldReader.Join(entry.Path, StateField) + ": is missing");
        }
        else
        {
            stateId = CharactersJson.ReadOptionalId(entry, StateField, problems) ?? "";
        }

        double? from = entry.Has(From) ? entry.Number(From) : null;
        string fileName = entry.Text(FileField);
        if (problems.Count > before)
        {
            return null;
        }

        if (!StateFlag.IsFlagFileName(fileName))
        {
            problems.Add(JsonFieldReader.Join(entry.Path, FileField) + ": '" + fileName
                + "' is not a plain .svg, .png or .jpg file name (no folders allowed)");
            return null;
        }

        return new StateFlag(stateId, from, fileName) { Extras = entry.Extras(KnownInFlag) };
    }
}
