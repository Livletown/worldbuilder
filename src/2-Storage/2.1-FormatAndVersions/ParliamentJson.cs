// ParliamentJson.cs
//
// WHAT: reads and writes the optional "parliament" object inside a
// function (format 1.23): how its parliament view looks (ParliamentLook,
// subset 1.9). Example:
//   { "id": "fn-2", "state": "st-runios", "name": "Council", "seats": 12,
//     "parliament": { "layout": "rows", "rows": 3, "seatShape": "square", "colourBy": "value:at-faith" } }
// Each field is left out when it has its usual value ("hemicycle", 0 =
// automatic rows, "round", "" = the app's colouring), and the whole object
// is left out when all are, so files of functions nobody customised do not
// change.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md):
//   - a layout, a seat shape or a colouring this app does not know (written
//     by a newer app) is KEPT as text, drawn as a half circle with round
//     seats meanwhile, and written back unchanged;
//   - unknown fields inside "parliament" are kept too (Extras);
//   - rows below 0 or above 50, and empty texts, are refused with the reason.
//
// OLDER APPS: an app of format 1.22 keeps "parliament" as an unknown field
// of the function and writes it back unchanged.

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes a function's "parliament" object (see the file header).</summary>
internal static class ParliamentJson
{
    /// <summary>The field's name inside a function.</summary>
    public const string Field = "parliament";

    private const string Layout = "layout";
    private const string Rows = "rows";
    private const string SeatShape = "seatShape";
    private const string ColourBy = "colourBy";

    private static readonly string[] Known = { Layout, Rows, SeatShape, ColourBy };

    /// <summary>Writes the object, unless the look is the usual one.</summary>
    /// <param name="writer">The JSON writer, inside the function's object.</param>
    /// <param name="look">The function's parliament look.</param>
    public static void Write(Utf8JsonWriter writer, ParliamentLook look)
    {
        if (look.IsDefault)
        {
            return;
        }

        writer.WriteStartObject(Field);
        if (look.Layout != ParliamentLook.Hemicycle)
        {
            writer.WriteString(Layout, look.Layout);
        }

        if (look.Rows != 0)
        {
            writer.WriteNumber(Rows, look.Rows);
        }

        if (look.SeatShape != ParliamentLook.RoundSeats)
        {
            writer.WriteString(SeatShape, look.SeatShape);
        }

        if (look.ColourBy.Length > 0)
        {
            writer.WriteString(ColourBy, look.ColourBy);
        }

        MapJsonWriter.WriteExtras(writer, look.Extras);
        writer.WriteEndObject();
    }

    /// <summary>Reads the object of a function (the usual look when it is missing; problems are added for wrong fields).</summary>
    /// <param name="function">The function's fields.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The look.</returns>
    public static ParliamentLook Read(JsonFieldReader function, List<string> problems)
    {
        JsonObject? source = function.OptionalObject(Field);
        if (source == null)
        {
            return ParliamentLook.Default;
        }

        JsonFieldReader item = new JsonFieldReader(source, JsonFieldReader.Join(function.Path, Field), problems);
        string layout = TextOr(item, Layout, ParliamentLook.Hemicycle, problems);
        string shape = TextOr(item, SeatShape, ParliamentLook.RoundSeats, problems);
        string colourBy = item.Has(ColourBy) ? item.Text(ColourBy).Trim() : "";
        int rows = item.Has(Rows) ? item.WholeNumber(Rows) : 0;
        if (rows < 0 || rows > ParliamentLook.MostRows)
        {
            problems.Add(JsonFieldReader.Join(item.Path, Rows) + ": must be between 0 (automatic) and " + ParliamentLook.MostRows);
            rows = 0;
        }

        return new ParliamentLook
        {
            Layout = layout,
            Rows = rows,
            SeatShape = shape,
            ColourBy = colourBy,
            Extras = item.Extras(Known),
        };
    }

    // An optional text that must not be empty when present; the usual value when missing.
    private static string TextOr(JsonFieldReader item, string name, string usual, List<string> problems)
    {
        if (!item.Has(name))
        {
            return usual;
        }

        string text = item.Text(name).Trim();
        if (text.Length == 0)
        {
            problems.Add(JsonFieldReader.Join(item.Path, name) + ": must not be empty");
            return usual;
        }

        return text;
    }
}
