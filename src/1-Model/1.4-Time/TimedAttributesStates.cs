// TimedAttributesStates.cs
//
// WHAT: the part of TimedAttributes ("partial class") for STATES through
// time (format 1.12, StateFamily.cs in subset 1.3): checks on their dated
// links, cutting circles that a deleted date or a file could make, and the
// deepest level a States attribute reaches at any date.
//
// WHY HERE: subset 1.3 knows dates only by ID. Only this subset knows the
// dates' order, so only it can say "at some date, these links go round in
// a circle" or "in 1477, Dijon lies three levels down".
//
// WHY EVERY DATE IS LOOKED AT: a circle can appear at one date only (A
// goes under B in 1200 while B was put under A from 1100 to 1250), so the
// links are checked at the start and at each date of the timeline. A map
// has at most a few hundred dates and a few thousand states, which takes
// well under a second (inferred from the sizes; measured in the tests).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Time;

public sealed partial class TimedAttributes
{
    /// <summary>
    /// Looks for a date at which the links of a States attribute go round in
    /// a circle (A under B and B under A). The attribute need not be stored
    /// yet: commands ask this BEFORE storing a changed attribute.
    /// </summary>
    /// <param name="states">A States attribute whose dated links name dates of this timeline.</param>
    /// <returns>Null when there is no circle; otherwise the date's name ("the start" before every date).</returns>
    public string? DateWithStateCircle(AttributeDefinition states)
    {
        ArgumentNullException.ThrowIfNull(states);
        Dictionary<string, double> orders = OrdersById();
        if (AttributeDefinition.StateInCircle(states.UppersAt(orders, null)) != null)
        {
            return "the start";
        }

        if (!states.HasStateLinkChanges)
        {
            return null;
        }

        foreach (HistoryDate date in Timeline.Dates)
        {
            if (AttributeDefinition.StateInCircle(states.UppersAt(orders, date.Order)) != null)
            {
                return date.Label;
            }
        }

        return null;
    }

    /// <summary>
    /// The deepest level a States attribute reaches at the start or at any
    /// date (0 = only top states). The map mode list offers one mode per
    /// level up to this one, so the list does not change with the date shown.
    /// </summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>The deepest level, or 0 when the attribute is not a States attribute.</returns>
    public int DeepestStateLevelEver(string attributeId)
    {
        AttributeDefinition? states = Starting.Find(attributeId);
        if (states == null || states.Kind != AttributeKind.States)
        {
            return 0;
        }

        int deepest = states.DeepestStateLevel();
        if (!states.HasStateLinkChanges)
        {
            return deepest;
        }

        // Only the dates where some link changes can change the depth: the
        // others look exactly like the date before them. A map with 300
        // dates but links changing at 20 of them is looked at 20 times.
        HashSet<string> changingDates = new HashSet<string>(StringComparer.Ordinal);
        foreach (PoliticalState state in states.States)
        {
            foreach (StateLinkChange change in state.LinkChanges)
            {
                changingDates.Add(change.DateId);
            }
        }

        Dictionary<string, double> orders = OrdersById();
        foreach (HistoryDate date in Timeline.Dates)
        {
            if (changingDates.Contains(date.Id))
            {
                deepest = Math.Max(deepest, DeepestLevelOf(states.UppersAt(orders, date.Order)));
            }
        }

        return deepest;
    }

    // The deepest level in a table "state -> upper state". Each state's
    // level is worked out once and remembered, so thousands of states take
    // one pass. A circle (which should not exist here) counts as a top.
    private static int DeepestLevelOf(Dictionary<string, string?> uppers)
    {
        Dictionary<string, int> levels = new Dictionary<string, int>(StringComparer.Ordinal);
        int deepest = 0;
        foreach (string start in uppers.Keys)
        {
            // Walk up until a state whose level is known (or a top state).
            List<string> path = new List<string>();
            HashSet<string> onPath = new HashSet<string>(StringComparer.Ordinal);
            string? current = start;
            int baseLevel = -1;
            while (current != null && !levels.TryGetValue(current, out baseLevel) && onPath.Add(current))
            {
                path.Add(current);
                uppers.TryGetValue(current, out string? upper);
                current = upper;
                baseLevel = -1;
            }

            if (current != null && !levels.ContainsKey(current))
            {
                baseLevel = -1;  // stopped by a circle: the path counts from a top
            }

            // Then give the levels back down the path.
            for (int i = path.Count - 1; i >= 0; i--)
            {
                baseLevel++;
                levels[path[i]] = baseLevel;
            }

            deepest = Math.Max(deepest, levels[start]);
        }

        return deepest;
    }

