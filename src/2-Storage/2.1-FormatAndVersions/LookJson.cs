// LookJson.cs
//
// WHAT: reads and writes the optional "look" field at the top of a map file
// (format 1.10): how names of regions and borders look (MapLook, subset 1.8).
//   "look": { "showNames": true, "font": "Georgia", "bold": true,
//             "italic": false, "capitals": true, "letterSpacing": 0.15,
//             "shape": "curved", "sizeFactor": 0.9, "smallestPixels": 9,
//             "textColour": "#2B2622", "textOpacity": 0.85,
//             "outlineColour": "#F4F0E6", "outlineWidth": 0.06,
//             "hiddenModes": ["attr-religion"],
//             "borders": "valuesOnly", "valueBorderColour": "#3C3C44",
//             "valueBorderPixels": 1.6, "largerGroupBorders": true,
//             "modeOrder": ["attr-religion", "provinces"],
//             "statePanel": false, "statePanelAttributes": ["at-faith"],
//             "substates": true, "substateDepth": "lowest",
//             "substateAttributes": ["at-system"] }
// "modeOrder" (format 1.21) is the user's own order of the map modes; it is
// written only when the user chose one. "statePanel" and
// "statePanelAttributes" (format 1.22) say whether the state panel is shown
// and which attributes it lists; each is written only when it differs from
// the default (shown; none).
// The three "substate..." fields (format 1.28) are in LookJsonSubstates.cs,
// "stateNames" and "overlordNames" (format 1.34) in LookJsonStateNames.cs.
// Every field inside is optional: a missing one takes the default look's value.
// The field is written only when the look differs from the default, so a map
// whose look was never changed is saved exactly as before.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside "look" are KEPT (MapLook.Extras), so a newer
//     app can add settings in a minor version;
//   - a word this app does not know for "shape", "borders", "substateDepth",
//     "stateNames" or "overlordNames" (a newer app's choice) is also kept as it is, unchanged, and the app uses its default
//     meanwhile: nothing a friend saved is lost (unless the user picks
//     another choice here, which then replaces it);
//   - a number out of range is brought within it (MapLook.Checked), not
//     refused: a look is never worth refusing a whole map for.
// A field of the wrong kind (text instead of a number, for example) is a
// problem, as everywhere else in the file.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the "look" field of a map file (see the file header).</summary>
internal static partial class LookJson
{
    private const string ShowNames = "showNames";
    private const string Font = "font";
    private const string Bold = "bold";
    private const string Italic = "italic";
    private const string Capitals = "capitals";
    private const string LetterSpacing = "letterSpacing";
    private const string Shape = "shape";
    private const string SizeFactor = "sizeFactor";
    private const string SmallestPixels = "smallestPixels";
    private const string TextColour = "textColour";
    private const string TextOpacity = "textOpacity";
    private const string OutlineColour = "outlineColour";
    private const string OutlineWidth = "outlineWidth";
    private const string HiddenModes = "hiddenModes";
    private const string Borders = "borders";
    private const string ValueBorderColour = "valueBorderColour";
    private const string ValueBorderPixels = "valueBorderPixels";
    private const string LargerGroupBorders = "largerGroupBorders";
    private const string ModeOrder = "modeOrder";
    private const string StatePanel = "statePanel";
    private const string StatePanelAttributes = "statePanelAttributes";

    private static readonly string[] KnownFields =
    {
        ShowNames, Font, Bold, Italic, Capitals, LetterSpacing, Shape, SizeFactor, SmallestPixels, TextColour, TextOpacity,
        OutlineColour, OutlineWidth, HiddenModes, Borders, ValueBorderColour, ValueBorderPixels, LargerGroupBorders, ModeOrder,
        StatePanel, StatePanelAttributes, Substates, SubstateDepthName, SubstateAttributes, StateNamesName, OverlordNamesName,
    };

    // The words written for each choice, in the order of the enums.
    private static readonly string[] ShapeWords = { "curved", "straight", "level" };
    private static readonly string[] BorderWords = { "allProvinces", "faintProvinces", "valuesOnly" };

