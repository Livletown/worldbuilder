// CartographyJson.cs
//
// WHAT: writes and reads the Cartography layer (format 1.31):
//   "cartography": { "shown": true, "paper": "parchment", ...,
//     "drawings": [
//       { "id": "dw-1", "type": "symbol", "kind": "mountain", "x": 10, "y": 20, "size": 25, "variant": 3 },
//       { "id": "dw-2", "type": "line", "kind": "road", "size": 25, "points": [0, 0, 10, 5] },
//       { "id": "dw-3", "type": "text", "text": "Sea", "style": "italic", "x": 5, "y": 5, "size": 9 } ] }
//
// WHY ONE LINE PER DRAWING: a map may hold thousands of trees. On one line
// each, the file stays short enough to be read by a person.
//
// WHY A KIND THIS APP DOES NOT KNOW IS KEPT: a map with a "dragon" made by a
// newer app still opens; the dragon is only not drawn, and is saved again.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Writes and reads the Cartography layer (see the file header).</summary>
internal static class CartographyJson
{
    private const string Drawings = "drawings";
    private const string TypeField = "type";
    private const string KindField = "kind";
    private const string SizeField = "size";
    private const string Variant = "variant";
    private const string Mirrored = "mirrored";
    private const string PointsField = "points";
    private const string TextField = "text";
    private const string StyleField = "style";
    private const string AngleField = "angle";
    private const string Bend = "bend";
    private const string Spacing = "spacing";
    private const string Picture = "picture";
    private const string HeightField = "height";
    private const string Colour = "colour";
    private const string Filled = "filled";
    private const string Symbol = "symbol";
    private const string Line = "line";

    private static readonly string[] KnownInSymbol = { FieldNames.Id, TypeField, KindField, FieldNames.X, FieldNames.Y, SizeField, Variant, Mirrored, Picture, HeightField };
    private static readonly string[] KnownInLine = { FieldNames.Id, TypeField, KindField, SizeField, PointsField, Colour, Filled };
    private static readonly string[] KnownInText = { FieldNames.Id, TypeField, TextField, StyleField, FieldNames.X, FieldNames.Y, SizeField, AngleField, Bend, Spacing };
    private static readonly string[] LetterWords = { "roman", "italic", "gothic" };

