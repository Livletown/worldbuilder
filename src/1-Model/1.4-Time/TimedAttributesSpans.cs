// TimedAttributesSpans.cs
//
// WHAT: another part of the TimedAttributes class ("partial class"): a
// value given to several provinces over a SPAN of dates (step 10, the
// design document's "bulk change"). Example: "give these 40 provinces to
// the Realm of Ash from Year 1066 until Year 1204". In the history this
// becomes, for each province:
//   - at 1066: "from here on, Realm of Ash";
//   - at 1204: "from here on, the value it had at 1204 before" (for
//     example its old owner), so the rest of its story stays as it was.
// Without an end date, the value holds to the end of the timeline, like
// an ordinary edit made at a date (step 9).
//
// CHANGES ALREADY PLANNED INSIDE THE SPAN (for example the province was to
// change owner in 1150) are removed, so the value truly holds over the
// whole span (the project owner's choice, decision card of 5 December
// 2026: "Replace them"). Undo brings them back.
//
// THE LOG STAYS CLEAN: a change that gives the value the province already
// had just before it says nothing, so it is left out (the rule of WithEdit).
//
// The END DATE is not part of the span: from it on, the old story resumes.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Time;

/// <summary>Values given over a span of dates (see the file header).</summary>
public sealed partial class TimedAttributes
{
    /// <summary>
    /// Gives several provinces one value from a date until another date (see the file header).
    /// Example: <c>timed.WithValueOverSpan("at-owner", provinces, ash, "dt-1066", "dt-1204")</c>.
    /// </summary>
    /// <param name="attributeId">The attribute's ID (it must exist; the caller checks its kind and the value).</param>
    /// <param name="provinceIds">The provinces.</param>
    /// <param name="value">The value over the span, or null for "no value".</param>
    /// <param name="fromDateId">The first date of the span.</param>
    /// <param name="untilDateId">The date where the span ends (not part of it), or null for "to the end".</param>
    /// <returns>The new history (this same object when nothing changed).</returns>
    /// <exception cref="ArgumentException">When a date is unknown, or the end does not come after the beginning.</exception>
    public TimedAttributes WithValueOverSpan(string attributeId, IEnumerable<string> provinceIds, AttributeValue? value,
        string fromDateId, string? untilDateId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        SpanLimits span = CheckSpan(fromDateId, untilDateId);
        Dictionary<string, double> orders = OrdersById();
        ChangeLog log = Log;

        // Each province once: a province listed twice would otherwise be
        // worked out twice from the same old list (harmless, but wasted).
        HashSet<string> done = new HashSet<string>(StringComparer.Ordinal);
        foreach (string provinceId in provinceIds)
        {
            if (!done.Add(provinceId))
            {
                continue;
            }

            List<ValueChange> changes = SortedList(attributeId, provinceId, orders);
            List<ValueChange> written = WriteSpan(changes, span, value, orders,
                Starting.ValueOf(attributeId, provinceId));
            if (!SameChanges(changes, written))
            {
                log = log.WithList(attributeId, provinceId, ImmutableList.CreateRange(written));
            }
        }

        return ReferenceEquals(log, Log) ? this : Trusted(Starting, Timeline, log);
    }

    /// <summary>
    /// How many planned changes a span would overwrite: changes of these
    /// provinces at its first date or strictly inside it (before its end)
    /// whose value differs from the span's value. Changes that already give
    /// that value are not counted: nothing visible is lost with them.
    /// </summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceIds">The provinces.</param>
    /// <param name="fromDateId">The first date of the span.</param>
    /// <param name="untilDateId">The end date (not part of the span), or null for "to the end".</param>
    /// <param name="value">The span's value, or null for "no value".</param>
    /// <returns>The count.</returns>
    /// <exception cref="ArgumentException">When a date is unknown, or the end does not come after the beginning.</exception>
    public int CountChangesOverwritten(string attributeId, IEnumerable<string> provinceIds, AttributeValue? value,
        string fromDateId, string? untilDateId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        SpanLimits span = CheckSpan(fromDateId, untilDateId);
        Dictionary<string, double> orders = OrdersById();
        int count = 0;
        foreach (string provinceId in new HashSet<string>(provinceIds, StringComparer.Ordinal))
        {
            foreach (ValueChange change in Log.ChangesOf(attributeId, provinceId))
            {
                double order = orders[change.DateId];
                bool inSpan = order >= span.From.Order && order < span.UntilOrder;
                if (inSpan && !Equals(change.Value, value))
                {
                    count++;
                }
            }
        }

        return count;
    }

