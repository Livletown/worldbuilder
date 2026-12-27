// JsonFieldReaderRaw.cs
//
// WHAT: the part of JsonFieldReader ("partial class": one class written in
// several files) that turns JSON back into raw text, to keep things made
// by a newer app version unchanged (step 7: attributes of an unknown kind
// and their values).
//
// WHY A SECOND FILE: JsonFieldReader.cs would otherwise pass the 300-line
// limit of the rules (CLAUDE.md, rule 5).

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Raw text helpers of <see cref="JsonFieldReader"/> (see the file header).</summary>
internal sealed partial class JsonFieldReader
{
    /// <summary>
    /// Another reader of the same object, whose problems go to another list
    /// (to try reading something before knowing if this app understands it).
    /// </summary>
    /// <param name="otherProblems">Where its problems are added.</param>
    /// <returns>The new reader.</returns>
    public JsonFieldReader WithProblems(List<string> otherProblems)
    {
        return new JsonFieldReader(source, Path, otherProblems);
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
}
