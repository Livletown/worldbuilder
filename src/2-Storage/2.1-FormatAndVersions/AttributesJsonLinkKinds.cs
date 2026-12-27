// AttributesJsonLinkKinds.cs
//
// WHAT: the part of AttributesJson ("partial class") for one kind of link
// between states (LinkKind.cs in subset 1.3). Example:
//   { "id": "lk-2", "name": "Vassal", "drawnInUpperColour": false,
//     "lowerColour": "stripes", "namedWithUpper": true }
// "lowerColour" (format 1.33) is "stripes" (own colour, striped with the
// upper state's) or "shade" (a shade of the upper state's colour); it is
// left out for the two older ways, which "drawnInUpperColour" tells apart.
// "namedWithUpper" (format 1.33) is left out when false.
//
// WHY "drawnInUpperColour" IS STILL WRITTEN: an app of format 1.32 reads
// only that one. It is false for stripes and shades, so that app shows the
// vassal as a state of its own, and keeps the two new fields unchanged. If
// the user then ticks "drawn in the upper state's colour" there, the file
// says both: the tick is the later choice, so it wins.
//
// A newer app's word for "lowerColour" is kept unchanged as an extra field
// (so this name is not in FieldNames.KnownInLinkKind). It counts as "own
// colour" here, and is written back as long as that is the choice.

using System;
using System.Collections.Generic;
using System.Text.Json;

using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Storage.FormatAndVersions;

internal static partial class AttributesJson
{
    private const string StripesWord = "stripes";
    private const string ShadeWord = "shade";

    private static void WriteLinkKind(Utf8JsonWriter writer, LinkKind kind)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, kind.Id);
        writer.WriteString(FieldNames.Name, kind.Name);
        writer.WriteBoolean(FieldNames.DrawnInUpperColour, kind.DrawnInUpperColour);
        if (kind.Colouring == LinkColouring.OwnColourStriped)
        {
            writer.WriteString(FieldNames.LowerColour, StripesWord);
        }
        else if (kind.Colouring == LinkColouring.UpperShade)
        {
            writer.WriteString(FieldNames.LowerColour, ShadeWord);
        }

        if (kind.NamedWithUpper)
        {
            writer.WriteBoolean(FieldNames.NamedWithUpper, true);
        }

        // The kept fields; a newer app's word for the colour only while this kind keeps its own colour here.
        foreach (KeyValuePair<string, string> field in kind.Extras.All)
        {
            if (field.Key != FieldNames.LowerColour || kind.Colouring == LinkColouring.OwnColour)
            {
                writer.WritePropertyName(field.Key);
                writer.WriteRawValue(field.Value);
            }
        }

        writer.WriteEndObject();
    }

    private static LinkKind ReadLinkKind(JsonFieldReader kind)
    {
        List<string> known = new List<string>(FieldNames.KnownInLinkKind);
        LinkColouring colouring = kind.TrueOrFalse(FieldNames.DrawnInUpperColour) ? LinkColouring.UpperColour : LinkColouring.OwnColour;
        if (colouring == LinkColouring.OwnColour && kind.Has(FieldNames.LowerColour))
        {
            string word = kind.Text(FieldNames.LowerColour);
            if (string.Equals(word, StripesWord, StringComparison.Ordinal))
            {
                colouring = LinkColouring.OwnColourStriped;
            }
            else if (string.Equals(word, ShadeWord, StringComparison.Ordinal))
            {
                colouring = LinkColouring.UpperShade;
            }
        }

        // A word this app does not know stays among the extras (see the file header).
        if (colouring != LinkColouring.OwnColour)
        {
            known.Add(FieldNames.LowerColour);
        }

        bool namedWithUpper = kind.Has(FieldNames.NamedWithUpper) && kind.TrueOrFalse(FieldNames.NamedWithUpper);
        return new LinkKind(kind.Text(FieldNames.Id), kind.Text(FieldNames.Name), colouring, namedWithUpper, kind.Extras(known));
    }
}