    /// <summary>
    /// A copy of a book where no dated link of a States attribute closes a
    /// circle at any date: date by date, in order, each state found in a
    /// circle is put "under none" at that date (a new or replaced dated
    /// change). Used where a circle could appear without a command checking
    /// it: when a date is deleted (WithoutDate) and when a file is read.
    /// Example: Savoy under Paris at the start, independent from 1066,
    /// Paris under Savoy from 1477. Deleting 1066 would make a circle in
    /// 1477; instead, one of the two is independent from 1477.
    /// Circles at the START are not cut: the rules refuse them (StateFamily.cs).
    /// </summary>
    /// <param name="book">The attributes; dated links must name dates of the timeline.</param>
    /// <param name="timeline">The dates.</param>
    /// <returns>The book, or the same object when nothing had to be cut.</returns>
    public static AttributeBook WithStateCirclesCut(AttributeBook book, Timeline timeline)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(timeline);
        Dictionary<string, double> orders = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (HistoryDate date in timeline.Dates)
        {
            orders[date.Id] = date.Order;
        }

        AttributeBook result = book;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.HasStateLinkChanges)
            {
                AttributeDefinition cut = CutCircles(attribute, timeline, orders);
                if (!ReferenceEquals(cut, attribute))
                {
                    result = result.WithChangedAttribute(cut);
                }
            }
        }

        return result;
    }

    // One attribute: date by date, cut every circle found (see WithStateCirclesCut).
    // Each cut removes one link, so the inner loop ends after at most one
    // turn per state.
    private static AttributeDefinition CutCircles(AttributeDefinition attribute, Timeline timeline, Dictionary<string, double> orders)
    {
        AttributeDefinition result = attribute;
        foreach (HistoryDate date in timeline.Dates)
        {
            string? inCircle = AttributeDefinition.StateInCircle(result.UppersAt(orders, date.Order));
            while (inCircle != null)
            {
                result = WithUnderNoneAt(result, inCircle, date.Id);
                inCircle = AttributeDefinition.StateInCircle(result.UppersAt(orders, date.Order));
            }
        }

        return result;
    }

    // A copy where one state is "under none" from one date (any change it
    // already had at that date is replaced).
    private static AttributeDefinition WithUnderNoneAt(AttributeDefinition attribute, string stateId, string dateId)
    {
        List<PoliticalState> states = new List<PoliticalState>();
        foreach (PoliticalState state in attribute.States)
        {
            if (state.Id != stateId)
            {
                states.Add(state);
                continue;
            }

            List<StateLinkChange> changes = new List<StateLinkChange>();
            foreach (StateLinkChange change in state.LinkChanges)
            {
                if (change.DateId != dateId)
                {
                    changes.Add(change);
                }
            }

            changes.Add(new StateLinkChange(dateId, null, null));
            states.Add(state.WithLinkChanges(changes));
        }

        return attribute.WithStates(attribute.LinkKinds, states);
    }

    // Every dated link of a state names a date that exists, and no date
    // makes a circle (format 1.12). Run when a map is opened.
    private void CheckStateLinksFit(Dictionary<string, double> orders)
    {
        foreach (AttributeDefinition attribute in Starting.Attributes)
        {
            foreach (PoliticalState state in attribute.States)
            {
                foreach (StateLinkChange change in state.LinkChanges)
                {
                    if (!orders.ContainsKey(change.DateId))
                    {
                        throw new ArgumentException("The state '" + state.Name + "' changes its link at date '" + change.DateId + "', which does not exist.");
                    }
                }
            }

            if (attribute.HasStateLinkChanges)
            {
                string? date = DateWithStateCircle(attribute);
                if (date != null)
                {
                    throw new ArgumentException("In '" + attribute.Name + "', the links between states go round in a circle at " + date + ".");
                }
            }
        }
    }
}
