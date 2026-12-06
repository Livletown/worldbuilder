// AttributeValue.cs
//
// WHAT: the value one province has for one attribute: a choice (for a
// category), a number, a text, yes/no, or (step 7 part B) its own group in
// a group family, or (format 1.12) its own state. A province with no value for an
// attribute simply has no AttributeValue for it (no "empty" value object).
//
// WHY ONE CLASS FOR FOUR KINDS: the book of values (AttributeBook.cs) can
// then store every value the same way. Each value says its kind, and only
// the matching property means something (ChoiceId for a category, Number
// for a number, and so on). Values are made with the four "From..."
// methods, so a value can never be half one kind and half another.
//
// "Kept" values belong to an attribute made by a newer version of the app
// (AttributeKind.FromNewerApp): their raw file text is kept unchanged, in
// RawJson.
//
// It is a "record": two values with the same content count as equal, which
// is what "did this command change anything?" needs.

using System;

namespace Worldbuilder.Model.Attributes;

/// <summary>
/// One province's value for one attribute (see the file header).
/// Example: <c>AttributeValue.FromNumber(12000)</c>, <c>AttributeValue.FromChoice("ch-1")</c>.
/// </summary>
public sealed record AttributeValue
{
    private AttributeValue(AttributeKind kind, string? choiceId, double number, string? text, bool yes, string? rawJson)
    {
        Kind = kind;
        ChoiceId = choiceId;
        Number = number;
        Text = text;
        Yes = yes;
        RawJson = rawJson;
    }

    /// <summary>The kind of attribute this value is for.</summary>
    public AttributeKind Kind { get; }

    /// <summary>For a category: the ID of the chosen choice; for a group family: the ID of the province's own group; otherwise null.</summary>
    public string? ChoiceId { get; }

    /// <summary>For a number attribute: the number; otherwise 0.</summary>
    public double Number { get; }

    /// <summary>For a text attribute: the text; otherwise null.</summary>
    public string? Text { get; }

    /// <summary>For a yes/no attribute: true for yes; otherwise false.</summary>
    public bool Yes { get; }

    /// <summary>For a value kept from a newer app: its raw file text; otherwise null.</summary>
    public string? RawJson { get; }

    /// <summary>A category value.</summary>
    /// <param name="choiceId">The ID of one of the attribute's choices.</param>
    /// <returns>The value.</returns>
    public static AttributeValue FromChoice(string choiceId)
    {
        ArgumentNullException.ThrowIfNull(choiceId);
        return new AttributeValue(AttributeKind.Category, choiceId, 0, null, false, null);
    }

    /// <summary>A group family value: the province's own (smallest) group; the larger ones follow from the parents.</summary>
    /// <param name="groupId">The ID of one of the family's groups.</param>
    /// <returns>The value.</returns>
    public static AttributeValue FromGroup(string groupId)
    {
        ArgumentNullException.ThrowIfNull(groupId);
        return new AttributeValue(AttributeKind.Groups, groupId, 0, null, false, null);
    }

    /// <summary>Makes a States value: the province's own state, the smallest one it belongs to (format 1.12).</summary>
    /// <param name="stateId">The state's ID (kept in <see cref="ChoiceId"/>).</param>
    /// <returns>The value.</returns>
    public static AttributeValue FromState(string stateId)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        return new AttributeValue(AttributeKind.States, stateId, 0, null, false, null);
    }

    /// <summary>A number value.</summary>
    /// <param name="number">A finite number.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentException">When the number is infinite or not a number.</exception>
    public static AttributeValue FromNumber(double number)
    {
        if (!double.IsFinite(number))
        {
            throw new ArgumentException("A number value must be a finite number.", nameof(number));
        }

        return new AttributeValue(AttributeKind.Number, null, number, null, false, null);
    }

    /// <summary>A text value.</summary>
    /// <param name="text">The text (may be empty).</param>
    /// <returns>The value.</returns>
    public static AttributeValue FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new AttributeValue(AttributeKind.Text, null, 0, text, false, null);
    }

    /// <summary>A yes/no value.</summary>
    /// <param name="yes">True for yes, false for no.</param>
    /// <returns>The value.</returns>
    public static AttributeValue FromYesNo(bool yes)
    {
        return new AttributeValue(AttributeKind.YesNo, null, 0, null, yes, null);
    }

    /// <summary>A value of an attribute made by a newer app version, kept as its raw file text.</summary>
    /// <param name="rawJson">The value exactly as written in the file, for example "{\"realm\": \"rl-1\"}".</param>
    /// <returns>The value.</returns>
    public static AttributeValue Kept(string rawJson)
    {
        ArgumentNullException.ThrowIfNull(rawJson);
        return new AttributeValue(AttributeKind.FromNewerApp, null, 0, null, false, rawJson);
    }

    /// <summary>True when this value can belong to the given attribute (same kind; for a category, an existing choice).</summary>
    /// <param name="definition">The attribute.</param>
    /// <returns>True when it fits.</returns>
    public bool Fits(AttributeDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (Kind != definition.Kind)
        {
            return false;
        }

        if (Kind == AttributeKind.Category)
        {
            return definition.FindChoice(ChoiceId!) != null;
        }

        if (Kind == AttributeKind.Groups)
        {
            return definition.FindGroup(ChoiceId!) != null;
        }

        if (Kind == AttributeKind.States)
        {
            return definition.FindState(ChoiceId!) != null;
        }

        return true;
    }
}
