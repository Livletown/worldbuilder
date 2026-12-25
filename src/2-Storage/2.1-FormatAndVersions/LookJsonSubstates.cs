// LookJsonSubstates.cs
//
// WHAT: another part of the LookJson class ("partial class"): the three
// fields of "look" about the names of substates (format 1.28, SubstateLook
// in subset 1.8):
//   "substates": true               the names are written (default: no)
//   "substateDepth": "lowest"       or "next", the default
//   "substateAttributes": ["at-1"]  state attributes under each name (default: none)
//
// WHY APART: so each file stays short. The rules are those of LookJson.cs:
// a field is written only when it differs from the default, and a newer
// app's word for "substateDepth" is kept.

using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the substates' fields of the look (see the file header).</summary>
internal static partial class LookJson
{
    private const string Substates = "substates";
    private const string SubstateDepthName = "substateDepth";
    private const string SubstateAttributes = "substateAttributes";

    // The words written for each choice, in the order of the enum.
    private static readonly string[] SubstateDepthWords = { "next", "lowest" };

    // Reads the three fields; a missing one takes its default.
    private static SubstateLook ReadSubstates(JsonFieldReader reader, List<KeyValuePair<string, string>> kept, List<string> problems)
    {
        return new SubstateLook
        {
            Shown = reader.Has(Substates) && reader.TrueOrFalse(Substates),
            Depth = (SubstateDepth)ReadChoice(reader, SubstateDepthName, SubstateDepthWords, (int)SubstateLook.Default.Depth, kept),
            Attributes = ReadTexts(reader, SubstateAttributes, problems),
        };
    }

    // The substates' three fields (format 1.28), each only when it is not the
    // default. The default depth is not written, so a newer app's word for it,
    // kept in the extras, goes back as it was (see Write).
    private static void WriteSubstates(Utf8JsonWriter writer, SubstateLook substates)
    {
        if (substates.Shown)
        {
            writer.WriteBoolean(Substates, true);
        }

        if (substates.Depth != SubstateLook.Default.Depth)
        {
            writer.WriteString(SubstateDepthName, SubstateDepthWords[(int)substates.Depth]);
        }

        if (substates.Attributes.Count > 0)
        {
            writer.WriteStartArray(SubstateAttributes);
            foreach (string id in substates.Attributes)
            {
                writer.WriteStringValue(id);
            }

            writer.WriteEndArray();
        }
    }
}
