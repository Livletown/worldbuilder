// FunctionsJson.cs
//
// WHAT: reads and writes the optional "functions" and "holdings" lists at
// the top of a map file (format 1.15, functions of states, subset 1.9). Example:
//   "functions": [
//     { "id": "fn-1", "state": "st-runios", "name": "King of Runios", "head": true },
//     { "id": "fn-2", "state": "st-runios", "name": "Council", "seats": 12 } ],
//   "holdings": [
//     { "id": "hd-1", "character": "ch-robert", "function": "fn-1", "start": 1000, "end": 1050 },
//     { "id": "hd-2", "character": "ch-hugh", "function": "fn-1", "start": 1050 } ]
// "id", "state", "character" and "function" are required; "seats" is left
// out for 1, "head" for false, "start" and "end" when not known. A
// function may also hold a "parliament" object (format 1.24): how its
// parliament view looks (ParliamentJson.cs), and a "succession" object
// (format 1.36): its law of succession (SuccessionJson.cs).
// Since format 1.38, "numbersNames" (true or false) says whether holders of the
// same name are numbered, Harold I and Harold II; left out while the user has not
// chosen. In a holding, "regnalNumber" is the number set by hand: 2 for
// Harold II, 0 for no number; left out when the app counts (RegnalNumbers.cs).
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside a function or a holding are KEPT (Extras), so
//     a newer app can add fields in a minor version;
//   - a holding naming a character or a function that does not exist, and
//     a function naming a state that does not exist, are KEPT and ignored,
//     not refused: an older app (1.14) keeps these lists unchanged while
//     its user removes people or states (FunctionRules.cs);
//   - two heads of the same state, a holding that ends before it starts,
//     seats below 1: the file is refused with the reason.
//
// OLDER APPS: an app of format 1.14 keeps both lists as unknown top-level
// fields and writes them back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the functions and holdings of a map file (see the file header).</summary>
internal static class FunctionsJson
{
    private const string StateField = "state";
    private const string Seats = "seats";
    private const string Head = "head";
    private const string CharacterField = "character";
    private const string FunctionField = "function";
    private const string Start = "start";
    private const string End = "end";
    private const string NumbersNames = "numbersNames";
    private const string RegnalNumber = "regnalNumber";

    private static readonly string[] KnownInFunction = { FieldNames.Id, StateField, FieldNames.Name, Seats, Head, ParliamentJson.Field, NumbersNames, SuccessionJson.Field };

    // A law of succession that only a newer app knows is not read: it then counts as an unknown field.
    private static readonly string[] KnownWithoutLaw = { FieldNames.Id, StateField, FieldNames.Name, Seats, Head, ParliamentJson.Field, NumbersNames };

    private static readonly string[] KnownInHolding = { FieldNames.Id, CharacterField, FunctionField, Start, End, RegnalNumber };

