// AttributeDraft.cs
//
// WHAT: what the user is typing in the attribute window (AttributeDialog.cs)
// before pressing OK: a name, a kind, and the kind's settings (choices with
// colours, a number scale, yes/no colours), all as typed text. It checks
// the text and builds the finished attribute.
//
// WHY APART FROM THE WINDOW: the checks ("the high end must be above the
// low end", "#zz0000 is not a colour") are the part most likely to have
// mistakes; kept here, they can be tested without opening any window.
//
// New choices get a colour from a fixed list of 12 well-separated colours
// (taken in turn), so a fresh category already looks like a map.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.Geometry;

namespace FantasyMap.Presentation.Interface;

/// <summary>One choice of a category being edited: its ID (kept when editing), name and colour text.</summary>
public sealed class ChoiceDraft
{
    /// <summary>The choice's ID: an existing one when editing, a new one otherwise.</summary>
    public string Id { get; set; } = StableIds.NewChoiceId();

    /// <summary>The name as typed.</summary>
    public string Name { get; set; } = "";

    /// <summary>The colour as typed, for example "#3a7bd5".</summary>
    public string ColourText { get; set; } = "#3a7bd5";
}

/// <summary>An attribute being created or changed, as typed (see the file header).</summary>
public sealed class AttributeDraft
{
    // Twelve well-separated colours for new choices (soft enough that
    // borders stay visible on top of them).
    private static readonly string[] ChoicePalette =
    {
        "#3a7bd5", "#d5533a", "#4caf50", "#f2b134", "#8e5bc4", "#2bb3b1",
        "#e57aa8", "#8d6e4c", "#9ccc65", "#5c6bc0", "#ff8a50", "#78909c",
    };

    /// <summary>The attribute's ID: the existing one when editing, a new one when creating.</summary>
    public string Id { get; private set; } = StableIds.NewAttributeId();

    /// <summary>True when changing an existing attribute (its kind cannot change then).</summary>
    public bool IsEditing { get; private set; }

    /// <summary>The name as typed.</summary>
    public string Name { get; set; } = "";

    /// <summary>The kind chosen (fixed when editing).</summary>
    public AttributeKind Kind { get; set; } = AttributeKind.Category;

    /// <summary>For a category: the choices, in order.</summary>
    public List<ChoiceDraft> Choices { get; } = new List<ChoiceDraft>();

    /// <summary>For a number: the low end as typed.</summary>
    public string LowText { get; set; } = "0";

    /// <summary>For a number: the high end as typed.</summary>
    public string HighText { get; set; } = "100";

    /// <summary>For a number: the colour of low values as typed.</summary>
    public string LowColourText { get; set; } = "#ffffff";

    /// <summary>For a number: the colour of high values as typed.</summary>
    public string HighColourText { get; set; } = "#1b5e20";

    /// <summary>For yes/no: the colour of "yes" as typed.</summary>
    public string YesColourText { get; set; } = AttributeDefinition.UsualYesColour.ToHex();

    /// <summary>For yes/no: the colour of "no" as typed.</summary>
    public string NoColourText { get; set; } = AttributeDefinition.UsualNoColour.ToHex();

    /// <summary>The draft of an existing attribute, to change it.</summary>
    /// <param name="attribute">The attribute (not one from a newer app).</param>
    /// <returns>The draft, filled with the attribute's settings.</returns>
    public static AttributeDraft From(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        AttributeDraft draft = new AttributeDraft { Id = attribute.Id, IsEditing = true, Name = attribute.Name, Kind = attribute.Kind };
        foreach (CategoryChoice choice in attribute.Choices)
        {
            draft.Choices.Add(new ChoiceDraft { Id = choice.Id, Name = choice.Name, ColourText = choice.Colour.ToHex() });
        }

        if (attribute.Scale != null)
        {
            draft.LowText = AttributeColours.FormatNumber(attribute.Scale.Low);
            draft.HighText = AttributeColours.FormatNumber(attribute.Scale.High);
            draft.LowColourText = attribute.Scale.LowColour.ToHex();
            draft.HighColourText = attribute.Scale.HighColour.ToHex();
        }

        draft.YesColourText = attribute.YesColour.ToHex();
        draft.NoColourText = attribute.NoColour.ToHex();
        return draft;
    }