    /// <summary>Writes the "cartography" object (left out when the layer was never used).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The layer.</param>
    public static void Write(Utf8JsonWriter writer, CartographyBook book)
    {
        if (book.IsDefault)
        {
            return;
        }

        writer.WriteStartObject(FieldNames.Cartography);
        CartographyLookJson.Write(writer, book.Look);
        writer.WriteStartArray(Drawings);
        foreach (Drawing drawing in book.Drawings)
        {
            writer.WriteRawValue(OnOneLine(drawing));
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>Reads the "cartography" object (an unused layer when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added (the file is then refused).</param>
    /// <returns>The layer.</returns>
    public static CartographyBook Read(JsonFieldReader top, List<string> problems)
    {
        JsonObject? source = top.OptionalObject(FieldNames.Cartography);
        if (source == null)
        {
            return CartographyBook.Empty;
        }

        JsonFieldReader layer = new JsonFieldReader(source, FieldNames.Cartography, problems);
        CartographyLook look = CartographyLookJson.Read(layer, Drawings);
        List<Drawing> drawings = new List<Drawing>();
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        JsonArray list = layer.Has(Drawings) ? layer.List(Drawings) : new JsonArray();
        for (int i = 0; i < list.Count; i++)
        {
            string path = JsonFieldReader.Join(FieldNames.Cartography, Drawings) + "[" + i + "]";
            if (list[i] == null || list[i]!.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            int before = problems.Count;
            Drawing? drawing = ReadDrawing(new JsonFieldReader(list[i]!.AsObject(), path, problems), problems);
            if (drawing == null || problems.Count > before)
            {
                continue;
            }

            if (!ids.Add(drawing.Id))
            {
                problems.Add(path + ": the ID '" + drawing.Id + "' is used twice");
                continue;
            }

            drawings.Add(drawing);
        }

        return new CartographyBook(look, drawings);
    }

    private static string OnOneLine(Drawing drawing)
    {
        using MemoryStream buffer = new MemoryStream();
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, drawing.Id);
            switch (drawing)
            {
                case DrawnSymbol symbol:
                    writer.WriteString(TypeField, Symbol);
                    writer.WriteString(KindField, symbol.Kind);
                    WritePlace(writer, symbol.Place, symbol.Size);
                    writer.WriteNumber(Variant, symbol.Variant);
                    if (symbol.Mirrored)
                    {
                        writer.WriteBoolean(Mirrored, true);
                    }

                    if (symbol.PictureFile != null)
                    {
                        writer.WriteString(Picture, symbol.PictureFile);  // format 1.32
                        writer.WriteNumber(HeightField, symbol.PictureHeight);
                    }

                    break;
                case DrawnLine line:
                    writer.WriteString(TypeField, Line);
                    writer.WriteString(KindField, line.Kind);
                    writer.WriteNumber(SizeField, line.Size);
                    MapJsonWriter.WritePositions(writer, PointsField, line.Points);
                    if (line.Colour != null)
                    {
                        writer.WriteString(Colour, line.Colour);  // format 1.32
                    }

                    if (line.Filled)
                    {
                        writer.WriteBoolean(Filled, true);
                    }

                    break;
                case DrawnText text:
                    writer.WriteString(TypeField, TextField);
                    writer.WriteString(TextField, text.Text);
                    writer.WriteString(StyleField, LetterWords[(int)text.Style]);
                    WritePlace(writer, text.Place, text.Size);
                    WriteUnlessZero(writer, AngleField, text.Angle);
                    WriteUnlessZero(writer, Bend, text.Bend);
                    WriteUnlessZero(writer, Spacing, text.Spacing);
                    break;
                default:
                    throw new ArgumentException("A new type of drawing has no way to be written yet.", nameof(drawing));
            }

            MapJsonWriter.WriteExtras(writer, drawing.Extras);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static void WritePlace(Utf8JsonWriter writer, Position place, double size)
    {
        writer.WriteNumber(FieldNames.X, place.X);
        writer.WriteNumber(FieldNames.Y, place.Y);
        writer.WriteNumber(SizeField, size);
    }

    private static void WriteUnlessZero(Utf8JsonWriter writer, string name, double value)
    {
        if (value != 0)
        {
            writer.WriteNumber(name, value);
        }
    }

    private static Drawing? ReadDrawing(JsonFieldReader entry, List<string> problems)
    {
        string id = entry.Text(FieldNames.Id);
        string type = entry.Text(TypeField);
        double size = entry.Number(SizeField);
        if (entry.Has(FieldNames.Id) && id.Length == 0)
        {
            entry.AddProblem(FieldNames.Id, "must not be empty");
        }

        if (entry.Has(SizeField) && !(size > 0))
        {
            entry.AddProblem(SizeField, "must be greater than 0");
        }

        switch (type)
        {
            case Symbol:
                return ReadSymbol(entry, id, size);
            case Line:
                List<Position> points = entry.Positions(PointsField);
                if (points.Count < 2)
                {
                    problems.Add(entry.Path + ": a line needs at least two points");
                    return null;
                }

                return new DrawnLine(id, entry.Text(KindField), points, size, entry.Extras(KnownInLine))
                {
                    Colour = entry.Has(Colour) ? entry.Text(Colour) : null,
                    Filled = entry.Has(Filled) && entry.TrueOrFalse(Filled),
                };
            case TextField:
                int style = CartographyLookJson.WordAt(entry, StyleField, LetterWords, 0);
                return new DrawnText(id, entry.Text(TextField), (LetterStyle)style, ReadPlace(entry), size,
                    OptionalNumber(entry, AngleField), OptionalNumber(entry, Bend), OptionalNumber(entry, Spacing), entry.Extras(KnownInText));
            default:
                problems.Add(entry.Path + ": \"type\" must be \"symbol\", \"line\" or \"text\"");
                return null;
        }
    }

    private static DrawnSymbol ReadSymbol(JsonFieldReader entry, string id, double size)
    {
        DrawnSymbol symbol = new DrawnSymbol(id, entry.Text(KindField), ReadPlace(entry), size, entry.WholeNumber(Variant),
            entry.Has(Mirrored) && entry.TrueOrFalse(Mirrored), entry.Extras(KnownInSymbol));
        if (!entry.Has(Picture))
        {
            return symbol;
        }

        // The user's own picture (format 1.32). Its name becomes part of a path, so it is checked.
        string file = entry.Text(Picture);
        double height = entry.Has(HeightField) ? entry.Number(HeightField) : 1;
        if (!OwnPicture.IsFileName(file))
        {
            entry.AddProblem(Picture, "must be the name of a .png, .jpg or .jpeg file, without a folder");
        }

        if (!(height > 0))
        {
            entry.AddProblem(HeightField, "must be greater than 0");
        }

        return symbol with { PictureFile = file, PictureHeight = height };
    }

    private static Position ReadPlace(JsonFieldReader entry)
    {
        return new Position(entry.Number(FieldNames.X), entry.Number(FieldNames.Y));
    }

    private static double OptionalNumber(JsonFieldReader entry, string name)
    {
        return entry.Has(name) ? entry.Number(name) : 0;
    }
}