    /// <summary>Reads the field: the default look when the file has none (problems are added for wrong fields).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The look.</returns>
    public static MapLook Read(JsonFieldReader top, List<string> problems)
    {
        JsonObject? source = top.OptionalObject(FieldNames.Look);
        if (source == null)
        {
            return MapLook.Default;
        }

        JsonFieldReader reader = new JsonFieldReader(source, FieldNames.Look, problems);
        MapLook look = MapLook.Default;
        List<KeyValuePair<string, string>> kept = new List<KeyValuePair<string, string>>(reader.Extras(KnownFields).All);
        look = look with
        {
            ShowNames = reader.Has(ShowNames) ? reader.TrueOrFalse(ShowNames) : look.ShowNames,
            FontFamily = reader.Has(Font) ? reader.Text(Font) : look.FontFamily,
            Bold = reader.Has(Bold) ? reader.TrueOrFalse(Bold) : look.Bold,
            Italic = reader.Has(Italic) ? reader.TrueOrFalse(Italic) : look.Italic,
            Capitals = reader.Has(Capitals) ? reader.TrueOrFalse(Capitals) : look.Capitals,
            LetterSpacing = reader.Has(LetterSpacing) ? reader.Number(LetterSpacing) : look.LetterSpacing,
            Shape = (LabelShape)ReadChoice(reader, Shape, ShapeWords, (int)look.Shape, kept),
            SizeFactor = reader.Has(SizeFactor) ? reader.Number(SizeFactor) : look.SizeFactor,
            SmallestPixels = reader.Has(SmallestPixels) ? reader.Number(SmallestPixels) : look.SmallestPixels,
            TextColour = ReadColour(reader, TextColour, look.TextColour, problems),
            TextOpacity = reader.Has(TextOpacity) ? reader.Number(TextOpacity) : look.TextOpacity,
            OutlineColour = ReadColour(reader, OutlineColour, look.OutlineColour, problems),
            OutlineWidth = reader.Has(OutlineWidth) ? reader.Number(OutlineWidth) : look.OutlineWidth,
            HiddenModes = ReadTexts(reader, HiddenModes, problems),
            Borders = (BorderDisplay)ReadChoice(reader, Borders, BorderWords, (int)look.Borders, kept),
            ValueBorderColour = ReadColour(reader, ValueBorderColour, look.ValueBorderColour, problems),
            ValueBorderPixels = reader.Has(ValueBorderPixels) ? reader.Number(ValueBorderPixels) : look.ValueBorderPixels,
            LargerGroupBorders = reader.Has(LargerGroupBorders) ? reader.TrueOrFalse(LargerGroupBorders) : look.LargerGroupBorders,
            ModeOrder = ReadTexts(reader, ModeOrder, problems),
            ShowStatePanel = reader.Has(StatePanel) ? reader.TrueOrFalse(StatePanel) : look.ShowStatePanel,
            StatePanelAttributes = ReadTexts(reader, StatePanelAttributes, problems),
            Substates = ReadSubstates(reader, kept, problems),  // LookJsonSubstates.cs
            StateNames = ReadStateNames(reader, kept),  // LookJsonStateNames.cs
        };

        return (look with { Extras = new ExtraFields(kept) }).Checked();
    }

