// TimedAttributes.cs
//
// WHAT: the attributes of a map through time (step 9), in three parts:
//   1. the STARTING values: an ordinary attribute book (subset 1.3), the
//      values every province has before the first date (and the only
//      values of a map with no history, as in steps 7 and 8);
//   2. the TIMELINE: the dates the author named (Timeline.cs);
//   3. the CHANGE LOG: "from date X on, province P has value V" (ChangeLog.cs).
//
// THE STATE AT A DATE (design document, area 6): for each attribute and
// each province, the latest change at or before that date; without such a
// change, the starting value. StateAt gives it as an ordinary attribute
// book, so everything built before step 9 (map modes, legend, panel)
// works at any date without knowing that time exists. Groups that move
// to another larger group at a date (format 1.11, ParentChange in subset
// 1.3) are put in the larger groups of that date too, and states (format
// 1.12) under their upper states of that date (TimedAttributesStates.cs).
//
// EDITING AT A DATE: attribute commands (subset 1.5) still work on one
// ordinary book: the state at the date shown. WithEdit then compares the
// book before and after the command and writes each changed value into
// the log as "from this date on". Changes to the attributes themselves
// (a new attribute, a removed choice) are not dated: they hold at every
// date, like the shapes (design decision 9a).
//
// Like the book, this object is never changed: every change gives a new one.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Time;

/// <summary>
/// Starting values, dates and dated changes together (see the file header).
/// Example: <c>timed.StateAt("dt-1066")</c> gives the map's values in 1066.
/// </summary>
public sealed partial class TimedAttributes
{
    /// <summary>No attribute, no date, no change.</summary>
    public static readonly TimedAttributes Empty = new TimedAttributes(AttributeBook.Empty, Timeline.Empty, ChangeLog.Empty);

    /// <summary>Puts the three parts together, after checking that they fit each other.</summary>
    /// <param name="starting">The values before the first date.</param>
    /// <param name="timeline">The dates.</param>
    /// <param name="log">The dated changes.</param>
    /// <exception cref="ArgumentException">
    /// A change names an attribute or a date that does not exist, or its value does not fit its attribute.
    /// </exception>
    public TimedAttributes(AttributeBook starting, Timeline timeline, ChangeLog log)
        : this(starting, timeline, log, true)
    {
    }

    // "check" is false only for copies made by this class's own changes
    // (TimedAttributesEdits.cs), which keep the rules by construction.
    // Checking every dated change again at each edit took about 0.2 s on a
    // large map (review of step 9), which a user would feel at every click.
    private TimedAttributes(AttributeBook starting, Timeline timeline, ChangeLog log, bool check)
    {
        ArgumentNullException.ThrowIfNull(starting);
        ArgumentNullException.ThrowIfNull(timeline);
        ArgumentNullException.ThrowIfNull(log);
        Starting = starting;
        Timeline = timeline;
        Log = log;
        if (check)
        {
            CheckLogFits();
        }
    }

    /// <summary>The values before the first date.</summary>
    public AttributeBook Starting { get; }

    /// <summary>The dates, sorted by number.</summary>
    public Timeline Timeline { get; }

    /// <summary>The dated changes.</summary>
    public ChangeLog Log { get; }

    /// <summary>
    /// The values at a date: for each province and attribute, the latest
    /// change at or before the date, else the starting value.
    /// </summary>
    /// <param name="dateId">The date's ID, or null for the starting values.</param>
    /// <returns>An ordinary attribute book (the starting book itself for null or an unknown date).</returns>
    public AttributeBook StateAt(string? dateId)
    {
        return BookAt(dateId, null);
    }

    /// <summary>
    /// Like StateAt, with the dated values of ONE attribute only (the others keep
    /// their starting values): faster, for whoever reads one attribute at
    /// many dates. Example: which state each province belonged to, date by date.
    /// </summary>
    /// <param name="dateId">The date's ID, or null for the starting values.</param>
    /// <param name="attributeId">The attribute wanted.</param>
    /// <returns>An ordinary attribute book.</returns>
    public AttributeBook OneAttributeAt(string? dateId, string attributeId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        return BookAt(dateId, attributeId);
    }

    // The book at a date, with the dated values of every attribute (null) or of one.
    private AttributeBook BookAt(string? dateId, string? onlyAttributeId)
    {
        HistoryDate? date = Timeline.Find(dateId);
        bool groupsMove = HasDatedMoves();
        if (date == null || (Log.IsEmpty && !groupsMove))
        {
            return Starting;
        }

        Dictionary<string, double> orders = OrdersById();
        AttributeBook result = groupsMove ? FamiliesAt(Starting, orders, date.Order) : Starting;
        foreach (string attributeId in Log.AttributeIds)
        {
            if (onlyAttributeId != null && attributeId != onlyAttributeId)
            {
                continue;
            }

            List<KeyValuePair<string, AttributeValue?>> found = new List<KeyValuePair<string, AttributeValue?>>();
            foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in Log.ChangesOf(attributeId))
            {
                ValueChange? latest = LatestChange(entry.Value, orders, date.Order, true);
                if (latest != null)
                {
                    found.Add(new KeyValuePair<string, AttributeValue?>(entry.Key, latest.Value));
                }
            }

            result = result.WithValues(attributeId, found);
        }