    // The two ends of a span, checked. UntilOrder is +infinity for "to the end".
    private sealed record SpanLimits(HistoryDate From, HistoryDate? Until, double UntilOrder);

    private SpanLimits CheckSpan(string fromDateId, string? untilDateId)
    {
        HistoryDate from = Timeline.Find(fromDateId)
            ?? throw new ArgumentException("No date has the ID '" + fromDateId + "'.", nameof(fromDateId));
        if (untilDateId == null)
        {
            return new SpanLimits(from, null, double.PositiveInfinity);
        }

        HistoryDate until = Timeline.Find(untilDateId)
            ?? throw new ArgumentException("No date has the ID '" + untilDateId + "'.", nameof(untilDateId));
        if (until.Order <= from.Order)
        {
            throw new ArgumentException("The end date must come after the first date.", nameof(untilDateId));
        }

        return new SpanLimits(from, until, until.Order);
    }

    // One province's changes for one attribute, sorted by date.
    private List<ValueChange> SortedList(string attributeId, string provinceId, Dictionary<string, double> orders)
    {
        List<ValueChange> list = new List<ValueChange>(Log.ChangesOf(attributeId, provinceId));
        list.Sort((first, second) => orders[first.DateId].CompareTo(orders[second.DateId]));
        return list;
    }

    // The span written into one province's sorted list, in four steps.
    private static List<ValueChange> WriteSpan(List<ValueChange> changes, SpanLimits span, AttributeValue? value,
        Dictionary<string, double> orders, AttributeValue? startingValue)
    {
        // 1. Remember the value at the end date before anything moves.
        AttributeValue? oldAtEnd = ValueInList(changes, span.UntilOrder, orders, startingValue);

        // 2. Remove the change at the first date (it is replaced) and every
        //    change strictly inside the span. A change at the first date that
        //    already gives the value is kept as it is, with any fields a newer
        //    app wrote in it (review of step 10: replacing it lost them).
        List<ValueChange> result = new List<ValueChange>();
        bool startKept = false;
        foreach (ValueChange change in changes)
        {
            double order = orders[change.DateId];
            bool atStart = change.DateId == span.From.Id;
            bool inside = order > span.From.Order && order < span.UntilOrder;
            if (atStart && Equals(change.Value, value))
            {
                startKept = true;
                result.Add(change);
            }
            else if (!atStart && !inside)
            {
                result.Add(change);
            }
        }

        // 3. Write the value at the first date, and at the end date the
        //    value it had there before, when it would otherwise differ.
        if (!startKept)
        {
            result.Add(new ValueChange(span.From.Id, value));
        }

        if (span.Until != null && !HasChangeAt(result, span.Until.Id))
        {
            AttributeValue? newAtEnd = ValueInList(result, span.UntilOrder, orders, startingValue);
            if (!Equals(newAtEnd, oldAtEnd))
            {
                result.Add(new ValueChange(span.Until.Id, oldAtEnd));
            }
        }

        result.Sort((first, second) => orders[first.DateId].CompareTo(orders[second.DateId]));

        // 4. Leave out the changes, from the first date to the end date,
        //    that repeat the value the province already had just before.
        return WithoutRepeats(result, span, orders, startingValue);
    }

    // The value at a date's number in a list of changes: the latest change
    // at or before it, else the starting value.
    private static AttributeValue? ValueInList(List<ValueChange> changes, double order,
        Dictionary<string, double> orders, AttributeValue? startingValue)
    {
        ValueChange? latest = LatestChange(changes, orders, order, true);
        return latest != null ? latest.Value : startingValue;
    }

    // True when two sorted lists hold the same changes in the same order.
    private static bool SameChanges(List<ValueChange> first, List<ValueChange> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int index = 0; index < first.Count; index++)
        {
            if (!first[index].Equals(second[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasChangeAt(List<ValueChange> changes, string dateId)
    {
        foreach (ValueChange change in changes)
        {
            if (change.DateId == dateId)
            {
                return true;
            }
        }

        return false;
    }

    // The sorted list without the changes inside [first date, end date]
    // that give the value already holding just before them.
    private static List<ValueChange> WithoutRepeats(List<ValueChange> sorted, SpanLimits span,
        Dictionary<string, double> orders, AttributeValue? startingValue)
    {
        List<ValueChange> kept = new List<ValueChange>();
        AttributeValue? previous = startingValue;
        foreach (ValueChange change in sorted)
        {
            double order = orders[change.DateId];
            bool inRange = order >= span.From.Order && order <= span.UntilOrder;
            if (inRange && Equals(change.Value, previous))
            {
                continue;
            }

            kept.Add(change);
            previous = change.Value;
        }

        return kept;
    }
}
