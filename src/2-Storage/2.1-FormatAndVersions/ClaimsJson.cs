// ClaimsJson.cs
//
// WHAT: reads and writes the optional "claims" list at the top of a map file
// (format 1.39): who claims an office without holding it (Claim, subset 1.9).
// Example:
//   "claims": [
//     { "id": "cl-1", "character": "ch-hugh", "function": "fn-1", "start": 1100, "end": 1130, "lawful": true } ]
// "id", "character" and "function" are required; "start" and "end" are left out
// when not known, "lawful" for false.
//
// THE SAME RULES AS FOR HOLDINGS (FunctionsJson.cs): unknown fields are kept, a
// claim naming a person or an office that does not exist is kept and ignored, a
// claim that ends before it starts is refused.
//
// OLDER APPS keep the list as an unknown top-level field.

using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the claims of a map file (see the file header).</summary>
internal static class ClaimsJson
{
    private const string CharacterField = "character";
    private const string FunctionField = "function";
    private const string Start = "start";
    private const string End = "end";
    private const string Lawful = "lawful";

    private static readonly string[] Known = { FieldNames.Id, CharacterField, FunctionField, Start, End, Lawful };

    /// <summary>Writes the list (left out when empty).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The book holding the claims.</param>
    public static void Write(Utf8JsonWriter writer, CharacterBook book)
    {
        if (book.Claims.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Claims);
        foreach (Claim claim in book.Claims)
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, claim.Id);
            writer.WriteString(CharacterField, claim.CharacterId);
            writer.WriteString(FunctionField, claim.FunctionId);
            if (claim.Start != null)
            {
                writer.WriteNumber(Start, claim.Start.Value);
            }

            if (claim.End != null)
            {
                writer.WriteNumber(End, claim.End.Value);
            }

            if (claim.IsLawful)
            {
                writer.WriteBoolean(Lawful, true);
            }

            MapJsonWriter.WriteExtras(writer, claim.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    /// <summary>Reads the list (problems are added for wrong fields).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The claims read.</returns>
    public static List<Claim> Read(JsonFieldReader top, List<string> problems)
    {
        List<Claim> claims = new List<Claim>();
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.Claims, problems))
        {
            string id = CharactersJson.RequiredId(item, problems);
            string characterId = FunctionsJson.RequiredLink(item, CharacterField, problems);
            string functionId = FunctionsJson.RequiredLink(item, FunctionField, problems);
            double? start = item.Has(Start) ? item.Number(Start) : null;
            double? end = item.Has(End) ? item.Number(End) : null;
            bool lawful = item.Has(Lawful) && item.TrueOrFalse(Lawful);
            if (id.Length == 0 || characterId.Length == 0 || functionId.Length == 0)
            {
                continue;  // already a problem: the file is refused, nothing is lost
            }

            claims.Add(new Claim(id, characterId, functionId) { Start = start, End = end, IsLawful = lawful, Extras = item.Extras(Known) });
        }

        return claims;
    }

    /// <summary>Adds the rules broken (ClaimRules), named after the list.</summary>
    /// <param name="claims">The claims read.</param>
    /// <param name="problems">Where problems are added.</param>
    public static void AddRuleProblems(IReadOnlyList<Claim> claims, List<string> problems)
    {
        List<string> found = new List<string>();
        ClaimRules.AddProblems(claims, found);
        foreach (string problem in found)
        {
            problems.Add(FieldNames.Claims + ": " + problem);
        }
    }
}