        return result;
    }

    /// <summary>One province's value for one attribute at a date.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="dateId">The date's ID, or null for the starting value.</param>
    /// <returns>The value, or null for none.</returns>
    public AttributeValue? ValueAt(string attributeId, string provinceId, string? dateId)
    {
        HistoryDate? date = Timeline.Find(dateId);
        if (date == null)
        {
            return Starting.ValueOf(attributeId, provinceId);
        }

        return ValueUpTo(attributeId, provinceId, date.Order, true, OrdersById());
    }

    /// <summary>
    /// One province's changes for one attribute, sorted by date (the first
    /// first), with their dates. Example: to list a province's history.
    /// </summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <returns>The dates and changes, sorted.</returns>
    public List<KeyValuePair<HistoryDate, ValueChange>> SortedChanges(string attributeId, string provinceId)
    {
        List<KeyValuePair<HistoryDate, ValueChange>> sorted = new List<KeyValuePair<HistoryDate, ValueChange>>();
        foreach (ValueChange change in Log.ChangesOf(attributeId, provinceId))
        {
            sorted.Add(new KeyValuePair<HistoryDate, ValueChange>(Timeline.Find(change.DateId)!, change));
        }

        sorted.Sort((first, second) => first.Key.Order.CompareTo(second.Key.Order));
        return sorted;
    }

    // The value at a date's number: the latest change at it (or only
    // before it, when "includeThatDate" is false), else the starting value.
    private AttributeValue? ValueUpTo(string attributeId, string provinceId, double order, bool includeThatDate,
        Dictionary<string, double> orders)
    {
        ValueChange? latest = LatestChange(Log.ChangesOf(attributeId, provinceId), orders, order, includeThatDate);
        return latest != null ? latest.Value : Starting.ValueOf(attributeId, provinceId);
    }

    // The change with the largest date number that is at most "order"
    // (or below it, when "includeThatDate" is false); null when none.
    private static ValueChange? LatestChange(IReadOnlyList<ValueChange> changes, Dictionary<string, double> orders,
        double order, bool includeThatDate)
    {
        ValueChange? latest = null;
        double latestOrder = double.NegativeInfinity;
        foreach (ValueChange change in changes)
        {
            double changeOrder = orders[change.DateId];
            bool inRange = includeThatDate ? changeOrder <= order : changeOrder < order;
            if (inRange && (latest == null || changeOrder > latestOrder))
            {
                latest = change;
                latestOrder = changeOrder;
            }
        }

        return latest;
    }

    // True when a group of some family moves at a date (format 1.11), or
    // a state changes its link at a date (format 1.12).
    private bool HasDatedMoves()
    {
        foreach (AttributeDefinition attribute in Starting.Attributes)
        {
            if (attribute.HasParentChanges || attribute.HasStateLinkChanges)
            {
                return true;
            }
        }

        return false;
    }

    // The book with each family's groups in the larger groups of a date,
    // and each state under its upper state of that date.
    private static AttributeBook FamiliesAt(AttributeBook book, Dictionary<string, double> orders, double order)
    {
        AttributeBook result = book;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.HasParentChanges)
            {
                result = result.WithChangedAttribute(attribute.WithParentsAt(orders, order));
            }

            if (attribute.HasStateLinkChanges)
            {
                result = result.WithChangedAttribute(attribute.WithStateLinksAt(orders, order));
            }
        }

        return result;
    }

    // Date ID -> its number, looked up once per question.
    private Dictionary<string, double> OrdersById()
    {
        Dictionary<string, double> orders = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (HistoryDate date in Timeline.Dates)
        {
            orders.Add(date.Id, date.Order);
        }

        return orders;
    }

    private void CheckLogFits()
    {
        Dictionary<string, double> orders = OrdersById();
        CheckMovesFit(orders);
        CheckStateLinksFit(orders);
        foreach (string attributeId in Log.AttributeIds)
        {
            AttributeDefinition attribute = Starting.Find(attributeId)
                ?? throw new ArgumentException("A dated change names attribute '" + attributeId + "', which does not exist.");
            foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in Log.ChangesOf(attributeId))
            {
                foreach (ValueChange change in entry.Value)
                {
                    if (!orders.ContainsKey(change.DateId))
                    {
                        throw new ArgumentException("A dated change names date '" + change.DateId + "', which does not exist.");
                    }

                    if (change.Value != null && !change.Value.Fits(attribute))
                    {
                        throw new ArgumentException("A dated value does not fit the attribute '" + attribute.Name + "'.");
                    }
                }
            }
        }
    }

    // Every dated move of a group names a date that exists (format 1.11).
    private void CheckMovesFit(Dictionary<string, double> orders)
    {
        foreach (AttributeDefinition attribute in Starting.Attributes)
        {
            foreach (ProvinceGroup group in attribute.Groups)
            {
                foreach (ParentChange change in group.ParentChanges)
                {
                    if (!orders.ContainsKey(change.DateId))
                    {
                        throw new ArgumentException("The group '" + group.Name + "' moves at date '" + change.DateId + "', which does not exist.");
                    }
                }
            }
        }
    }
}
