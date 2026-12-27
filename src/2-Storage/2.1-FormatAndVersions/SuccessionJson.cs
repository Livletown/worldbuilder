// SuccessionJson.cs
//
// WHAT: reads and writes the optional "succession" object inside a function
// (format 1.36): the law of succession of the office (SuccessionLaw, subset
// 1.9). Example:
//   { "id": "fn-1", "state": "st-runios", "name": "King of Runios", "head": true,
//     "succession": { "rule": "eldestChild", "sexes": "menOnly", "youngestAge": 14 } }
// "rule" and "sexes" are always written; "outOfWedlock" is left out for
// false, "adopted" for true and "youngestAge" for 0. An office whose law
// nobody chose has no "succession".
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md):
//   - a rule or a choice of sexes that this app does not know (written by a
//     newer app): the whole object is KEPT as it is, and the office counts as
//     one without a law. Following half a law would name a wrong heir;
//   - unknown fields inside a law that the app knows are kept too (Extras);
//   - an age below 0 is refused with the reason.
//
// OLDER APPS: an app of format 1.35 keeps "succession" as an unknown field of
// the function and writes it back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes a function's "succession" object (see the file header).</summary>
internal static class SuccessionJson
{
    /// <summary>The field's name inside a function.</summary>
    public const string Field = "succession";

    private const string Rule = "rule";
    private const string Sexes = "sexes";
    private const string OutOfWedlock = "outOfWedlock";
    private const string Adopted = "adopted";
    private const string YoungestAge = "youngestAge";

    // The words of the file, in the order of the enums. Never change one: old files hold them.
    private static readonly string[] RuleWords =
    {
        "eldestChild", "youngestChild", "closestRelative", "brothersFirst", "eldestOfDynasty", "electedFromDynasty", "electedFromEveryone", "stranger",
    };

    private static readonly string[] SexWords = { "alike", "menFirst", "menOnly", "womenFirst", "womenOnly" };

    private static readonly string[] Known = { Rule, Sexes, OutOfWedlock, Adopted, YoungestAge };

    /// <summary>Writes the object, when the office has a law.</summary>
    /// <param name="writer">The JSON writer, inside the function's object.</param>
    /// <param name="law">The law, or null.</param>
    public static void Write(Utf8JsonWriter writer, SuccessionLaw? law)
    {
        if (law == null)
        {
            return;
        }

        writer.WriteStartObject(Field);
        writer.WriteString(Rule, RuleWords[(int)law.Rule]);
        writer.WriteString(Sexes, SexWords[(int)law.Sexes]);
        if (law.OutOfWedlock)
        {
            writer.WriteBoolean(OutOfWedlock, true);
        }

        if (!law.Adopted)
        {
            writer.WriteBoolean(Adopted, false);
        }

        if (law.YoungestAge != 0)
        {
            writer.WriteNumber(YoungestAge, law.YoungestAge);
        }

        MapJsonWriter.WriteExtras(writer, law.Extras);
        writer.WriteEndObject();
    }

    /// <summary>Reads the object of a function (problems are added for wrong fields).</summary>
    /// <param name="function">The function's fields.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The law; null when there is none, or one that only a newer app knows.</returns>
    public static SuccessionLaw? Read(JsonFieldReader function, List<string> problems)
    {
        JsonObject? source = function.OptionalObject(Field);
        if (source == null)
        {
            return null;
        }

        JsonFieldReader item = new JsonFieldReader(source, JsonFieldReader.Join(function.Path, Field), problems);
        int rule = Array.IndexOf(RuleWords, item.Text(Rule));
        int sexes = Array.IndexOf(SexWords, item.Text(Sexes));
        int youngestAge = item.Has(YoungestAge) ? item.WholeNumber(YoungestAge) : 0;
        if (youngestAge < 0)
        {
            problems.Add(JsonFieldReader.Join(item.Path, YoungestAge) + ": must be 0 or more");
        }

        if (rule < 0 || sexes < 0)
        {
            return null;  // FunctionsJson then keeps the whole object as an unknown field
        }

        return new SuccessionLaw
        {
            Rule = (SuccessionRule)rule,
            Sexes = (SuccessionSexes)sexes,
            OutOfWedlock = item.Has(OutOfWedlock) && item.TrueOrFalse(OutOfWedlock),
            Adopted = !item.Has(Adopted) || item.TrueOrFalse(Adopted),
            YoungestAge = youngestAge,
            Extras = item.Extras(Known),
        };
    }
}
