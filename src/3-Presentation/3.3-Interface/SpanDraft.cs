// SpanDraft.cs (subset 3.3 Interface)
//
// WHAT: the rules behind the window "Set a value over dates" (step 10,
// SpanDialog.cs), with no window in them:
//   - which attributes can be set over a span (not group families, see
//     ValueOverSpanCommand.cs);
//   - (the values offered, and how a typed value is read, are shared with
//     the panel's value rows: ValueChoices.cs);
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
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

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
        string text = who + what + " from " + InSentence(from);
        if (until == null)
        {
            text += " on, with no end.";
        }
        else
        {
            text += " until " + InSentence(until) + ". At " + until.Label
                + " each one gets back the value it had there.";
        }

        int overwritten = history.CountChangesOverwritten(attribute.Id, provinceIds, value, from.Id, until?.Id);
        if (overwritten > 0)
        {
            string where = until == null ? " from then on" : " in this span";
            text += " " + (overwritten == 1 ? "1 planned change" : overwritten + " planned changes") + where + " will be overwritten.";
        }

        return text;
    }

    // A date inside a sentence: "Year 1066 (1066)", with one space (the
    // date list uses two, to set the number apart in a column).
    private static string InSentence(HistoryDate date)
    {
        return date.Label + " (" + DateDraft.NumberText(date.Order) + ")";
    }
}
