// SpanDraft.cs (subset 3.3 Interface)
//
// WHAT: the rules behind the window "Set a value over dates" (step 10,
// SpanDialog.cs), with no window in them:
//   - which attributes can be set over a span (not group families, see
//     ValueOverSpanCommand.cs);
//   - the values offered for a category or yes/no attribute, and how a
//     typed number or text is read;
//   - which dates can end the span (only dates after the first one);
//   - the sentence that says what will happen, for example:
//     "40 provinces get Realm of Ash from Year 1066 (1066) until Year 1204
//     (1204). At Year 1204 each one gets back the value it had there.
//     3 changes planned in between will be replaced."
//
// WHY APART FROM THE WINDOW: these rules can be tested without opening
// any window, like DateDraft.cs for the date window.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.Time;

namespace FantasyMap.Presentation.Interface;

/// <summary>The rules of the "Set a value over dates" window (see the file header).</summary>
public static class SpanDraft
{
    /// <summary>The first entry of the end-date list: the value holds to the end.</summary>
    public const string NoEndName = "No end (holds after the last date too)";

    /// <summary>The attributes that can be set over a span: categories, numbers, texts and yes/no.</summary>
    /// <param name="book">The attributes.</param>
    /// <returns>The attributes, in the user's order.</returns>
    public static List<AttributeDefinition> Attributes(AttributeBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<AttributeDefinition> result = new List<AttributeDefinition>();
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind != AttributeKind.Groups && attribute.Kind != AttributeKind.FromNewerApp)
            {
                result.Add(attribute);
            }
        }

        return result;
    }

    /// <summary>True when the attribute's value is picked from a list (category, yes/no), false when it is typed.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>True for a list.</returns>
    public static bool IsPicked(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return attribute.Kind == AttributeKind.Category || attribute.Kind == AttributeKind.YesNo;
    }

    /// <summary>The values offered in a list: "(none)" first, then the choices (or yes and no).</summary>
    /// <param name="attribute">A category or yes/no attribute.</param>
    /// <returns>Names and values, in the same order (the value of "(none)" is null).</returns>
    public static List<KeyValuePair<string, AttributeValue?>> PickedValues(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        List<KeyValuePair<string, AttributeValue?>> result = new List<KeyValuePair<string, AttributeValue?>>();
        result.Add(new KeyValuePair<string, AttributeValue?>("(none)", null));
        if (attribute.Kind == AttributeKind.Category)
        {
            foreach (CategoryChoice choice in attribute.Choices)
            {
                string name = choice.Name.Length > 0 ? choice.Name : "(a choice without a name)";
                result.Add(new KeyValuePair<string, AttributeValue?>(name, AttributeValue.FromChoice(choice.Id)));
            }
        }
        else if (attribute.Kind == AttributeKind.YesNo)
        {
            result.Add(new KeyValuePair<string, AttributeValue?>("yes", AttributeValue.FromYesNo(true)));
            result.Add(new KeyValuePair<string, AttributeValue?>("no", AttributeValue.FromYesNo(false)));
        }

        return result;
    }

    /// <summary>Reads a typed number or text. An empty box means "no value".</summary>
    /// <param name="attribute">A number or text attribute.</param>
    /// <param name="text">What the user typed.</param>
    /// <param name="value">The value read (null for "no value").</param>
    /// <returns>Null when the text is right; otherwise what is wrong, in plain words.</returns>
    public static string? ReadTyped(AttributeDefinition attribute, string text, out AttributeValue? value)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        ArgumentNullException.ThrowIfNull(text);
        value = null;
        if (attribute.Kind == AttributeKind.Text)
        {
            value = text.Length > 0 ? AttributeValue.FromText(text) : null;
            return null;
        }

        if (text.Trim().Length == 0)
        {
            return null;
        }

        if (!AttributeColours.TryReadNumber(text, out double number))
        {
            return "'" + text + "' is not a number (write for example 12000 or 3.5).";
        }

        value = AttributeValue.FromNumber(number);
        return null;
    }

    /// <summary>The dates that can end a span beginning at a date: every later date, in order.</summary>
    /// <param name="timeline">The dates.</param>
    /// <param name="fromDateId">The first date's ID.</param>
    /// <returns>The later dates (empty for the last date or an unknown one).</returns>
    public static List<HistoryDate> EndDates(Timeline timeline, string fromDateId)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        List<HistoryDate> result = new List<HistoryDate>();
        HistoryDate? from = timeline.Find(fromDateId);
        if (from == null)
        {
            return result;
        }

        foreach (HistoryDate date in timeline.Dates)
        {
            if (date.Order > from.Order)
            {
                result.Add(date);
            }
        }

        return result;
    }

    /// <summary>The sentence that says what the change will do (see the file header).</summary>
    /// <param name="history">The attributes with their history.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="provinceIds">The provinces.</param>
    /// <param name="value">The value, or null for none.</param>
    /// <param name="fromDateId">The first date's ID.</param>
    /// <param name="untilDateId">The end date's ID, or null for no end.</param>
    /// <returns>The sentence.</returns>
    public static string Summary(TimedAttributes history, AttributeDefinition attribute, IReadOnlyCollection<string> provinceIds,
        AttributeValue? value, string fromDateId, string? untilDateId)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(attribute);
        ArgumentNullException.ThrowIfNull(provinceIds);
        HistoryDate from = history.Timeline.Find(fromDateId)
            ?? throw new ArgumentException("No date has the ID '" + fromDateId + "'.", nameof(fromDateId));
        HistoryDate? until = history.Timeline.Find(untilDateId);
        string who = provinceIds.Count == 1 ? "1 province gets " : provinceIds.Count + " provinces get ";
        string what = value == null ? "no " + attribute.Name : AttributeColours.Describe(attribute, value);
        string text = who + what + " from " + DateDraft.Describe(from);
        if (until == null)
        {
            text += " on, with no end.";
        }
        else
        {
            text += " until " + DateDraft.Describe(until) + ". At " + until.Label
                + " each one gets back the value it had there.";
        }

        int inside = history.CountChangesInside(attribute.Id, provinceIds, from.Id, until?.Id);
        if (inside > 0)
        {
            string where = until == null ? " planned later" : " planned in between";
            text += " " + (inside == 1 ? "1 change" : inside + " changes") + where + " will be replaced.";
        }

        return text;
    }
}
