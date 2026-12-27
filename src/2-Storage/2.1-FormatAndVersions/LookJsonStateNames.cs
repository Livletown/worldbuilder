// LookJsonStateNames.cs
//
// WHAT: another part of the LookJson class ("partial class"): the two fields
// of "look" about short and long names of states (format 1.34,
// StateNameStyle in subset 1.3):
//   "stateNames": "long"      the states' own names (default: "short")
//   "overlordNames": "long"   the overlord's name in brackets (default: "short")
//
// WHY APART: so each file stays short. The rules are those of LookJson.cs:
// a field is written only when it differs from the default, and a newer
// app's word is kept.

using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the look's fields about names of states (see the file header).</summary>
internal static partial class LookJson
{
    private const string StateNamesName = "stateNames";
    private const string OverlordNamesName = "overlordNames";

    // The words written for each choice, in the order of the enum.
    private static readonly string[] StateNameWords = { "short", "long" };

    // Reads the two fields; a missing one takes its default.
    private static StateNameStyle ReadStateNames(JsonFieldReader reader, List<KeyValuePair<string, string>> kept)
    {
        return new StateNameStyle
        {
            Own = (StateNameForm)ReadChoice(reader, StateNamesName, StateNameWords, (int)StateNameStyle.Default.Own, kept),
            Overlord = (StateNameForm)ReadChoice(reader, OverlordNamesName, StateNameWords, (int)StateNameStyle.Default.Overlord, kept),
        };
    }

    // The two fields, each only when it is not the default. The default is
    // not written, so a newer app's word for it, kept in the extras, goes
    // back as it was (see Write).
    private static void WriteStateNames(Utf8JsonWriter writer, StateNameStyle names)
    {
        if (names.Own != StateNameStyle.Default.Own)
        {
            writer.WriteString(StateNamesName, StateNameWords[(int)names.Own]);
        }

        if (names.Overlord != StateNameStyle.Default.Overlord)
        {
            writer.WriteString(OverlordNamesName, StateNameWords[(int)names.Overlord]);
        }
    }

    // True when a kept word of these fields was replaced by a choice made here.
    private static bool StateNameWordReplaced(string field, StateNameStyle names)
    {
        return (field == StateNamesName && names.Own != StateNameStyle.Default.Own)
            || (field == OverlordNamesName && names.Overlord != StateNameStyle.Default.Overlord);
    }
}
