// CartographyLookJson.cs
//
// WHAT: writes and reads the look of the Cartography layer (format 1.31), at
// the start of the "cartography" object: "shown", "paper", "ink", "coloured",
// "coast", "sea", "mapStrength", "frame", "windLines", "inkFeatures",
// "unitSize", "waterAttribute", "waterValue".
//
// A field left out means its usual value (CartographyLook.Default), so a file
// written by hand may be short.

using System;
using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Cartography;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Writes and reads the look of the Cartography layer (see the file header).</summary>
internal static class CartographyLookJson
{
    private const string Shown = "shown";
    private const string Paper = "paper";
    private const string Ink = "ink";
    private const string Coloured = "coloured";
    private const string Coast = "coast";
    private const string Sea = "sea";
    private const string MapStrength = "mapStrength";
    private const string Frame = "frame";
    private const string WindLines = "windLines";
    private const string InkFeatures = "inkFeatures";
    private const string UnitSize = "unitSize";
    private const string WaterAttribute = "waterAttribute";
    private const string WaterValue = "waterValue";

    // The words written for each choice, in the order of the enums.
    private static readonly string[] PaperWords = { "parchment", "white" };
    private static readonly string[] InkWords = { "brown", "black" };
    private static readonly string[] CoastWords = { "plain", "levelLines", "strokes", "ripples" };
    private static readonly string[] SeaWords = { "plain", "waves", "dots" };
    private static readonly string[] FrameWords = { "none", "plain", "degrees", "ornate" };

    /// <summary>Writes the look's fields into the open "cartography" object.</summary>
    /// <param name="writer">The JSON writer.</param>
    /// <param name="look">The look.</param>
    public static void Write(Utf8JsonWriter writer, CartographyLook look)
    {
        writer.WriteBoolean(Shown, look.Shown);
        writer.WriteString(Paper, PaperWords[(int)look.Paper]);
        writer.WriteString(Ink, InkWords[(int)look.Ink]);
        writer.WriteBoolean(Coloured, look.Coloured);
        writer.WriteString(Coast, CoastWords[(int)look.Coast]);
        writer.WriteString(Sea, SeaWords[(int)look.Sea]);
        writer.WriteNumber(MapStrength, look.MapStrength);
        writer.WriteString(Frame, FrameWords[(int)look.Frame]);
        writer.WriteBoolean(WindLines, look.WindLines);
        writer.WriteBoolean(InkFeatures, look.InkFeatures);
        writer.WriteNumber(UnitSize, look.UnitSize);
        if (look.WaterAttributeId != null)
        {
            writer.WriteString(WaterAttribute, look.WaterAttributeId);
        }

        if (look.WaterValueId != null)
        {
            writer.WriteString(WaterValue, look.WaterValueId);
        }

        MapJsonWriter.WriteExtras(writer, look.Extras);
    }

    /// <summary>Reads the look's fields.</summary>
    /// <param name="layer">The "cartography" object (wrong fields are added to its problems).</param>
    /// <param name="drawingsField">The name of the field that holds the drawings: known, but read elsewhere.</param>
    /// <returns>The look.</returns>
    public static CartographyLook Read(JsonFieldReader layer, string drawingsField)
    {
        CartographyLook usual = CartographyLook.Default;
        return new CartographyLook
        {
            Shown = Flag(layer, Shown, usual.Shown),
            Paper = (PaperChoice)WordAt(layer, Paper, PaperWords, (int)usual.Paper),
            Ink = (InkChoice)WordAt(layer, Ink, InkWords, (int)usual.Ink),
            Coloured = Flag(layer, Coloured, usual.Coloured),
            Coast = (CoastChoice)WordAt(layer, Coast, CoastWords, (int)usual.Coast),
            Sea = (SeaChoice)WordAt(layer, Sea, SeaWords, (int)usual.Sea),
            MapStrength = layer.Has(MapStrength) ? layer.Number(MapStrength) : usual.MapStrength,
            Frame = (FrameChoice)WordAt(layer, Frame, FrameWords, (int)usual.Frame),
            WindLines = Flag(layer, WindLines, usual.WindLines),
            InkFeatures = Flag(layer, InkFeatures, usual.InkFeatures),
            UnitSize = layer.Has(UnitSize) ? layer.Number(UnitSize) : usual.UnitSize,
            WaterAttributeId = layer.Has(WaterAttribute) ? layer.Text(WaterAttribute) : null,
            WaterValueId = layer.Has(WaterValue) ? layer.Text(WaterValue) : null,
            Extras = layer.Extras(new[]
            {
                Shown, Paper, Ink, Coloured, Coast, Sea, MapStrength, Frame, WindLines, InkFeatures, UnitSize, WaterAttribute, WaterValue, drawingsField,
            }),
        };
    }

    /// <summary>Reads a word out of a list of allowed ones.</summary>
    /// <param name="source">The object that holds the field.</param>
    /// <param name="name">The field.</param>
    /// <param name="words">The allowed words.</param>
    /// <param name="usual">The place given when the field is missing.</param>
    /// <returns>The word's place in the list (a problem is added for an unknown word).</returns>
    public static int WordAt(JsonFieldReader source, string name, string[] words, int usual)
    {
        if (!source.Has(name))
        {
            return usual;
        }

        int place = Array.IndexOf(words, source.Text(name));
        if (place < 0)
        {
            source.AddProblem(name, "must be one of: " + string.Join(", ", words));
            return usual;
        }

        return place;
    }

    private static bool Flag(JsonFieldReader layer, string name, bool usual)
    {
        return layer.Has(name) ? layer.TrueOrFalse(name) : usual;
    }
}