    /// <summary>Writes the two lists (each left out when empty).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The book holding the functions and holdings.</param>
    public static void Write(Utf8JsonWriter writer, CharacterBook book)
    {
        if (book.Functions.Count > 0)
        {
            writer.WriteStartArray(FieldNames.Functions);
            foreach (StateFunction function in book.Functions)
            {
                writer.WriteStartObject();
                writer.WriteString(FieldNames.Id, function.Id);
                writer.WriteString(StateField, function.StateId);
                CharactersJson.WriteOptionalText(writer, FieldNames.Name, function.Name.Length > 0 ? function.Name : null);
                if (function.Seats != 1)
                {
                    writer.WriteNumber(Seats, function.Seats);
                }

                if (function.IsHeadOfState)
                {
                    writer.WriteBoolean(Head, true);
                }

                ParliamentJson.Write(writer, function.Parliament);  // format 1.24, left out when usual
                SuccessionJson.Write(writer, function.Law);  // format 1.36, left out when none
                if (function.NumbersNamesChoice != null)
                {
                    writer.WriteBoolean(NumbersNames, function.NumbersNamesChoice.Value);
                }

                MapJsonWriter.WriteExtras(writer, function.Extras);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        if (book.Holdings.Count > 0)
        {
            writer.WriteStartArray(FieldNames.Holdings);
            foreach (Holding holding in book.Holdings)
            {
                WriteHolding(writer, holding);
            }

            writer.WriteEndArray();
        }
    }

    /// <summary>Reads the functions list (problems are added for wrong fields).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The functions read.</returns>
    public static List<StateFunction> ReadFunctions(JsonFieldReader top, List<string> problems)
    {
        List<StateFunction> functions = new List<StateFunction>();
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.Functions, problems))
        {
            string id = CharactersJson.RequiredId(item, problems);
            string stateId = RequiredLink(item, StateField, problems);
            int seats = item.Has(Seats) ? item.WholeNumber(Seats) : 1;
            if (seats < 1)
            {
                problems.Add(JsonFieldReader.Join(item.Path, Seats) + ": must be 1 or more");
            }

            bool head = item.Has(Head) && item.TrueOrFalse(Head);
            ParliamentLook parliament = ParliamentJson.Read(item, problems);
            SuccessionLaw? law = SuccessionJson.Read(item, problems);
            if (id.Length == 0 || stateId.Length == 0 || seats < 1)
            {
                continue;  // already a problem: the file is refused, nothing is lost
            }

            functions.Add(new StateFunction(id, stateId, CharactersJson.OptionalText(item, FieldNames.Name))
            {
                Seats = seats,
                IsHeadOfState = head,
                Parliament = parliament,
                Law = law,
                NumbersNamesChoice = item.Has(NumbersNames) ? item.TrueOrFalse(NumbersNames) : null,
                Extras = item.Extras(law == null ? KnownWithoutLaw : KnownInFunction),
            });
        }

        return functions;
    }

    /// <summary>Reads the holdings list (problems are added for wrong fields).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The holdings read.</returns>
    public static List<Holding> ReadHoldings(JsonFieldReader top, List<string> problems)
    {
        List<Holding> holdings = new List<Holding>();
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.Holdings, problems))
        {
            string id = CharactersJson.RequiredId(item, problems);
            string characterId = RequiredLink(item, CharacterField, problems);
            string functionId = RequiredLink(item, FunctionField, problems);
            double? start = item.Has(Start) ? item.Number(Start) : null;
            double? end = item.Has(End) ? item.Number(End) : null;
            int? regnalNumber = item.Has(RegnalNumber) ? item.WholeNumber(RegnalNumber) : null;
            bool numberFits = regnalNumber == null || (regnalNumber >= 0 && regnalNumber <= RomanNumbers.Largest);
            if (!numberFits)
            {
                problems.Add(JsonFieldReader.Join(item.Path, RegnalNumber) + ": must be from 0 to " + RomanNumbers.Largest);
            }

            if (id.Length == 0 || characterId.Length == 0 || functionId.Length == 0 || !numberFits)
            {
                continue;
            }

            holdings.Add(new Holding(id, characterId, functionId)
            {
                Start = start,
                End = end,
                RegnalNumber = regnalNumber,
                Extras = item.Extras(KnownInHolding),
            });
        }

        return holdings;
    }

    private static void WriteHolding(Utf8JsonWriter writer, Holding holding)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, holding.Id);
        writer.WriteString(CharacterField, holding.CharacterId);
        writer.WriteString(FunctionField, holding.FunctionId);
        if (holding.Start != null)
        {
            writer.WriteNumber(Start, holding.Start.Value);
        }

        if (holding.End != null)
        {
            writer.WriteNumber(End, holding.End.Value);
        }

        if (holding.RegnalNumber != null)
        {
            writer.WriteNumber(RegnalNumber, holding.RegnalNumber.Value);
        }

        MapJsonWriter.WriteExtras(writer, holding.Extras);
        writer.WriteEndObject();
    }

    // A required ID naming something else (a state, a character, a function): "" and a problem when missing or empty.
    internal static string RequiredLink(JsonFieldReader item, string name, List<string> problems)
    {
        if (!item.Has(name))
        {
            problems.Add(JsonFieldReader.Join(item.Path, name) + ": is missing");
            return "";
        }

        return CharactersJson.ReadOptionalId(item, name, problems) ?? "";
    }
}