    /// <summary>Adds an empty choice with the next colour of the palette.</summary>
    /// <returns>The new choice.</returns>
    public ChoiceDraft AddChoice()
    {
        ChoiceDraft choice = new ChoiceDraft { ColourText = ChoicePalette[Choices.Count % ChoicePalette.Length] };
        Choices.Add(choice);
        return choice;
    }

    /// <summary>Checks what was typed.</summary>
    /// <returns>Null when everything is fine; otherwise the first problem, in plain words.</returns>
    public string? FindProblem()
    {
        if (Name.Trim().Length == 0)
        {
            return "Give the attribute a name.";
        }

        if (Kind == AttributeKind.Category)
        {
            for (int i = 0; i < Choices.Count; i++)
            {
                if (!MapColour.TryParse(Choices[i].ColourText.Trim(), out _))
                {
                    return "Choice " + (i + 1) + ": '" + Choices[i].ColourText + "' is not a colour like #3a7bd5.";
                }
            }
        }
        else if (Kind == AttributeKind.Number)
        {
            if (!AttributeColours.TryReadNumber(LowText, out double low) || !AttributeColours.TryReadNumber(HighText, out double high))
            {
                return "The low and high ends must be numbers, such as 0 and 100000.";
            }

            if (!NumberScale.IsValid(low, high))
            {
                return "The high end must be above the low end.";
            }

            return ColourProblem(LowColourText, "low colour") ?? ColourProblem(HighColourText, "high colour");
        }
        else if (Kind == AttributeKind.YesNo)
        {
            return ColourProblem(YesColourText, "yes colour") ?? ColourProblem(NoColourText, "no colour");
        }

        return null;
    }

    /// <summary>Builds the finished attribute (call only when <see cref="FindProblem"/> gives null).</summary>
    /// <param name="previous">The attribute being changed, to keep its extra fields; null when creating.</param>
    /// <returns>The attribute.</returns>
    /// <exception cref="InvalidOperationException">When the draft has a problem.</exception>
    public AttributeDefinition Build(AttributeDefinition? previous)
    {
        string? problem = FindProblem();
        if (problem != null)
        {
            throw new InvalidOperationException(problem);
        }

        string name = Name.Trim();
        ExtraFields? extras = previous?.Extras;
        switch (Kind)
        {
            case AttributeKind.Category:
                return AttributeDefinition.MakeCategory(Id, name, BuildChoices(previous), extras);
            case AttributeKind.Number:
                AttributeColours.TryReadNumber(LowText, out double low);
                AttributeColours.TryReadNumber(HighText, out double high);
                NumberScale scale = new NumberScale(low, high, Colour(LowColourText), Colour(HighColourText));
                return AttributeDefinition.MakeNumber(Id, name, scale, extras);
            case AttributeKind.YesNo:
                return AttributeDefinition.MakeYesNo(Id, name, Colour(YesColourText), Colour(NoColourText), extras);
            default:
                return AttributeDefinition.MakeText(Id, name, extras);
        }
    }

    private List<CategoryChoice> BuildChoices(AttributeDefinition? previous)
    {
        List<CategoryChoice> choices = new List<CategoryChoice>();
        foreach (ChoiceDraft draft in Choices)
        {
            // An existing choice keeps its extra fields (from newer versions).
            ExtraFields? extras = previous?.FindChoice(draft.Id)?.Extras;
            choices.Add(new CategoryChoice(draft.Id, draft.Name.Trim(), Colour(draft.ColourText), extras));
        }

        return choices;
    }

    private static string? ColourProblem(string text, string what)
    {
        return MapColour.TryParse(text.Trim(), out _) ? null : "The " + what + " '" + text + "' is not a colour like #3a7bd5.";
    }

    private static MapColour Colour(string text)
    {
        MapColour.TryParse(text.Trim(), out MapColour colour);
        return colour;
    }
}