    /// <summary>Writes the field (nothing when the look is the default one, see the file header).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="look">The look.</param>
    public static void Write(Utf8JsonWriter writer, MapLook look)
    {
        if (look.SameAs(MapLook.Default))
        {
            return;
        }

        writer.WriteStartObject(FieldNames.Look);
        writer.WriteBoolean(ShowNames, look.ShowNames);
        writer.WriteString(Font, look.FontFamily);
        writer.WriteBoolean(Bold, look.Bold);
        writer.WriteBoolean(Italic, look.Italic);
        writer.WriteBoolean(Capitals, look.Capitals);
        writer.WriteNumber(LetterSpacing, look.LetterSpacing);
        bool shapeKept = WriteChoiceUnlessKept(writer, Shape, ShapeWords[(int)look.Shape], (int)look.Shape == (int)MapLook.Default.Shape, look.Extras);
        writer.WriteNumber(SizeFactor, look.SizeFactor);
        writer.WriteNumber(SmallestPixels, look.SmallestPixels);
        writer.WriteString(TextColour, look.TextColour.ToHex());
        writer.WriteNumber(TextOpacity, look.TextOpacity);
        writer.WriteString(OutlineColour, look.OutlineColour.ToHex());
        writer.WriteNumber(OutlineWidth, look.OutlineWidth);
        writer.WriteStartArray(HiddenModes);
        foreach (string mode in look.HiddenModes)
        {
            writer.WriteStringValue(mode);
        }

        writer.WriteEndArray();
        bool bordersKept = WriteChoiceUnlessKept(writer, Borders, BorderWords[(int)look.Borders], look.Borders == MapLook.Default.Borders, look.Extras);
        writer.WriteString(ValueBorderColour, look.ValueBorderColour.ToHex());
        writer.WriteNumber(ValueBorderPixels, look.ValueBorderPixels);
        writer.WriteBoolean(LargerGroupBorders, look.LargerGroupBorders);
        if (look.ModeOrder.Count > 0)
        {
            // Only when the user chose an order (format 1.21): other maps are saved as before.
            writer.WriteStartArray(ModeOrder);
            foreach (string mode in look.ModeOrder)
            {
                writer.WriteStringValue(mode);
            }

            writer.WriteEndArray();
        }
        if (!look.ShowStatePanel)
        {
            // Only when hidden (format 1.22): the panel is shown by default.
            writer.WriteBoolean(StatePanel, false);
        }

        if (look.StatePanelAttributes.Count > 0)
        {
            // Only when the user ticked some (format 1.22).
            writer.WriteStartArray(StatePanelAttributes);
            foreach (string id in look.StatePanelAttributes)
            {
                writer.WriteStringValue(id);
            }

            writer.WriteEndArray();
        }

        WriteSubstates(writer, look.Substates);
        WriteStateNames(writer, look.StateNames);
        foreach (KeyValuePair<string, string> field in look.Extras.All)
        {
            // A kept word whose choice was changed since is replaced (written above).
            bool replaced = (field.Key == Shape && !shapeKept) || (field.Key == Borders && !bordersKept)
                || (field.Key == SubstateDepthName && look.Substates.Depth != SubstateLook.Default.Depth)
                || StateNameWordReplaced(field.Key, look.StateNames);
            if (!replaced)
            {
                writer.WritePropertyName(field.Key);
                writer.WriteRawValue(field.Value);
            }
        }

        writer.WriteEndObject();
    }

    // A choice written as a word. A word this app does not know is kept
    // unchanged in 'kept' (written back as it was) and the default is used.
    private static int ReadChoice(JsonFieldReader reader, string name, string[] words, int fallback, List<KeyValuePair<string, string>> kept)
    {
        if (!reader.Has(name))
        {
            return fallback;
        }

        string word = reader.Text(name);
        int position = Array.IndexOf(words, word);
        if (position >= 0)
        {
            return position;
        }

        if (word.Length > 0)
        {
            kept.Add(new KeyValuePair<string, string>(name, JsonSerializer.Serialize(word)));
        }

        return fallback;
    }

    // Writes a choice, unless a newer app's word for it is kept and the
    // choice was not changed since (it is still the default the app used in
    // its place): that word then goes back as it was. Returns true when the
    // kept word is written back. Limit: choosing the default again on purpose
    // also brings the kept word back.
    private static bool WriteChoiceUnlessKept(Utf8JsonWriter writer, string name, string word, bool isDefault, ExtraFields extras)
    {
        if (isDefault && extras.TryGet(name, out _))
        {
            return true;
        }

        writer.WriteString(name, word);
        return false;
    }

    private static MapColour ReadColour(JsonFieldReader reader, string name, MapColour fallback, List<string> problems)
    {
        if (!reader.Has(name))
        {
            return fallback;
        }

        string text = reader.Text(name);
        if (MapColour.TryParse(text, out MapColour colour))
        {
            return colour;
        }

        problems.Add(JsonFieldReader.Join(reader.Path, name) + ": '" + text + "' must be a colour such as \"#2B2622\".");
        return fallback;
    }

    private static List<string> ReadTexts(JsonFieldReader reader, string name, List<string> problems)
    {
        List<string> texts = new List<string>();
        if (!reader.Has(name))
        {
            return texts;
        }

        JsonArray list = reader.List(name);
        for (int i = 0; i < list.Count; i++)
        {
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.String)
            {
                problems.Add(JsonFieldReader.Join(reader.Path, name) + "[" + i + "]: must be text in quotes");
                continue;
            }

            texts.Add(node.GetValue<string>());
        }

        return texts;
    }
}
